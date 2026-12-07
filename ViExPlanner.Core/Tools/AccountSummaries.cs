using ViExPlanner.Core.Communication;

namespace ViExPlanner.Core.Tools;

/// <summary>Per-account overview of the stored transactions.</summary>
public static class AccountSummaries
{
    public static IReadOnlyList<AccountSummary> Build(IEnumerable<Transaction> transactions) =>
        transactions
            .GroupBy(t => t.AccountNumber)
            .Select(account => new AccountSummary
            {
                AccountNumber = account.Key,
                Currencies = account.Select(t => t.Currency).Distinct().Order(StringComparer.Ordinal).ToList(),
                Count = account.Count(),
                PendingCount = account.Count(t => t.IsPending),
                First = account.Min(t => t.Time),
                Last = account.Max(t => t.Time),
            })
            .OrderByDescending(summary => summary.Count)
            .ToList();
}
