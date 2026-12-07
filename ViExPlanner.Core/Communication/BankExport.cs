namespace ViExPlanner.Core.Communication;

/// <summary>Everything read from one bank export file.</summary>
public sealed record BankExport
{
    public required string FileName { get; init; }

    public required string SheetName { get; init; }

    /// <summary>The Excel row that holds the column names.</summary>
    public required int HeaderRow { get; init; }

    /// <summary>Lekérdezés időpontja: when the export was downloaded.</summary>
    public DateTime? QueriedAt { get; init; }

    /// <summary>Lekérdezés kezdete. The bank filters booked rows by booking date.</summary>
    public DateOnly? From { get; init; }

    /// <summary>Lekérdezés vége.</summary>
    public DateOnly? To { get; init; }

    /// <summary>The accounts named above the header (Számlaszám), without spaces or dashes.</summary>
    public IReadOnlyList<string> Accounts { get; init; } = [];

    public required IReadOnlyList<Transaction> Transactions { get; init; }

    public IReadOnlyList<ImportWarning> Warnings { get; init; } = [];

    /// <summary>
    /// True when the export runs up to the day it was downloaded, so it lists every payment
    /// that was pending at that moment.
    /// </summary>
    public bool CoversQueryDay => QueriedAt is { } queriedAt && To is { } to && to >= DateOnly.FromDateTime(queriedAt);

    /// <summary>The accounts this export speaks for: those named above the header, else those in its rows.</summary>
    public IReadOnlySet<string> CoveredAccounts =>
        (Accounts.Count > 0 ? Accounts : Transactions.Select(t => t.AccountNumber)).ToHashSet();
}
