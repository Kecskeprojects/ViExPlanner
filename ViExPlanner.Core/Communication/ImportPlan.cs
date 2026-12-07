namespace ViExPlanner.Core.Communication;

/// <summary>What importing one export changes in money.db. Worked out before anything is written.</summary>
public sealed record ImportPlan
{
    /// <summary>Rows that are not stored yet.</summary>
    public required IReadOnlyList<Transaction> ToInsert { get; init; }

    /// <summary>Stored pending rows to delete: booked by now, or no longer reported by the bank.</summary>
    public required IReadOnlyList<long> PendingToRemove { get; init; }

    /// <summary>Rows already stored (or listed twice in the file).</summary>
    public int Duplicates { get; init; }

    /// <summary>Stored pending rows replaced by their booked version from this export.</summary>
    public int PendingBooked { get; init; }

    /// <summary>Stored pending rows the bank no longer lists: cancelled card payments.</summary>
    public int PendingDropped { get; init; }
}
