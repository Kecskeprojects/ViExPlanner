namespace ViExPlanner.Core.Communication;

/// <summary>Transactions that share a period, a counterparty or a category.</summary>
public sealed record TransactionGroup
{
    /// <summary>The group's name, as shown (e.g. "2026 Q4", "December 2026", "PAYPAL *SPOTIFY").</summary>
    public required string Key { get; init; }

    /// <summary>Newest first.</summary>
    public required IReadOnlyList<Transaction> Transactions { get; init; }

    /// <summary>Sum of the amounts per currency.</summary>
    public required IReadOnlyDictionary<string, decimal> Totals { get; init; }
}
