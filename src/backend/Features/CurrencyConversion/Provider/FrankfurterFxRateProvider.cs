using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace OuterloopLabApi.Features.CurrencyConversion.Provider;

public sealed class FrankfurterFxRateProvider : IFxRateProvider
{
    private readonly HttpClient _httpClient;

    public FrankfurterFxRateProvider(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ProviderRateResult> GetRateAsync(string fromCurrency, string toCurrency, CancellationToken cancellationToken)
    {
        var requestUri = $"/v2/rate/{Uri.EscapeDataString(fromCurrency)}/{Uri.EscapeDataString(toCurrency)}";

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.GetAsync(requestUri, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new CurrencyProviderException("Failed to reach external currency provider.", ex);
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new CurrencyProviderException($"External currency provider returned HTTP {(int)response.StatusCode}.");
        }

        JsonDocument doc;
        try
        {
            doc = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            throw new CurrencyProviderException("External currency provider returned an unexpected payload.", ex);
        }

        using (doc)
        {
            var root = doc.RootElement;

            if (!FxRateExtraction.TryExtractRate(root, out var rate))
            {
                throw new CurrencyProviderException("External currency provider response did not contain a usable rate.");
            }

            FxRateExtraction.TryExtractProviderDate(root, out var providerDate);

            return new ProviderRateResult(rate, providerDate);
        }
    }
}
