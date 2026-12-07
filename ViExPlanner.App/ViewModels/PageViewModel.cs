using CommunityToolkit.Mvvm.ComponentModel;

namespace ViExPlanner.App.ViewModels;

/// <summary>A page of the main window, listed in the sidebar.</summary>
public abstract class PageViewModel : ObservableObject
{
    public abstract string Title { get; }

    /// <summary>A Segoe Fluent Icons / Segoe MDL2 Assets glyph.</summary>
    public abstract string Glyph { get; }
}
