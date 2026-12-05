using System.Collections.Concurrent;
using Application.Common.Interfaces.Common;
using Domain.Applications;

namespace Tests.Common;

public class TestEmailSendingService : IEmailSendingService
{
    private readonly ConcurrentQueue<JobApplicationId> _createdApplicationIds = new();

    public IReadOnlyCollection<JobApplicationId> CreatedApplicationIds => _createdApplicationIds.ToArray();

    public Task SendApplicationCreated(JobApplication application, CancellationToken cancellationToken)
    {
        _createdApplicationIds.Enqueue(application.Id);

        return Task.CompletedTask;
    }

    public void Clear() => _createdApplicationIds.Clear();
}