using ViExPlanner.Core.Tools;

namespace ViExPlanner.Core.Communication;

/// <summary>One of my own accounts, as money.db knows it. Any import can bring a new one.</summary>
public sealed record Account
{
    /// <summary>Without spaces or dashes, as the transactions store it.</summary>
    public required string AccountNumber { get; init; }

    /// <summary>The short name given to it on the Import page; empty until then.</summary>
    public string Name { get; init; } = "";

    public bool HasName => Name.Length > 0;

    /// <summary>The name, or the formatted number while there is none.</summary>
    public string Label => HasName ? Name : AccountNumbers.Format(AccountNumber);
}
