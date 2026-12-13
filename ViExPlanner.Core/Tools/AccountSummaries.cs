using ViExPlanner.Core.Communication;

namespace ViExPlanner.Core.Tools;

/// <summary>Per-account overview of the stored transactions.</summary>
public static class AccountSummaries
{
    /// <summary>
    /// One summary per account in <paramref name="accounts"/>, in its order, including accounts with no
    /// transactions yet. An account that only the transactions know of comes last.
    /// </summary>
    public static IReadOnlyList<AccountSummary> Build(IEnumerable<Transaction> transactions, AccountDirectory accounts)
    {
        var byAccount = transactions.GroupBy(t => t.AccountNumber).ToDictionary(g => g.Key, g => g.ToList());
        var unlisted = byAccount.Keys
            .Where(number => !accounts.All.Any(account => account.AccountNumber == number))
            .Order(StringComparer.Ordinal)
            .Select(number => new Account { AccountNumber = number });

        return accounts.All.Concat(unlisted)
            .Select(account => byAccount.TryGetValue(account.AccountNumber, out var rows)
                ? new AccountSummary
                {
                    Account = account,
                    Currencies = rows.Select(t => t.Currency).Distinct().Order(StringComparer.Ordinal).ToList(),
                    Count = rows.Count,
                    PendingCount = rows.Count(t => t.IsPending),
                    First = rows.Min(t => t.Time),
                    Last = rows.Max(t => t.Time),
                }
                : new AccountSummary { Account = account })
            .ToList();
    }
}
