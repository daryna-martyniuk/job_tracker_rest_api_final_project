using Application.Common.Interfaces.Common;
using Application.Common.Interfaces.Repositories;
using Infrastructure.Persistence;
using Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

public static class ConfigureInfrastructureServices
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddPersistenceServices(configuration);
        services.AddScoped<IEmailSendingService, LoggingEmailSendingService>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        
        return services;
    }
}