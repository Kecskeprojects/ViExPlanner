namespace ViExPlanner.DatabaseORM.Model;

/// <summary>One account an import's export covered: the join between <see cref="Import"/> and <see cref="Account"/>.</summary>
public class ImportAccount
{
    public int ImportId { get; set; }

    public int AccountId { get; set; }

    public virtual Import Import { get; set; } = null!;

    public virtual Account Account { get; set; } = null!;
}
