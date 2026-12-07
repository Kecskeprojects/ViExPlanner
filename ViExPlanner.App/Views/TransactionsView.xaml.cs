using System.ComponentModel;
using System.Windows.Controls;
using ViExPlanner.App.Communication;

namespace ViExPlanner.App.Views;

public partial class TransactionsView : UserControl
{
    public TransactionsView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// When the list is grouped, a column header sorts inside each group: the groups keep their
    /// order (newest period first, or largest counterparty first).
    /// </summary>
    private void OnSorting(object sender, DataGridSortingEventArgs e)
    {
        if (sender is not DataGrid grid || grid.ItemsSource is not ICollectionView view || view.GroupDescriptions.Count == 0)
            return;

        e.Handled = true;
        var direction = e.Column.SortDirection == ListSortDirection.Ascending
            ? ListSortDirection.Descending
            : ListSortDirection.Ascending;
        foreach (var column in grid.Columns)
            column.SortDirection = null;
        e.Column.SortDirection = direction;

        using (view.DeferRefresh())
        {
            view.SortDescriptions.Clear();
            view.SortDescriptions.Add(new SortDescription(nameof(TransactionRow.GroupIndex), ListSortDirection.Ascending));
            view.SortDescriptions.Add(new SortDescription(e.Column.SortMemberPath, direction));
        }
    }
}
