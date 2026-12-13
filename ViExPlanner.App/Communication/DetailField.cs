using System.Globalization;
using ViExPlanner.Core.Communication;
using ViExPlanner.Core.Tools;

namespace ViExPlanner.App.Communication;

/// <summary>One column of the selected transaction, with the bank's column name beside it.</summary>
public sealed record DetailField(string Label, string Column, string Value)
{
    public static IReadOnlyList<DetailField> For(Transaction transaction, Account account) =>
    [
        new("Account", BankExportReader.AccountColumn,
            account.HasName ? $"{account.Name}\n{AccountNumbers.Format(account.AccountNumber)}" : account.Label),
        new("Counterparty account", BankExportReader.CounterpartyAccountColumn, OrEmpty(AccountNumbers.Format(transaction.CounterpartyAccount))),
        new("Counterparty", BankExportReader.CounterpartyNameColumn, OrEmpty(transaction.CounterpartyName)),
        new("Type", BankExportReader.TypeColumn, OrEmpty(transaction.TransactionType, transaction.IsPending ? "(empty while pending)" : "(empty)")),
        new("Note", BankExportReader.NoteColumn, OrEmpty(transaction.Note)),
        new("Bank category", BankExportReader.CategoryColumn, OrEmpty(transaction.BankCategory)),
        new("Bank ID", BankExportReader.BankIdColumn, transaction.BankId),
        new("Time", BankExportReader.TimeColumn, transaction.Time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)),
        new("Booked", BankExportReader.BookingDateColumn,
            transaction.BookingDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "not yet (pending)"),
        new("Amount", $"{BankExportReader.AmountColumn}, {BankExportReader.CurrencyColumn}",
            MoneyText.Format(transaction.Amount, transaction.Currency, showPlus: true)),
    ];

    private static string OrEmpty(string value, string empty = "(empty)") => value.Length > 0 ? value : empty;
}
