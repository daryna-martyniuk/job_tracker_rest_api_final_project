using Infrastructure;
using Infrastructure.Persistence;
using Application;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructureServices(builder.Configuration);

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider
        .GetRequiredService<ApplicationDbContextInitializer>()
        .InitialiseAsync();
}

app.Run();

public partial class Program;