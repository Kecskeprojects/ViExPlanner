namespace ViExPlanner.DatabaseORM.Model;

/// <summary>One of my own accounts. An import adds the accounts it brings; the name is set on the Import page.</summary>
public class Account
{
    public int AccountId { get; set; }

    /// <summary>Without spaces or dashes. Unique.</summary>
    public string AccountNumber { get; set; } = null!;

    /// <summary>Empty until a name is given.</summary>
    public string Name { get; set; } = "";

    public virtual ICollection<Transaction> Transactions { get; set; } = [];

    /// <summary>The imports whose export listed this account.</summary>
    public virtual ICollection<Import> Imports { get; set; } = [];
}
