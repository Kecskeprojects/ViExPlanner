namespace ViExPlanner.Core.Communication;

/// <summary>One finished import, as kept in the Imports table.</summary>
public sealed record ImportRecord
{
    public long Id { get; init; }

    public required string FileName { get; init; }

    public required DateTime ImportedAt { get; init; }

    public DateTime? QueriedAt { get; init; }

    public DateOnly? From { get; init; }

    public DateOnly? To { get; init; }

    public IReadOnlyList<string> Accounts { get; init; } = [];

    public int RowsRead { get; init; }

    public int Added { get; init; }

    public int Duplicates { get; init; }

    public int PendingBooked { get; init; }

    public int PendingDropped { get; init; }
}
