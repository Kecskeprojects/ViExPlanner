using System.IO;
using System.Windows;
using ViExPlanner.App.ViewModels;

namespace ViExPlanner.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    // Preview (tunnelling) events, so text boxes and the grid do not swallow a file drop.
    private void OnPreviewDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnPreviewDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths || DataContext is not MainViewModel viewModel)
            return;
        e.Handled = true;
        await viewModel.ImportDroppedAsync(paths.Where(File.Exists).ToList());
    }
}
