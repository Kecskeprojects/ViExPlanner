namespace ViExPlanner.Core.Communication;

/// <summary>What money.db holds for one account.</summary>
public sealed record AccountSummary
{
    public required string AccountNumber { get; init; }

    public required IReadOnlyList<string> Currencies { get; init; }

    public int Count { get; init; }

    public int PendingCount { get; init; }

    public DateTime First { get; init; }

    public DateTime Last { get; init; }
}
