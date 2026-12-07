using System.Globalization;
using ViExPlanner.Core.Communication;

namespace ViExPlanner.Core.Tools;

public static class TransactionFiltering
{
    private static readonly CompareInfo Comparer = CultureInfo.InvariantCulture.CompareInfo;

    /// <summary>Case and accents are ignored: "kavezo" finds "Kávézó".</summary>
    private const CompareOptions SearchOptions = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    public static IEnumerable<Transaction> Apply(IEnumerable<Transaction> transactions, TransactionFilter filter)
    {
        var words = filter.Search.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return transactions.Where(transaction => Matches(transaction, filter, words));
    }

    public static bool Matches(Transaction transaction, TransactionFilter filter) =>
        Matches(transaction, filter, filter.Search.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static bool Matches(Transaction transaction, TransactionFilter filter, string[] words)
    {
        if (filter.AccountNumber is { } account && transaction.AccountNumber != account)
            return false;
        if (filter.Year is { } year && transaction.Time.Year != year)
            return false;

        var directionMatches = filter.Direction switch
        {
            MoneyDirection.MoneyIn => transaction.Amount > 0,
            MoneyDirection.MoneyOut => transaction.Amount < 0,
            _ => true,
        };
        var statusMatches = filter.Status switch
        {
            BookingStatus.Booked => !transaction.IsPending,
            BookingStatus.Pending => transaction.IsPending,
            _ => true,
        };
        return directionMatches && statusMatches && words.All(word => ContainsWord(transaction, word));
    }

    private static bool ContainsWord(Transaction transaction, string word)
    {
        string[] fields =
        [
            transaction.CounterpartyName, transaction.Note, transaction.BankCategory, transaction.TransactionType,
            transaction.CounterpartyAccount, Math.Abs(transaction.Amount).ToString(CultureInfo.InvariantCulture),
        ];
        return fields.Any(field => Comparer.IndexOf(field, word, SearchOptions) >= 0);
    }
}
