namespace Domain.Applications;

public class ApplicationStatusHistory
{
    public ApplicationStatusHistoryId Id { get; }
    public JobApplicationId JobApplicationId { get; }
    public ApplicationStatus Status { get; }
    public DateTime ChangedAt { get; }
    public string? Comment { get; }
    
    private ApplicationStatusHistory(
        ApplicationStatusHistoryId id,
        JobApplicationId jobApplicationId,
        ApplicationStatus status,
        DateTime changedAt,
        string? comment)
    {
    Id = id;
    JobApplicationId = jobApplicationId;
    Status = status;
    ChangedAt = changedAt;
    Comment = comment;
    }

    public static ApplicationStatusHistory New(
        ApplicationStatusHistoryId id,
        JobApplicationId jobApplicationId,
        ApplicationStatus status,
        string? comment)
    {
        return new ApplicationStatusHistory(id,jobApplicationId, status, DateTime.UtcNow, comment);
    }
}