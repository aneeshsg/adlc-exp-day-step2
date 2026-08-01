using System;

namespace OuterloopLabApi.Features.CurrencyConversion;

public sealed record ConversionRequestDto(decimal Amount, string FromCurrency, string ToCurrency);

public sealed record ConversionResponseDto(
    string AuditId,
    decimal OriginalAmount,
    string FromCurrency,
    string ToCurrency,
    decimal ConvertedAmount,
    decimal AppliedRate,
    string? ProviderDate,
    DateTimeOffset ExecutionTimestampUtc);
