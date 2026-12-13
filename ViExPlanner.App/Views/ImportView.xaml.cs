using System.Windows.Controls;
using System.Windows.Input;

namespace ViExPlanner.App.Views;

/// <summary>Files dropped here are handled by the main window, like a drop anywhere else.</summary>
public partial class ImportView : UserControl
{
    public ImportView()
    {
        InitializeComponent();
    }

    /// <summary>An account name is saved when its box loses focus, or at once with Enter; Esc puts the saved name back.</summary>
    private void OnNameKeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not TextBox box)
            return;

        var binding = box.GetBindingExpression(TextBox.TextProperty);
        switch (e.Key)
        {
            case Key.Enter:
                binding?.UpdateSource();
                box.SelectAll();
                e.Handled = true;
                break;
            case Key.Escape:
                binding?.UpdateTarget();
                box.SelectAll();
                e.Handled = true;
                break;
        }
    }
}
