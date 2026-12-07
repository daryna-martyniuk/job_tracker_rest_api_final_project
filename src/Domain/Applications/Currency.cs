using Domain.Common;

namespace Domain.Applications;

public static class CurrencyValues
{
    public const string USD = "USD";
    public const string EUR = "EUR";
    public const string UAH = "UAH";
}

public class Currency : ValueObject
{
    private string Value { get; }

    private Currency(string value)
    {
        Value = value;
    }

    public static Currency From(string value)
    {
        var match = AllowedCurrencies.FirstOrDefault(
            x => string.Equals(x.Value, value, StringComparison.OrdinalIgnoreCase));

        if (match is null)
        {
            throw new ArgumentException($"Invalid currency: '{value}'.", nameof(value));
        }

        return match;
    }

    public static bool IsValid(string? value)
        => !string.IsNullOrWhiteSpace(value)
           && AllowedCurrencies.Any(x => string.Equals(x.Value, value, StringComparison.OrdinalIgnoreCase));

    public override string ToString() => Value;

    public static Currency USD => new(CurrencyValues.USD);
    public static Currency EUR => new(CurrencyValues.EUR);
    public static Currency UAH => new(CurrencyValues.UAH);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    private static IEnumerable<Currency> AllowedCurrencies
    {
        get
        {
            yield return USD;
            yield return EUR;
            yield return UAH;
        }
    }
}