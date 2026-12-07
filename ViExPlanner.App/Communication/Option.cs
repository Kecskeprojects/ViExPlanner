namespace ViExPlanner.App.Communication;

/// <summary>A choice in a drop-down: what it says and what it stands for.</summary>
public sealed record Option<T>(string Label, T Value);
