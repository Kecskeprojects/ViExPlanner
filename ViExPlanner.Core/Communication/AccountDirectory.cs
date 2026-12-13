namespace ViExPlanner.Core.Communication;

/// <summary>
/// The accounts in money.db, looked up by number. Lists show them named first (by name), then the
/// ones without a name (by number).
/// </summary>
public sealed class AccountDirectory
{
    private readonly Dictionary<string, Account> byNumber;

    public AccountDirectory(IEnumerable<Account> accounts)
    {
        All = accounts
            .DistinctBy(account => account.AccountNumber)
            .OrderBy(account => account.HasName ? 0 : 1)
            .ThenBy(account => account.Name, StringComparer.InvariantCultureIgnoreCase)
            .ThenBy(account => account.AccountNumber, StringComparer.Ordinal)
            .ToList();
        byNumber = All.ToDictionary(account => account.AccountNumber);
    }

    public static AccountDirectory Empty { get; } = new([]);

    /// <summary>In display order.</summary>
    public IReadOnlyList<Account> All { get; }

    /// <summary>The stored account, or an unnamed one for a number money.db does not list.</summary>
    public Account Find(string accountNumber) =>
        byNumber.TryGetValue(accountNumber, out var account) ? account : new Account { AccountNumber = accountNumber };

    /// <inheritdoc cref="Account.Label"/>
    public string Label(string accountNumber) => Find(accountNumber).Label;
}
