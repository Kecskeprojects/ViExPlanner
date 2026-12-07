namespace ViExPlanner.Core.Communication;

/// <summary>How the transaction list is split into groups.</summary>
public enum GroupBy
{
    None,
    Year,
    Quarter,
    Month,
    Counterparty,
    Category,
}
