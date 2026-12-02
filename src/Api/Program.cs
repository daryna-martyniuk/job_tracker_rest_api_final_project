using Api.Modules;
using Infrastructure;
using Infrastructure.Persistence;
using Application;
using Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.SetupServices();

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<FileStorageSettings>(
    builder.Configuration.GetSection(FileStorageSettings.SectionName));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

await app.InitializeDatabaseAsync();

app.UseCors();
app.MapControllers();

app.Run();

public partial class Program;