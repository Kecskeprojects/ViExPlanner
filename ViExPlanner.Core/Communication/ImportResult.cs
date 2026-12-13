namespace ViExPlanner.Core.Communication;

/// <summary>The stored import together with the export it came from (for its warnings and details).</summary>
public sealed record ImportResult(ImportRecord Record, BankExport Export)
{
    /// <summary>Account numbers money.db had not seen before this import.</summary>
    public IReadOnlyList<string> NewAccounts { get; init; } = [];
}
