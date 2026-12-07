using ViExPlanner.Core.Communication;

namespace ViExPlanner.Core.Tools;

/// <summary>
/// Decides what an export adds to the stored transactions. Exports may overlap, so a booked row is
/// stored once per account and Banki azonosító. A pending row gets a new id when the bank books
/// it, so its booked version is recognised by account, minute and amount instead.
/// </summary>
public static class ImportMerger
{
    public static ImportPlan Plan(IReadOnlyCollection<Transaction> stored, BankExport export)
    {
        var storedKeys = stored.Select(Key).ToHashSet();
        var storedPending = stored.Where(t => t.IsPending).ToList();
        var storedBookedByMinute = stored.Where(t => !t.IsPending).ToLookup(MinuteKey);

        var seenInFile = new HashSet<(string, string)>();
        var toInsert = new List<Transaction>();
        var pendingToRemove = new HashSet<long>();
        var duplicates = 0;
        var pendingBooked = 0;

        foreach (var transaction in export.Transactions)
        {
            var key = Key(transaction);
            if (storedKeys.Contains(key) || !seenInFile.Add(key))
            {
                duplicates++;
                continue;
            }

            if (transaction.IsPending)
            {
                // An older export lists as pending what a newer import already stored as booked.
                if (storedBookedByMinute[MinuteKey(transaction)].Any(booked => SamePayment(booked, transaction)))
                {
                    duplicates++;
                    continue;
                }
            }
            else
            {
                var bookedVersionOf = storedPending.FirstOrDefault(pending =>
                    !pendingToRemove.Contains(pending.Id) && SamePayment(pending, transaction));
                if (bookedVersionOf is not null)
                {
                    pendingToRemove.Add(bookedVersionOf.Id);
                    pendingBooked++;
                }
            }
            toInsert.Add(transaction);
        }

        var pendingDropped = DropCancelledPending(storedPending, export, pendingToRemove);
        return new ImportPlan
        {
            ToInsert = toInsert,
            PendingToRemove = pendingToRemove.ToList(),
            Duplicates = duplicates,
            PendingBooked = pendingBooked,
            PendingDropped = pendingDropped,
        };
    }

    /// <summary>
    /// An export that runs up to its download day lists every payment pending at that moment. A
    /// stored pending row it does not list, from inside its period, was cancelled (or booked, and
    /// then its booked row is in this export). Rows from before the period are left alone: their
    /// booked version may be in an export not imported yet.
    /// </summary>
    private static int DropCancelledPending(List<Transaction> storedPending, BankExport export, HashSet<long> pendingToRemove)
    {
        if (!export.CoversQueryDay || export.From is not { } from)
            return 0;

        var accounts = export.CoveredAccounts;
        var listed = export.Transactions.Select(Key).ToHashSet();
        var dropped = 0;
        foreach (var pending in storedPending)
        {
            if (!pendingToRemove.Contains(pending.Id)
                && accounts.Contains(pending.AccountNumber)
                && DateOnly.FromDateTime(pending.Time) >= from
                && !listed.Contains(Key(pending)))
            {
                pendingToRemove.Add(pending.Id);
                dropped++;
            }
        }
        return dropped;
    }

    /// <summary>
    /// The same card payment seen twice: same account, currency and minute, and the same amount or
    /// the same counterparty (a foreign-currency amount can change when it is booked).
    /// </summary>
    private static bool SamePayment(Transaction a, Transaction b) =>
        a.AccountNumber == b.AccountNumber
        && a.Currency == b.Currency
        && MinuteKey(a) == MinuteKey(b)
        && Math.Sign(a.Amount) == Math.Sign(b.Amount)
        && (a.Amount == b.Amount
            || string.Equals(a.CounterpartyName, b.CounterpartyName, StringComparison.OrdinalIgnoreCase));

    private static (string Account, string Id) Key(Transaction transaction) =>
        (transaction.AccountNumber, transaction.BankId);

    private static (string Account, DateTime Minute) MinuteKey(Transaction transaction) =>
        (transaction.AccountNumber, new DateTime(transaction.Time.Year, transaction.Time.Month, transaction.Time.Day,
            transaction.Time.Hour, transaction.Time.Minute, 0));
}
