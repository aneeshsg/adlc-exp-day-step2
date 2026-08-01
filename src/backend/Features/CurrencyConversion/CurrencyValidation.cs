using System.Text.RegularExpressions;

namespace OuterloopLabApi.Features.CurrencyConversion;

public static class CurrencyValidation
{
    private static readonly Regex IsoThreeLetterUpper = new("^[A-Z]{3}$", RegexOptions.Compiled);

    public static bool IsValidIsoThreeLetterUpper(string? currency)
    {
        if (string.IsNullOrWhiteSpace(currency)) return false;
        return IsoThreeLetterUpper.IsMatch(currency);
    }
}
