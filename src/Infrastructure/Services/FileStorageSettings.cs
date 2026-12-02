namespace Infrastructure.Services;

public class FileStorageSettings
{
    public const string SectionName = "FileStorage";

    public string RootPath { get; set; } = "uploads";
}