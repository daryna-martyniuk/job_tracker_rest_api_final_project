namespace Domain.Applications;

public record ApplicationStatusHistoryId(Guid Value)
{
    public static ApplicationStatusHistoryId New() => new(Guid.NewGuid());
    public static ApplicationStatusHistoryId Empty() => new(Guid.Empty);
    public override string ToString() => Value.ToString();
}