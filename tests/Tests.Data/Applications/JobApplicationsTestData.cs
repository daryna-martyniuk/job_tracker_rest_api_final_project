using Domain.Applications;
using Domain.Companies;

namespace Tests.Data.Applications;

public static class JobApplicationsTestData
{
    private static DateOnly DaysAgo(int days) => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-days);

    public static JobApplication FirstTestApplication(CompanyId companyId) => Create(
        companyId,
        "Junior Python Developer, Acme",
        "First test application",
        DaysAgo(10),
        WorkFormat.Remote,
        EmploymentType.FullTime,
        ApplicationAttributes.New(800, 1200, Currency.USD, "Remote", "DOU", "https://jobs.dou.ua/first", 3, DaysAgo(-10)));

    public static JobApplication SecondTestApplication(CompanyId companyId) => Create(
        companyId,
        "Trainee React Developer, Acme",
        "Second test application",
        DaysAgo(5),
        WorkFormat.Hybrid,
        EmploymentType.Internship,
        ApplicationAttributes.Empty());

    public static JobApplication ThirdTestApplication(CompanyId companyId) => Create(
        companyId,
        "Middle .NET Developer, Acme",
        "Third test application",
        DaysAgo(1),
        WorkFormat.Office,
        EmploymentType.FullTime,
        ApplicationAttributes.New(2000, 3000, Currency.EUR, "Lviv", "LinkedIn", null, 5, null));

    public static JobApplication Create(
        CompanyId companyId,
        string title,
        string description,
        DateOnly appliedAt,
        WorkFormat? workFormat,
        EmploymentType? employmentType,
        ApplicationAttributes attributes,
        ApplicationStatus? status = null,
        DateTime? createdAt = null)
        => JobApplication.New(
            id: JobApplicationId.New(),
            companyId: companyId,
            title: title,
            description: description,
            status: status ?? ApplicationStatus.Applied,
            workFormat: workFormat,
            employmentType: employmentType,
            appliedAt: appliedAt,
            createdAt: createdAt ?? DateTime.UtcNow,
            attributes: attributes);
}