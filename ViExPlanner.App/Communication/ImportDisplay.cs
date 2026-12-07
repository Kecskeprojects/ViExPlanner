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

    public static ImportOutcome From(ImportResult result)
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
        details.Add($"accounts: {string.Join(", ", export.CoveredAccounts.Select(AccountNumbers.Format))}");

        return new ImportOutcome
        {
            FileName = record.FileName,
            Succeeded = true,
            Headline = string.Join(" · ", parts),
            Details = string.Join(" · ", details),
            Warnings = export.Warnings.Select(w => w.ToString()).ToList(),
        };
    }

    public static ImportOutcome Failed(string fileName, string reason) =>
        new() { FileName = fileName, Succeeded = false, Headline = "Not imported", Details = reason };
}

/// <summary>One account in money.db, as listed on the Import page.</summary>
public sealed record AccountRow(string Label, string Details)
{
    public static AccountRow From(AccountSummary summary)
    {
        var pending = summary.PendingCount > 0 ? $" ({summary.PendingCount} pending)" : "";
        return new AccountRow(
            AccountNumbers.Format(summary.AccountNumber),
            $"{string.Join(", ", summary.Currencies)} · {summary.Count} transactions{pending} · " +
            $"{Text.Date(summary.First)} – {Text.Date(summary.Last)}");
    }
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
    public static string Date(DateTime value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string Time(DateTime value) => value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    public static string Period(DateOnly? from, DateOnly? to) =>
        from is null && to is null
            ? "period not given"
            : $"{from?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "?"} – {to?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "?"}";
}
