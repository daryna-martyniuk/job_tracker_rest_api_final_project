using Domain.Common;

namespace Domain.Applications;

public static class ApplicationStatusValues
{
    public const string Applied = "Applied";
    public const string TestTask = "TestTask";
    public const string Interview = "Interview";
    public const string Offer = "Offer";
    public const string Rejected = "Rejected";
    public const string Withdrawn = "Withdrawn";
}

public class ApplicationStatus : ValueObject
{
    private string Value { get; }

    private ApplicationStatus(string value)
    {
        Value = value;
    }

    public static ApplicationStatus From(string value)
    {
        var match = AllowedStatuses.FirstOrDefault(
            x => string.Equals(x.Value, value, StringComparison.OrdinalIgnoreCase));

        if (match is null)
        {
            throw new ArgumentException($"Invalid application status: '{value}'.", nameof(value));
        }

        return match;
    }

    public static bool IsValid(string? value)
        => !string.IsNullOrWhiteSpace(value)
           && AllowedStatuses.Any(x => string.Equals(x.Value, value, StringComparison.OrdinalIgnoreCase));

    public override string ToString() => Value;

    public static ApplicationStatus Applied => new(ApplicationStatusValues.Applied);
    public static ApplicationStatus TestTask => new(ApplicationStatusValues.TestTask);
    public static ApplicationStatus Interview => new(ApplicationStatusValues.Interview);
    public static ApplicationStatus Offer => new(ApplicationStatusValues.Offer);
    public static ApplicationStatus Rejected => new(ApplicationStatusValues.Rejected);
    public static ApplicationStatus Withdrawn => new(ApplicationStatusValues.Withdrawn);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    private static IEnumerable<ApplicationStatus> AllowedStatuses
    {
        get
        {
            yield return Applied;
            yield return TestTask;
            yield return Interview;
            yield return Offer;
            yield return Rejected;
            yield return Withdrawn;
        }
    }
}