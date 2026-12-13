using System.Globalization;
using ViExPlanner.Core.Communication;
using ViExPlanner.Core.Tools;

namespace ViExPlanner.App.Communication;

/// <summary>A transaction as one line of the Transactions grid.</summary>
/// <param name="Account">The account it was booked on, for its name.</param>
/// <param name="Group">The group it is listed under (unused when not grouping).</param>
/// <param name="GroupSummary">Its group's count and totals, shown in the group header.</param>
/// <param name="GroupIndex">Its group's place in the list, so sorting a column keeps the groups in order.</param>
public sealed record TransactionRow(Transaction Transaction, Account Account, string Group, string GroupSummary, int GroupIndex)
{
    /// <inheritdoc cref="Account.Label"/>
    public string AccountLabel => Account.Label;

    public DateTime Time => Transaction.Time;

    public string TimeText => Transaction.Time.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    public bool IsPending => Transaction.IsPending;

    public string CounterpartyName => Transaction.CounterpartyName;

    public string BankCategory => Transaction.BankCategory;

    public string Note => Transaction.Note;

    public decimal Amount => Transaction.Amount;

    public string AmountText => MoneyText.Format(Transaction.Amount, Transaction.Currency, showPlus: true);

    public bool IsIncome => Transaction.Amount > 0;
}
