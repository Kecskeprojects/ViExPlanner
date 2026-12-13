using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using ViExPlanner.Core.Communication;
using ViExPlanner.Core.Tools;

namespace ViExPlanner.App.ViewModels;

/// <summary>One account in money.db on the Import page, with its name as an editable field.</summary>
public sealed partial class AccountRowViewModel : ObservableObject
{
    private readonly Func<AccountRowViewModel, string, Task<bool>> saveName;
    private string savedName;

    [ObservableProperty]
    private string name;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string error = "";

    /// <param name="saveName">Stores the new name; returns false (after setting <see cref="Error"/>) when it could not.</param>
    public AccountRowViewModel(AccountSummary summary, Func<AccountRowViewModel, string, Task<bool>> saveName)
    {
        this.saveName = saveName;
        AccountNumber = summary.AccountNumber;
        NumberText = AccountNumbers.Format(summary.AccountNumber);
        savedName = name = summary.Account.Name;

        var count = summary.Count == 1 ? "1 transaction" : $"{summary.Count} transactions";
        var pending = summary.PendingCount > 0 ? $" ({summary.PendingCount} pending)" : "";
        Details = summary.Count == 0
            ? "No transactions yet: listed in an export's header only"
            : $"{string.Join(", ", summary.Currencies)} · {count}{pending} · {Date(summary.First)} – {Date(summary.Last)}";
    }

    public string AccountNumber { get; }

    public string NumberText { get; }

    public string Details { get; }

    public bool HasError => Error.Length > 0;

    partial void OnNameChanged(string value)
    {
        var trimmed = value.Trim();
        if (trimmed != value)
        {
            Name = trimmed; // comes back here once more
            return;
        }
        if (trimmed == savedName)
            return;

        // The save catches its own errors (shown in Error), so nothing is lost by not awaiting it here
        _ = SaveAsync(trimmed);
    }

    private async Task SaveAsync(string newName)
    {
        if (await saveName(this, newName))
        {
            savedName = newName;
            Error = "";
        }
    }

    private static string Date(DateTime? value) => value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "?";
}
