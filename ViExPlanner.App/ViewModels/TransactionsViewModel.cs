using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ViExPlanner.App.Communication;
using ViExPlanner.App.Tools;
using ViExPlanner.Core.Communication;
using ViExPlanner.Core.Tools;

namespace ViExPlanner.App.ViewModels;

public sealed partial class TransactionsViewModel : PageViewModel
{
    private static readonly CultureInfo Hungarian = CultureInfo.GetCultureInfo("hu-HU");
    private static readonly Option<string?> AllAccounts = new("All accounts", null);
    private static readonly Option<int?> AllYears = new("All years", null);

    private static readonly IReadOnlyList<Option<MoneyDirection>> DirectionOptions =
    [
        new("Money in and out", MoneyDirection.All),
        new("Money in", MoneyDirection.MoneyIn),
        new("Money out", MoneyDirection.MoneyOut),
    ];

    private static readonly IReadOnlyList<Option<BookingStatus>> StatusOptions =
    [
        new("Booked and pending", BookingStatus.All),
        new("Booked only", BookingStatus.Booked),
        new("Pending only", BookingStatus.Pending),
    ];

    private static readonly IReadOnlyList<Option<GroupBy>> GroupingOptions =
    [
        new("No grouping", GroupBy.None),
        new("Year", GroupBy.Year),
        new("Quarter", GroupBy.Quarter),
        new("Month", GroupBy.Month),
        new("Counterparty", GroupBy.Counterparty),
        new("Category", GroupBy.Category),
    ];

    private readonly Action openImport;
    private IReadOnlyList<Transaction> transactions = [];
    private AccountDirectory accounts = AccountDirectory.Empty;
    private bool loading;

    [ObservableProperty]
    private string searchText = "";

    [ObservableProperty]
    private Option<string?>? selectedAccount = AllAccounts;

    [ObservableProperty]
    private Option<int?>? selectedYear = AllYears;

    [ObservableProperty]
    private Option<MoneyDirection> selectedDirection = DirectionOptions[0];

    [ObservableProperty]
    private Option<BookingStatus> selectedStatus = StatusOptions[0];

    [ObservableProperty]
    private Option<GroupBy> selectedGrouping = GroupingOptions[3];

    [ObservableProperty]
    private ICollectionView? rows;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Details), nameof(HasSelection), nameof(HasNoSelection), nameof(SelectedAmountText), nameof(SelectedTitle),
        nameof(SameCounterpartyText), nameof(HasSameCounterparty))]
    private TransactionRow? selectedRow;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoTransactions))]
    private bool hasTransactions;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowNoMatches))]
    private bool hasMatches;

    [ObservableProperty]
    private string countText = "";

    [ObservableProperty]
    private string pendingText = "";

    [ObservableProperty]
    private string moneyInText = "";

    [ObservableProperty]
    private string moneyOutText = "";

    [ObservableProperty]
    private string netText = "";

    public TransactionsViewModel(Action openImport) => this.openImport = openImport;

    public override string Title => "Transactions";

    public override string Glyph => "";

    public ObservableCollection<Option<string?>> Accounts { get; } = [AllAccounts];

    public ObservableCollection<Option<int?>> Years { get; } = [AllYears];

    public IReadOnlyList<Option<MoneyDirection>> Directions => DirectionOptions;

    public IReadOnlyList<Option<BookingStatus>> Statuses => StatusOptions;

    public IReadOnlyList<Option<GroupBy>> Groupings => GroupingOptions;

    public bool HasNoTransactions => !HasTransactions;

    public bool ShowNoMatches => HasTransactions && !HasMatches;

    public bool HasSelection => SelectedRow is not null;

    public bool HasNoSelection => SelectedRow is null;

    public IReadOnlyList<DetailField> Details => SelectedRow is { } row ? DetailField.For(row.Transaction, row.Account) : [];

    public string SelectedTitle => SelectedRow is { } row
        ? row.CounterpartyName.Length > 0 ? row.CounterpartyName : row.Transaction.TransactionType
        : "";

    public string SelectedAmountText => SelectedRow?.AmountText ?? "";

    public bool HasSameCounterparty => SameCounterparty().Count > 1;

    /// <summary>Every stored transaction with the selected one's counterparty, whatever the filters.</summary>
    public string SameCounterpartyText
    {
        get
        {
            var same = SameCounterparty();
            if (same.Count < 2)
                return "";
            var first = same.Min(t => t.Time).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return $"{same.Count} transactions since {first}, {MoneyText.FormatTotals(PeriodGrouping.Totals(same))} in total.";
        }
    }

    /// <summary>Takes the transactions from money.db (newest first) and keeps the filters where they can stay.</summary>
    public void Load(IReadOnlyList<Transaction> stored, AccountDirectory storedAccounts)
    {
        transactions = stored;
        accounts = storedAccounts;
        HasTransactions = stored.Count > 0;

        loading = true;
        try
        {
            // Only accounts with transactions: choosing one listed in a header alone would always show nothing.
            var account = SelectedAccount?.Value;
            Accounts.ReplaceAll(AccountSummaries.Build(stored, accounts)
                .Where(summary => summary.Count > 0)
                .Select(summary => new Option<string?>(
                    $"{summary.Account.Label} · {string.Join(", ", summary.Currencies)}",
                    summary.AccountNumber))
                .Prepend(AllAccounts));
            SelectedAccount = Accounts.FirstOrDefault(option => option.Value == account) ?? AllAccounts;

            var year = SelectedYear?.Value;
            Years.ReplaceAll(stored.Select(t => t.Time.Year).Distinct().OrderDescending()
                .Select(y => new Option<int?>(y.ToString(CultureInfo.InvariantCulture), y))
                .Prepend(AllYears));
            SelectedYear = Years.FirstOrDefault(option => option.Value == year) ?? AllYears;
        }
        finally
        {
            loading = false;
        }
        Refresh();
    }

    /// <summary>After an account got a new name: the same transactions, relabelled.</summary>
    public void SetAccounts(AccountDirectory storedAccounts) => Load(transactions, storedAccounts);

    partial void OnSearchTextChanged(string value) => Refresh();

    partial void OnSelectedAccountChanged(Option<string?>? value) => Refresh();

    partial void OnSelectedYearChanged(Option<int?>? value) => Refresh();

    partial void OnSelectedDirectionChanged(Option<MoneyDirection> value) => Refresh();

    partial void OnSelectedStatusChanged(Option<BookingStatus> value) => Refresh();

    partial void OnSelectedGroupingChanged(Option<GroupBy> value) => Refresh();

    [RelayCommand]
    private void ClearFilters()
    {
        loading = true;
        try
        {
            SearchText = "";
            SelectedAccount = AllAccounts;
            SelectedYear = AllYears;
            SelectedDirection = DirectionOptions[0];
            SelectedStatus = StatusOptions[0];
        }
        finally
        {
            loading = false;
        }
        Refresh();
    }

    [RelayCommand]
    private void ShowSameCounterparty()
    {
        if (SelectedRow is { CounterpartyName.Length: > 0 } row)
            SearchText = row.CounterpartyName;
    }

    [RelayCommand]
    private void OpenImport() => openImport();

    private List<Transaction> SameCounterparty() =>
        SelectedRow is { CounterpartyName.Length: > 0 } row
            ? transactions.Where(t => string.Equals(t.CounterpartyName, row.CounterpartyName, StringComparison.OrdinalIgnoreCase)).ToList()
            : [];

    private void Refresh()
    {
        if (loading)
            return;

        var filter = new TransactionFilter
        {
            Search = SearchText,
            AccountNumber = SelectedAccount?.Value,
            Year = SelectedYear?.Value,
            Direction = SelectedDirection.Value,
            Status = SelectedStatus.Value,
        };
        var matches = TransactionFiltering.Apply(transactions, filter).ToList();
        var grouping = SelectedGrouping.Value;
        var groups = PeriodGrouping.Group(matches, grouping);

        var rowList = new List<TransactionRow>(matches.Count);
        for (var index = 0; index < groups.Count; index++)
        {
            var group = groups[index];
            var summary = $"{Count(group.Transactions.Count)} · {MoneyText.FormatTotals(group.Totals)}";
            rowList.AddRange(group.Transactions.Select(t => new TransactionRow(t, accounts.Find(t.AccountNumber), group.Key, summary, index)));
        }

        var view = new ListCollectionView(rowList);
        if (grouping != GroupBy.None)
            view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(TransactionRow.Group)));

        var selectedId = SelectedRow?.Transaction.Id;
        Rows = view;
        SelectedRow = rowList.FirstOrDefault(row => row.Transaction.Id == selectedId);

        HasMatches = matches.Count > 0;
        var pending = matches.Count(t => t.IsPending);
        CountText = Count(matches.Count);
        PendingText = pending > 0 ? $"{pending} of them pending" : "all booked";
        MoneyInText = MoneyText.FormatTotals(PeriodGrouping.Totals(matches.Where(t => t.Amount > 0)));
        MoneyOutText = MoneyText.FormatTotals(PeriodGrouping.Totals(matches.Where(t => t.Amount < 0)));
        NetText = MoneyText.FormatTotals(PeriodGrouping.Totals(matches));
    }

    private static string Count(int count) =>
        count == 1 ? "1 transaction" : $"{count.ToString("N0", Hungarian)} transactions";
}
