namespace ViExPlanner.Core.Communication;

/// <summary>What money.db holds for one account.</summary>
public sealed record AccountSummary
{
    public required Account Account { get; init; }

    public string AccountNumber => Account.AccountNumber;

    public IReadOnlyList<string> Currencies { get; init; } = [];

    public int Count { get; init; }

    public int PendingCount { get; init; }

    /// <summary>The oldest transaction's time; null for an account with none yet.</summary>
    public DateTime? First { get; init; }

    public DateTime? Last { get; init; }
}
