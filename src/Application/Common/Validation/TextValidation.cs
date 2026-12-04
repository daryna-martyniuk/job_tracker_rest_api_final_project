namespace Application.Common.Validation;

public static class TextValidation
{
    public static bool HasNoOuterWhitespaces(string? value)
        => value is null || value == value.Trim();
}