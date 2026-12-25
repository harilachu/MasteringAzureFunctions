using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace hellow_world_functions.Models
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum LedgerEntryType
    {
        Deposit,
        Withdrawal,
        Refund,
        Chargeback
    }

    public sealed record LedgerEntryMessage(
    string TransactionId,
    string AccountId,
    LedgerEntryType EntryType,
    decimal Amount,
    string Currency,
    DateTimeOffset OccurredAtUtc
    );

    public sealed record LedgerPostingResult(
        bool Applied,
        bool IsDuplicate,
        decimal ResultingBalance,
        string? RejectionReason = null
    );
}
