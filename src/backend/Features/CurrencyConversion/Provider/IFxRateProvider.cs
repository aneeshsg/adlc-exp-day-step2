using System.Threading;
using System.Threading.Tasks;

namespace OuterloopLabApi.Features.CurrencyConversion.Provider;

public interface IFxRateProvider
{
    Task<ProviderRateResult> GetRateAsync(string fromCurrency, string toCurrency, CancellationToken cancellationToken);
}

public sealed record ProviderRateResult(decimal Rate, string? ProviderDate);
