using System.Text.Json;
using OuterloopLabApi.Features.CurrencyConversion;
using OuterloopLabApi.Features.CurrencyConversion.Provider;

namespace Tests;

public class UnitTest1
{
    [Fact]
    public void CurrencyValidation_AcceptsIso3Upper()
    {
        Assert.True(CurrencyValidation.IsValidIsoThreeLetterUpper("USD"));
        Assert.True(CurrencyValidation.IsValidIsoThreeLetterUpper("EUR"));
        Assert.False(CurrencyValidation.IsValidIsoThreeLetterUpper("usd"));
        Assert.False(CurrencyValidation.IsValidIsoThreeLetterUpper("US"));
        Assert.False(CurrencyValidation.IsValidIsoThreeLetterUpper("ABCD"));
    }

    [Fact]
    public void FxRateExtraction_FindsRateAndDate()
    {
        var payload = JsonDocument.Parse("{\"date\":\"2026-08-01\",\"base\":\"EUR\",\"quote\":\"USD\",\"rate\":1.1498}");

        var root = payload.RootElement;
        Assert.True(FxRateExtraction.TryExtractRate(root, out var rate));
        Assert.Equal(1.1498m, rate);

        Assert.True(FxRateExtraction.TryExtractProviderDate(root, out var date));
        Assert.Equal("2026-08-01", date);
    }

    [Fact]
    public void FxRateExtraction_FindsConversionRateVariant()
    {
        var payload = JsonDocument.Parse("{\"conversion_rate\":\"2.5\"}");

        var root = payload.RootElement;
        Assert.True(FxRateExtraction.TryExtractRate(root, out var rate));
        Assert.Equal(2.5m, rate);
    }
}
