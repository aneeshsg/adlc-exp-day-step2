using Microsoft.AspNetCore.Http;
using OuterloopLabApi.Features.CurrencyConversion.Persistence;
using OuterloopLabApi.Features.CurrencyConversion.Provider;

namespace OuterloopLabApi.Features.CurrencyConversion;

public sealed class ConversionService
{
    private readonly IFxRateProvider _provider;
    private readonly IConversionAuditRepository _auditRepository;

    public ConversionService(IFxRateProvider provider, IConversionAuditRepository auditRepository)
    {
        _provider = provider;
        _auditRepository = auditRepository;
    }

    public async Task<ConversionResponseDto> ConvertAndStoreAsync(
        ConversionRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request.Amount <= 0)
        {
            throw new BadHttpRequestException("Amount must be a positive decimal.");
        }

        if (!CurrencyValidation.IsValidIsoThreeLetterUpper(request.FromCurrency) || !CurrencyValidation.IsValidIsoThreeLetterUpper(request.ToCurrency))
        {
            throw new BadHttpRequestException("Currency codes must be ISO-3 uppercase values.");
        }

        if (string.Equals(request.FromCurrency, request.ToCurrency, StringComparison.OrdinalIgnoreCase))
        {
            throw new BadHttpRequestException("Source and target currencies must be different.");
        }

        var rateResult = await _provider.GetRateAsync(request.FromCurrency, request.ToCurrency, cancellationToken);
        var executionTimestampUtc = DateTimeOffset.UtcNow;
        var convertedAmount = Math.Round(request.Amount * rateResult.Rate, 2, MidpointRounding.AwayFromZero);

        var auditId = Guid.NewGuid().ToString("N");

        var entity = new ConversionAuditEntity
        {
            Id = auditId,
            Amount = request.Amount,
            FromCurrency = request.FromCurrency,
            ToCurrency = request.ToCurrency,
            AppliedRate = rateResult.Rate,
            ConvertedAmount = convertedAmount,
            ProviderDate = rateResult.ProviderDate,
            ExecutionTimestampUtc = executionTimestampUtc
        };

        await _auditRepository.AddAsync(entity, cancellationToken);

        return new ConversionResponseDto(
            auditId,
            request.Amount,
            request.FromCurrency,
            request.ToCurrency,
            convertedAmount,
            rateResult.Rate,
            rateResult.ProviderDate,
            executionTimestampUtc);
    }

    public async Task<ConversionResponseDto?> GetStoredAsync(string auditId, CancellationToken cancellationToken)
    {
        var entity = await _auditRepository.GetByIdAsync(auditId, cancellationToken);
        if (entity is null) return null;

        return new ConversionResponseDto(
            entity.Id,
            entity.Amount,
            entity.FromCurrency,
            entity.ToCurrency,
            entity.ConvertedAmount,
            entity.AppliedRate,
            entity.ProviderDate,
            entity.ExecutionTimestampUtc);
    }
}
