using Domain.Common;

namespace Domain.Applications;

public static class WorkFormatValues
{
    public const string Remote = "Remote";
    public const string Hybrid = "Hybrid";
    public const string Office = "Office";
}

public class WorkFormat : ValueObject
{
    private string Value { get; }

    private WorkFormat(string value)
    {
        Value = value;
    }

    public static WorkFormat From(string value)
    {
        var match = AllowedWorkFormats.FirstOrDefault(
            x => string.Equals(x.Value, value, StringComparison.OrdinalIgnoreCase));

        if (match is null)
        {
            throw new ArgumentException($"Invalid work format: '{value}'.", nameof(value));
        }

        return match;
    }

    public static bool IsValid(string? value)
        => !string.IsNullOrWhiteSpace(value)
           && AllowedWorkFormats.Any(x => string.Equals(x.Value, value, StringComparison.OrdinalIgnoreCase));

    public override string ToString() => Value;

    public static WorkFormat Remote => new(WorkFormatValues.Remote);
    public static WorkFormat Hybrid => new(WorkFormatValues.Hybrid);
    public static WorkFormat Office => new(WorkFormatValues.Office);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    private static IEnumerable<WorkFormat> AllowedWorkFormats
    {
        get
        {
            yield return Remote;
            yield return Hybrid;
            yield return Office;
        }
    }
}