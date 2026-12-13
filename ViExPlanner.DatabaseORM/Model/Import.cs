namespace ViExPlanner.DatabaseORM.Model;

/// <summary>One imported export file, with what importing it changed.</summary>
public class Import
{
    public int ImportId { get; set; }

    public string FileName { get; set; } = null!;

    public DateTime ImportedAt { get; set; }

    /// <summary>Lekérdezés időpontja: when the export was downloaded.</summary>
    public DateTime? QueriedAt { get; set; }

    /// <summary>Lekérdezés kezdete.</summary>
    public DateOnly? From { get; set; }

    /// <summary>Lekérdezés vége.</summary>
    public DateOnly? To { get; set; }

    public int RowsRead { get; set; }

    public int Added { get; set; }

    public int Duplicates { get; set; }

    public int PendingBooked { get; set; }

    public int PendingDropped { get; set; }

    /// <summary>The accounts the export speaks for (named above its header, else those in its rows).</summary>
    public virtual ICollection<Account> Accounts { get; set; } = [];

    /// <summary>The transactions this import stored.</summary>
    public virtual ICollection<Transaction> Transactions { get; set; } = [];
}
