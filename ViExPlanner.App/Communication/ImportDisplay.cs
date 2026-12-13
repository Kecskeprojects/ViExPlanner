using System.Globalization;
using ViExPlanner.Core.Communication;
using ViExPlanner.Core.Tools;

namespace ViExPlanner.App.Communication;

/// <summary>The outcome of importing one file in this session, as shown on the Import page.</summary>
public sealed record ImportOutcome
{
    public required string FileName { get; init; }

    public bool Succeeded { get; init; }

    public string Headline { get; init; } = "";

    public string Details { get; init; } = "";

    public IReadOnlyList<string> Warnings { get; init; } = [];

    public bool HasWarnings => Warnings.Count > 0;

    /// <summary>Names the accounts this file brought into money.db, so they can be given a name.</summary>
    public string NewAccountsText { get; init; } = "";

    public bool HasNewAccounts => NewAccountsText.Length > 0;

    /// <param name="accounts">money.db's accounts after the import, for their names.</param>
    public static ImportOutcome From(ImportResult result, AccountDirectory accounts)
    {
        var record = result.Record;
        var export = result.Export;
        var parts = new List<string> { $"{record.Added} new", $"{record.Duplicates} already stored" };
        if (record.PendingBooked > 0)
            parts.Add($"{record.PendingBooked} pending now booked");
        if (record.PendingDropped > 0)
            parts.Add($"{record.PendingDropped} pending no longer listed (removed)");

        var pending = export.Transactions.Count(t => t.IsPending);
        var details = new List<string>
        {
            $"Sheet “{export.SheetName}”, header on row {export.HeaderRow}",
            $"period {Text.Period(export.From, export.To)}",
        };
        if (export.QueriedAt is { } queriedAt)
            details.Add($"downloaded {Text.Time(queriedAt)}");
        details.Add($"{export.Transactions.Count} rows, {pending} pending");
        var covered = record.Accounts.ToHashSet();
        details.Add($"accounts: {string.Join(", ", accounts.All.Where(a => covered.Contains(a.AccountNumber)).Select(a => a.Label))}");

        var newAccounts = result.NewAccounts.Select(accounts.Label).ToList();
        var newAccountsText = newAccounts.Count switch
        {
            0 => "",
            1 => $"New account: {newAccounts[0]}. You can give it a name under Accounts in money.db.",
            _ => $"{newAccounts.Count} new accounts: {string.Join(", ", newAccounts)}. You can give them names under Accounts in money.db.",
        };

        return new ImportOutcome
        {
            FileName = record.FileName,
            Succeeded = true,
            Headline = string.Join(" · ", parts),
            Details = string.Join(" · ", details),
            Warnings = export.Warnings.Select(w => w.ToString()).ToList(),
            NewAccountsText = newAccountsText,
        };
    }

    public static ImportOutcome Failed(string fileName, string reason) =>
        new() { FileName = fileName, Succeeded = false, Headline = "Not imported", Details = reason };
}

/// <summary>One past import, as listed on the Import page.</summary>
public sealed record ImportHistoryRow(string FileName, string Details)
{
    public static ImportHistoryRow From(ImportRecord record) => new(
        record.FileName,
        $"{Text.Period(record.From, record.To)} · {record.Added} new, {record.Duplicates} already stored · " +
        $"imported {Text.Time(record.ImportedAt)}");
}

file static class Text
{
    public static string Time(DateTime value) => value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    public static string Period(DateOnly? from, DateOnly? to) =>
        from is null && to is null
            ? "period not given"
            : $"{from?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "?"} – {to?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "?"}";
}
