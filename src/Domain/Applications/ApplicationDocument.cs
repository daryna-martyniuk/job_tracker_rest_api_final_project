namespace Domain.Applications;

public class ApplicationDocument
{
    public ApplicationDocumentId Id { get; }
    public JobApplicationId JobApplicationId { get; }
    public string OriginalName { get; }
    public string ContentType { get; }
    public long SizeBytes { get; }
    public DateTime UploadedAt { get; }
    public string FilePath => $"{{JobApplicationId}}/{Id}{Path.GetExtension(OriginalName)}";

    private ApplicationDocument(
        ApplicationDocumentId id,
        JobApplicationId jobApplicationId,
        string originalName,
        string contentType,
        long sizeBytes,
        DateTime uploadedAt
    )
    {
        Id = id;
        JobApplicationId = jobApplicationId;
        OriginalName = originalName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        UploadedAt = uploadedAt;
    }

    public static ApplicationDocument New(
        ApplicationDocumentId id,
        JobApplicationId jobApplicationId,
        string originalName,
        string contentType,
        long sizeBytes,
        DateTime uploadedAt
    )
    {
        return new ApplicationDocument(id, jobApplicationId, originalName, contentType, sizeBytes, uploadedAt);
    }
}