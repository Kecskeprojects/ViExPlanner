namespace ViExPlanner.DatabaseORM.Model;

/// <summary>One row of a bank export. The column names are in <see cref="Core.Communication.Transaction"/>.</summary>
public class Transaction
{
    public int TransactionId { get; set; }

    /// <summary>The import that stored this row.</summary>
    public int ImportId { get; set; }

    public int AccountId { get; set; }

    public string CounterpartyAccount { get; set; } = "";

    public string CounterpartyName { get; set; } = "";

    public string TransactionType { get; set; } = "";

    public string Note { get; set; } = "";

    public string BankCategory { get; set; } = "";

    /// <summary>Unique per account. A pending row's id changes when the bank books it.</summary>
    public string BankId { get; set; } = null!;

    public DateTime Time { get; set; }

    /// <summary>Null while the transaction is pending.</summary>
    public DateOnly? BookingDate { get; set; }

    public decimal Amount { get; set; }

    public string Currency { get; set; } = null!;

    public virtual Import Import { get; set; } = null!;

    public virtual Account Account { get; set; } = null!;
}
