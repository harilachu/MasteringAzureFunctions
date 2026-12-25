using Azure.Messaging.ServiceBus;
using hellow_world_functions.Models;
using hellow_world_functions.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System;
using System.Text.Json;
using System.Threading.Tasks;

namespace hellow_world_functions.Functions;

public class LedgerEntryProcessorFunction
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };
    private readonly ILogger<LedgerEntryProcessorFunction> _logger;
    private readonly ILedgerStore ledgerStore;

    public LedgerEntryProcessorFunction(ILogger<LedgerEntryProcessorFunction> logger, ILedgerStore ledgerStore)
    {
        _logger = logger;
        this.ledgerStore = ledgerStore;
    }

    [Function(nameof(LedgerEntryProcessorFunction))]
    public async Task Run(
        [ServiceBusTrigger(queueName: "ledger-entries",
        Connection = "ServiceBusConnection",
        IsSessionsEnabled = true,
        AutoCompleteMessages = false)]
        ServiceBusReceivedMessage message,
        ServiceBusMessageActions messageActions,
        CancellationToken cancellationToken)
    {
        LedgerEntryMessage? entry;
        try
        {
            entry = JsonSerializer.Deserialize<LedgerEntryMessage>(message.Body.ToArray(), JsonOptions);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Malformed ledger JSON. MessageId={MessageId}", message.MessageId);
            await messageActions.DeadLetterMessageAsync(
                message,
                deadLetterReason: "InvalidJsonPayload",
                deadLetterErrorDescription: ex.Message,
                cancellationToken: cancellationToken);
            return;
        }

        if (entry is null || string.IsNullOrWhiteSpace(entry.AccountId) || string.IsNullOrWhiteSpace(entry.TransactionId))
        {
            await messageActions.DeadLetterMessageAsync(
                message,
                deadLetterReason: "MissingRequiredFields",
                deadLetterErrorDescription: "AccountId and TransactionId are required.",
                cancellationToken: cancellationToken);
            return;
        }

        // Guard against misrouted messages if SessionId doesn't match AccountId
        if (!string.Equals(message.SessionId, entry.AccountId, StringComparison.Ordinal))
        {
            await messageActions.DeadLetterMessageAsync(
                message,
                deadLetterReason: "SessionAccountMismatch",
                deadLetterErrorDescription: $"SessionId '{message.SessionId}' != AccountId '{entry.AccountId}'.",
                cancellationToken: cancellationToken);
            return;
        }

        var result = await ledgerStore.TryPostEntryAsync(entry, cancellationToken);

        if (result.IsDuplicate)
        {
            _logger.LogInformation(
                "Duplicate transaction skipped. TxId={TxId} Account={AccountId}",
                entry.TransactionId, entry.AccountId);
            await messageActions.CompleteMessageAsync(message, cancellationToken);
            return;
        }

        if (!result.Applied)
        {
            // Business-rule failure: dead-letter immediately rather than burning retries
            _logger.LogWarning(
                "Ledger entry rejected. TxId={TxId} Account={AccountId} Reason={Reason}",
                entry.TransactionId, entry.AccountId, result.RejectionReason);

            await messageActions.DeadLetterMessageAsync(
                message,
                deadLetterReason: result.RejectionReason ?? "LedgerRejected",
                deadLetterErrorDescription: $"Entry {entry.EntryType} for {entry.Amount} {entry.Currency} rejected.",
                cancellationToken: cancellationToken);
            return;
        }

        await messageActions.CompleteMessageAsync(message, cancellationToken);

        _logger.LogInformation(
            "Posted {Type} {Amount} {Currency} for Account={AccountId} TxId={TxId} Balance={Balance}",
            entry.EntryType, entry.Amount, entry.Currency, entry.AccountId, entry.TransactionId, result.ResultingBalance);
    }

    [Function(nameof(LedgerDeadLetterMonitorFunction))]
    public void LedgerDeadLetterMonitorFunction(
        [ServiceBusTrigger(
            queueName: "ledger-entries/$DeadLetterQueue",
            Connection = "ServiceBusConnection")]
        ServiceBusReceivedMessage dlqMessage)
    {
        dlqMessage.ApplicationProperties.TryGetValue("DeadLetterReason", out var reason);
        dlqMessage.ApplicationProperties.TryGetValue("DeadLetterErrorDescription", out var description);

        _logger.LogError(
            "DLQ Alert | MessageId={MessageId} SessionId={SessionId} DeliveryCount={DeliveryCount} Reason={Reason} Description={Description}",
            dlqMessage.MessageId,
            dlqMessage.SessionId,
            dlqMessage.DeliveryCount,
            reason,
            description);
    }

}