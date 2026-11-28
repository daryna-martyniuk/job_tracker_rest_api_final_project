namespace Domain.Applications;

public record ApplicationStatusHistoryId(Guid Value)
{
    public static ApplicationDocumentId New() => new ApplicationDocumentId(Guid.NewGuid());
    public static ApplicationDocumentId Empty => new ApplicationDocumentId(Guid.Empty);
    public override string ToString() => Value.ToString();
}