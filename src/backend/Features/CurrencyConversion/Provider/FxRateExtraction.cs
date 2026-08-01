using System.Text.Json;

namespace OuterloopLabApi.Features.CurrencyConversion.Provider;

public static class FxRateExtraction
{
    public static bool TryExtractRate(JsonElement root, out decimal rate)
    {
        // Be resilient to external schema changes by accepting multiple property names
        // and searching nested objects for numeric candidates.
        var candidates = FindPropertiesByName(root, new[] { "rate", "conversion_rate", "conversionRate" });
        foreach (var element in candidates)
        {
            if (TryGetDecimal(element, out rate)) return true;
        }

        rate = default;
        return false;
    }

    public static bool TryExtractProviderDate(JsonElement root, out string? date)
    {
        var candidates = FindPropertiesByName(root, new[] { "date", "provider_date", "providerDate" });
        foreach (var element in candidates)
        {
            if (element.ValueKind == JsonValueKind.String)
            {
                date = element.GetString();
                return true;
            }
        }

        date = null;
        return false;
    }

    private static IEnumerable<JsonElement> FindPropertiesByName(JsonElement root, IReadOnlyCollection<string> names)
    {
        var nameSet = new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
        var stack = new Stack<JsonElement>();
        stack.Push(root);

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (current.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in current.EnumerateObject())
                {
                    if (nameSet.Contains(prop.Name))
                    {
                        yield return prop.Value;
                    }
                    if (prop.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                    {
                        stack.Push(prop.Value);
                    }
                }
            }
            else if (current.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in current.EnumerateArray())
                {
                    if (item.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                    {
                        stack.Push(item);
                    }
                }
            }
        }
    }

    private static bool TryGetDecimal(JsonElement element, out decimal value)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Number:
                value = element.GetDecimal();
                return true;
            case JsonValueKind.String:
                return decimal.TryParse(element.GetString(), out value);
            default:
                value = default;
                return false;
        }
    }
}
