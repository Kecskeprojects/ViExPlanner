using System.Globalization;
using ViExPlanner.Core.Communication;

namespace ViExPlanner.Core.Tools;

/// <summary>Splits transactions into years, quarters, months, counterparties or categories.</summary>
public static class PeriodGrouping
{
    public const string NoName = "(no name)";
    public const string NoCategory = "(no category)";

    public static string KeyOf(Transaction transaction, GroupBy by) => by switch
    {
        GroupBy.Year => transaction.Time.Year.ToString(CultureInfo.InvariantCulture),
        GroupBy.Quarter => $"{transaction.Time.Year} Q{(transaction.Time.Month + 2) / 3}",
        GroupBy.Month => transaction.Time.ToString("MMMM yyyy", CultureInfo.InvariantCulture),
        GroupBy.Counterparty => transaction.CounterpartyName.Length > 0 ? transaction.CounterpartyName : NoName,
        GroupBy.Category => transaction.BankCategory.Length > 0 ? transaction.BankCategory : NoCategory,
        _ => "",
    };

    /// <summary>
    /// Groups in display order: periods newest first; counterparties and categories by how much
    /// money they moved, largest first. With <see cref="GroupBy.None"/>, one group holds everything.
    /// </summary>
    public static IReadOnlyList<TransactionGroup> Group(IEnumerable<Transaction> transactions, GroupBy by)
    {
        var groups = transactions
            .GroupBy(transaction => KeyOf(transaction, by))
            .Select(group => new TransactionGroup
            {
                Key = group.Key,
                Transactions = group.OrderByDescending(t => t.Time).ThenByDescending(t => t.Id).ToList(),
                Totals = Totals(group),
            });

        return by is GroupBy.Counterparty or GroupBy.Category
            ? groups.OrderByDescending(g => g.Transactions.Sum(t => Math.Abs(t.Amount)))
                .ThenBy(g => g.Key, StringComparer.CurrentCulture)
                .ToList()
            : groups.OrderByDescending(g => g.Transactions[0].Time).ToList();
    }

    /// <summary>Sum of the amounts per currency.</summary>
    public static IReadOnlyDictionary<string, decimal> Totals(IEnumerable<Transaction> transactions) =>
        transactions
            .GroupBy(t => t.Currency)
            .ToDictionary(g => g.Key, g => g.Sum(t => t.Amount));
}
