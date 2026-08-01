using System;
using System.Text.Json.Serialization;

namespace OuterloopLabApi.Features.CurrencyConversion.Persistence;

public sealed class ConversionAuditEntity
{
    [JsonPropertyName("id")]
    public required string Id { get; set; }

    public required decimal Amount { get; set; }
    public required string FromCurrency { get; set; }
    public required string ToCurrency { get; set; }

    public required decimal AppliedRate { get; set; }
    public required decimal ConvertedAmount { get; set; }

    public string? ProviderDate { get; set; }
    public DateTimeOffset ExecutionTimestampUtc { get; set; }

    public string PartitionKey => Id;
}
