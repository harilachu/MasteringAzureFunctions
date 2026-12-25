using hellow_world_functions.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;

namespace hellow_world_functions.Services
{
    public interface ILedgerStore
    {
        Task<LedgerPostingResult> TryPostEntryAsync(LedgerEntryMessage entry, CancellationToken ct = default);
    }

    /// <summary>
    /// Thread-safe demo store with idempotency tracking.
    /// Replace with SQL/PostgreSQL serializable transactions or Cosmos DB transactional batch in production.
    /// </summary>
    public sealed class InMemoryLedgerStore : ILedgerStore
    {
        private readonly ConcurrentDictionary<string, AccountState> _accounts = new();

        public Task<LedgerPostingResult> TryPostEntryAsync(LedgerEntryMessage entry, CancellationToken ct = default)
        {
            var account = _accounts.GetOrAdd(entry.AccountId, _ => new AccountState());

            lock (account.SyncRoot)
            {
                if (!account.ProcessedTransactionIds.Add(entry.TransactionId))
                {
                    return Task.FromResult(new LedgerPostingResult(
                        Applied: false,
                        IsDuplicate: true,
                        ResultingBalance: account.Balance));
                }

                if (entry.Amount <= 0)
                {
                    account.ProcessedTransactionIds.Remove(entry.TransactionId);
                    return Task.FromResult(new LedgerPostingResult(
                        Applied: false,
                        IsDuplicate: false,
                        ResultingBalance: account.Balance,
                        RejectionReason: "AmountMustBePositive"));
                }

                decimal delta = entry.EntryType switch
                {
                    LedgerEntryType.Deposit => entry.Amount,
                    LedgerEntryType.Refund => entry.Amount,
                    LedgerEntryType.Withdrawal => -entry.Amount,
                    LedgerEntryType.Chargeback => -entry.Amount,
                    _ => throw new ArgumentOutOfRangeException(nameof(entry.EntryType))
                };

                decimal nextBalance = account.Balance + delta;
                if (nextBalance < 0)
                {
                    account.ProcessedTransactionIds.Remove(entry.TransactionId);
                    return Task.FromResult(new LedgerPostingResult(
                        Applied: false,
                        IsDuplicate: false,
                        ResultingBalance: account.Balance,
                        RejectionReason: "InsufficientFunds"));
                }

                account.Balance = nextBalance;
                return Task.FromResult(new LedgerPostingResult(
                    Applied: true,
                    IsDuplicate: false,
                    ResultingBalance: account.Balance));
            }
        }

        private sealed class AccountState
        {
            public object SyncRoot { get; } = new();
            public decimal Balance { get; set; }
            public HashSet<string> ProcessedTransactionIds { get; } = new(StringComparer.OrdinalIgnoreCase);
        }
    }
}
