namespace Infrastructure.Persistence;

internal static class LikePattern
{
    public static string Contains(string value)
        => "%" + value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
}