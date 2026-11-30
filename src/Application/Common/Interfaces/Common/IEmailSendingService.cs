using Domain.Applications;

namespace Application.Common.Interfaces.Common;

public interface IEmailSendingService
{
    Task SendApplicationCreated(JobApplication jobApplication, CancellationToken cancellationToken);
}