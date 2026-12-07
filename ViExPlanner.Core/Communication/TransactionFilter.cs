namespace ViExPlanner.Core.Communication;

/// <summary>Which transactions a list shows. An empty or null part matches everything.</summary>
public sealed record TransactionFilter
{
    /// <summary>Every word must appear in the name, note, category, type, counterparty account or amount.</summary>
    public string Search { get; init; } = "";

    public string? AccountNumber { get; init; }

    public int? Year { get; init; }

    public MoneyDirection Direction { get; init; }

    public BookingStatus Status { get; init; }
}
