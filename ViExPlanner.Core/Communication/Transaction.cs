namespace ViExPlanner.Core.Communication;

/// <summary>One transaction on one account: a row of the bank's export, as kept in money.db.</summary>
public sealed record Transaction
{
    /// <summary>Database key; 0 until the row is stored.</summary>
    public long Id { get; init; }

    /// <summary>The import that stored this row; 0 until the row is stored.</summary>
    public long ImportId { get; init; }

    /// <summary>Számlaszám: the account the transaction is on, without spaces or dashes.</summary>
    public required string AccountNumber { get; init; }

    /// <summary>Ellenoldali számlaszám: empty for most rows (card payments, fees).</summary>
    public string CounterpartyAccount { get; init; } = "";

    /// <summary>Ellenoldali név.</summary>
    public string CounterpartyName { get; init; } = "";

    /// <summary>Forgalom típusa: empty while the transaction is pending.</summary>
    public string TransactionType { get; init; } = "";

    /// <summary>Közlemény.</summary>
    public string Note { get; init; } = "";

    /// <summary>Tranzakció kategória: the bank's own category.</summary>
    public string BankCategory { get; init; } = "";

    /// <summary>
    /// Banki azonosító. Unique per account once booked. A pending row has an id of a different
    /// form, which changes when the bank books it.
    /// </summary>
    public required string BankId { get; init; }

    /// <summary>Tranzakció időpontja.</summary>
    public required DateTime Time { get; init; }

    /// <summary>Könyvelés dátuma; null while the transaction is pending.</summary>
    public DateOnly? BookingDate { get; init; }

    /// <summary>Összeg: negative when money leaves the account.</summary>
    public required decimal Amount { get; init; }

    /// <summary>Devizanem, e.g. HUF or EUR.</summary>
    public required string Currency { get; init; }

    /// <summary>True until the bank books the transaction.</summary>
    public bool IsPending => BookingDate is null;
}
