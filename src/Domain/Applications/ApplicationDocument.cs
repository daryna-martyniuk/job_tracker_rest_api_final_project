namespace Domain.Applications;

public class ApplicationDocument
{
    public ApplicationDocumentId Id { get; }
    public JobApplicationId JobApplicationId { get; }
    public string OriginalName { get; }
    public string ContentType { get; }
    public long SizeBytes { get; }
    public string Hash { get; }
    public DateTime UploadedAt { get; }
    public string FilePath => $"{JobApplicationId}/{Id}{Path.GetExtension(OriginalName)}";

    private ApplicationDocument(
        ApplicationDocumentId id,
        JobApplicationId jobApplicationId,
        string originalName,
        string contentType,
        long sizeBytes,
        string hash,
        DateTime uploadedAt
    )
    {
        Id = id;
        JobApplicationId = jobApplicationId;
        OriginalName = originalName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        Hash = hash;
        UploadedAt = uploadedAt;
    }

    public static ApplicationDocument New(
        ApplicationDocumentId id,
        JobApplicationId jobApplicationId,
        string originalName,
        string contentType,
        long sizeBytes,
        string hash
    )
    {
        return new ApplicationDocument(id, jobApplicationId, originalName, contentType, sizeBytes, hash, DateTime.UtcNow);
    }
}