using System;
using Application.Common.Interfaces.Common;
using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Infrastructure.Persistence.Repositories;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Persistence;

public static class ConfigurePersistenceServices
{
    public static IServiceCollection AddPersistenceServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
                               ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention());

        services.AddScoped<ApplicationDbContextInitializer>();
        services.AddRepositories();
        
        return services;
    }
    
    private static void AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<SkillRepository>();
        services.AddScoped<ISkillRepository>(provider => provider.GetRequiredService<SkillRepository>());
        services.AddScoped<ISkillQueries>(provider => provider.GetRequiredService<SkillRepository>());
        
        services.AddScoped<CompanyRepository>();
        services.AddScoped<ICompanyRepository>(provider => provider.GetRequiredService<CompanyRepository>());
        services.AddScoped<ICompanyQueries>(provider => provider.GetRequiredService<CompanyRepository>());
        
        services.AddScoped<JobApplicationRepository>();
        services.AddScoped<IJobApplicationRepository>(provider => provider.GetRequiredService<JobApplicationRepository>());
        services.AddScoped<IJobApplicationQueries>(provider => provider.GetRequiredService<JobApplicationRepository>());
        services.AddScoped<ITransactionProvider, TransactionProvider>();
    }
}