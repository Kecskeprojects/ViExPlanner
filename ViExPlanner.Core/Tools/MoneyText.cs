using System.Globalization;

namespace ViExPlanner.Core.Tools;

/// <summary>Formats amounts the Hungarian way: 1 246 380 Ft, 12,50 EUR.</summary>
public static class MoneyText
{
    private static readonly CultureInfo Hungarian = CultureInfo.GetCultureInfo("hu-HU");

    public static string Format(decimal amount, string currency, bool showPlus = false)
    {
        var isForint = IsForint(currency);
        var digits = Math.Abs(amount).ToString(isForint ? "N0" : "N2", Hungarian);
        var sign = amount < 0 ? "−" : showPlus && amount > 0 ? "+" : "";
        return $"{sign}{digits} {(isForint ? "Ft" : currency.ToUpperInvariant())}";
    }

    /// <summary>One amount per currency, forint first: "−48 885 Ft · +120,00 EUR".</summary>
    public static string FormatTotals(IReadOnlyDictionary<string, decimal> totals, bool showPlus = true) =>
        totals.Count == 0
            ? Format(0, "HUF")
            : string.Join(" · ", totals
                .OrderBy(total => IsForint(total.Key) ? 0 : 1)
                .ThenBy(total => total.Key, StringComparer.Ordinal)
                .Select(total => Format(total.Value, total.Key, showPlus)));

    private static bool IsForint(string currency) => currency.Equals("HUF", StringComparison.OrdinalIgnoreCase);
}
