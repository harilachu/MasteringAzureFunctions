using System.Text.Json;
using Azure.Identity;
using Azure.Messaging.ServiceBus;

var namespaceHost = Environment.GetEnvironmentVariable("SERVICEBUS_NAMESPACE")
    ?? throw new InvalidOperationException("Set SERVICEBUS_NAMESPACE (e.g., my-ns.servicebus.windows.net).");
var queueName = Environment.GetEnvironmentVariable("SERVICEBUS_QUEUE") ?? "ledger-entries";

var credential = new DefaultAzureCredential();
await using var client = new ServiceBusClient(namespaceHost, credential);
await using ServiceBusSender sender = client.CreateSender(queueName);

var scenarios = new List<(string Label, string SessionId, string MessageId, string ContentType, string Body)>
{
    // 1. Account acct-1001: Deposit +500
    (
        "acct-1001 Deposit +500",
        "acct-1001",
        "msg-1001-1",
        "application/json",
        JsonSerializer.Serialize(new
        {
            TransactionId = "tx-1001-1",
            AccountId = "acct-1001",
            EntryType = "Deposit",
            Amount = 500.00m,
            Currency = "USD",
            OccurredAtUtc = DateTimeOffset.UtcNow
        })
    ),
    // 2. Account acct-1001: Withdrawal -200 (balance -> 300)
    (
        "acct-1001 Withdrawal -200",
        "acct-1001",
        "msg-1001-2",
        "application/json",
        JsonSerializer.Serialize(new
        {
            TransactionId = "tx-1001-2",
            AccountId = "acct-1001",
            EntryType = "Withdrawal",
            Amount = 200.00m,
            Currency = "USD",
            OccurredAtUtc = DateTimeOffset.UtcNow
        })
    ),
    // 3. Account acct-1001: Chargeback -400 -> rejected & dead-lettered (InsufficientFunds)
    (
        "acct-1001 Chargeback -400 (DLQ InsufficientFunds)",
        "acct-1001",
        "msg-1001-3",
        "application/json",
        JsonSerializer.Serialize(new
        {
            TransactionId = "tx-1001-3",
            AccountId = "acct-1001",
            EntryType = "Chargeback",
            Amount = 400.00m,
            Currency = "USD",
            OccurredAtUtc = DateTimeOffset.UtcNow
        })
    ),
    // 4. Account acct-1001: Replay tx-1001-1 -> proves idempotency skip
    (
        "acct-1001 Duplicate Replay tx-1001-1",
        "acct-1001",
        "msg-1001-4-dup",
        "application/json",
        JsonSerializer.Serialize(new
        {
            TransactionId = "tx-1001-1",
            AccountId = "acct-1001",
            EntryType = "Deposit",
            Amount = 500.00m,
            Currency = "USD",
            OccurredAtUtc = DateTimeOffset.UtcNow
        })
    ),
    // 5. Account acct-2002: Malformed JSON -> dead-lettered (InvalidJsonPayload)
    (
        "acct-2002 Malformed JSON (DLQ InvalidJsonPayload)",
        "acct-2002",
        "msg-2002-bad",
        "application/json",
        "{ not-valid-json"
    )
};

foreach (var item in scenarios)
{
    var message = new ServiceBusMessage(item.Body)
    {
        SessionId = item.SessionId,
        MessageId = item.MessageId,
        ContentType = item.ContentType
    };

    await sender.SendMessageAsync(message);
    Console.WriteLine($"Sent: {item.Label} (SessionId={item.SessionId})");
}

Console.WriteLine($"Done. Seeded {scenarios.Count} messages into '{queueName}'.");