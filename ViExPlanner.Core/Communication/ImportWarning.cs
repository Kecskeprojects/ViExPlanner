namespace ViExPlanner.Core.Communication;

/// <summary>Something the reader noticed in a bank export.</summary>
/// <param name="Row">The Excel row number, or null when it is about the whole file.</param>
/// <param name="Message">What was noticed, in words the user can act on.</param>
public sealed record ImportWarning(int? Row, string Message)
{
    public override string ToString() => Row is { } row ? $"Row {row}: {Message}" : Message;
}
