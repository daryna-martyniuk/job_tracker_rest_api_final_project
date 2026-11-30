using Application.Common.Interfaces.Common;
using Domain.Applications;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

public class LoggingEmailSendingService(ILogger<LoggingEmailSendingService> logger) : IEmailSendingService
{
    public Task SendApplicationCreated(JobApplication jobApplication, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Notification: job application {ApplicationId} ({Title}) was created.",
            jobApplication.Id,
            jobApplication.Title);
        return Task.CompletedTask;
    }
}