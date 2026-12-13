using System.IO;

namespace ViExPlanner.App.Constants;

/// <summary>
/// The app keeps its data next to itself, in a Data folder: money.db now, and later the spending
/// plan workbook. Keep the app in a folder you can write to (not Program Files).
/// </summary>
public static class AppConstants
{
    public static string DataFolder { get; } = Path.Combine(AppContext.BaseDirectory, "Data");

    public static string DatabasePath { get; } = Path.Combine(DataFolder, "money.db");
}
