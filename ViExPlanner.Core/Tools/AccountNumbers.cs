using System.Text;

namespace ViExPlanner.Core.Tools;

/// <summary>Account numbers come in several lengths (16 or 24 digit giro numbers, IBANs), so they are kept as text.</summary>
public static class AccountNumbers
{
    /// <summary>Removes spaces and dashes, upper-cases letters (IBAN country codes).</summary>
    public static string Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return "";

        var builder = new StringBuilder(raw.Length);
        foreach (var c in raw)
        {
            if (!char.IsWhiteSpace(c) && c != '-')
                builder.Append(char.ToUpperInvariant(c));
        }
        return builder.ToString();
    }

    /// <summary>Groups 16 and 24 digit Hungarian giro numbers by 8 (11773016-01234567); leaves anything else as it is.</summary>
    public static string Format(string? accountNumber)
    {
        var digits = Normalize(accountNumber);
        if (!digits.All(char.IsAsciiDigit))
            return digits;

        return digits.Length switch
        {
            16 => $"{digits[..8]}-{digits[8..]}",
            24 => $"{digits[..8]}-{digits[8..16]}-{digits[16..]}",
            _ => digits,
        };
    }

    /// <summary>Splits a list of accounts in one cell ("1177…, 1177…, 1177…").</summary>
    public static IReadOnlyList<string> SplitList(string? raw) =>
        (raw ?? "")
            .Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Normalize)
            .Where(account => account.Length > 0)
            .Distinct()
            .ToList();
}
