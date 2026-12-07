using Domain.Common;

namespace Domain.Applications;

public static class EmploymentTypeValues
{
    public const string FullTime = "FullTime";
    public const string PartTime = "PartTime";
    public const string Internship = "Internship";
    public const string Freelance = "Freelance";
    public const string Contract = "Contract";
}

public class EmploymentType : ValueObject
{
    private string Value { get; }

    private EmploymentType(string value)
    {
        Value = value;
    }

    public static EmploymentType From(string value)
    {
        var match = AllowedEmploymentTypes.FirstOrDefault(
            x => string.Equals(x.Value, value, StringComparison.OrdinalIgnoreCase));

        if (match is null)
        {
            throw new ArgumentException($"Invalid employment type: '{value}'.", nameof(value));
        }

        return match;
    }

    public static bool IsValid(string? value)
        => !string.IsNullOrWhiteSpace(value)
           && AllowedEmploymentTypes.Any(x => string.Equals(x.Value, value, StringComparison.OrdinalIgnoreCase));

    public override string ToString() => Value;

    public static EmploymentType FullTime => new(EmploymentTypeValues.FullTime);
    public static EmploymentType PartTime => new(EmploymentTypeValues.PartTime);
    public static EmploymentType Internship => new(EmploymentTypeValues.Internship);
    public static EmploymentType Freelance => new(EmploymentTypeValues.Freelance);
    public static EmploymentType Contract => new(EmploymentTypeValues.Contract);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    private static IEnumerable<EmploymentType> AllowedEmploymentTypes
    {
        get
        {
            yield return FullTime;
            yield return PartTime;
            yield return Internship;
            yield return Freelance;
            yield return Contract;
        }
    }
}