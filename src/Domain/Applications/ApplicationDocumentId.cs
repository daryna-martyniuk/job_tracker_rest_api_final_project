namespace Domain.Applications;

public record ApplicationDocumentId(Guid Value)
{
    public static ApplicationDocumentId New() => new(Guid.NewGuid());
    public static ApplicationDocumentId Empty() => new(Guid.Empty);
    public override string ToString() => Value.ToString();
}