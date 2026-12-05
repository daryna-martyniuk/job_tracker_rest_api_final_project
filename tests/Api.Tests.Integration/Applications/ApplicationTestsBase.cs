using Domain.Applications;
using Domain.Companies;
using Domain.Skills;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Applications;
using Tests.Data.Companies;
using Tests.Data.Files;
using Tests.Data.Skills;
using Xunit;

namespace Api.Tests.Integration.Applications;

public abstract class ApplicationTestsBase : BaseIntegrationTest, IAsyncLifetime
{
    protected readonly Company Company;
    protected readonly Skill FirstSkill;
    protected readonly Skill SecondSkill;
    protected readonly Skill ThirdSkill;
    
    protected readonly JobApplication ExistingApplication;
    protected readonly JobApplication OtherApplication;
    protected readonly JobApplication NewApplication; // нема в бд

    protected ApplicationTestsBase(IntegrationTestWebFactory factory)
        : base(factory)
    {
        Company = CompaniesTestData.FirstTestCompany();
        
        FirstSkill = SkillsTestData.FirstTestSkill();
        SecondSkill = SkillsTestData.SecondTestSkill();
        ThirdSkill = SkillsTestData.ThirdTestSkill();
        
        ExistingApplication = JobApplicationsTestData.FirstTestApplication(Company.Id);
        OtherApplication = JobApplicationsTestData.SecondTestApplication(Company.Id);
        NewApplication = JobApplicationsTestData.ThirdTestApplication(Company.Id);
    }

    public async Task InitializeAsync()
    {
        await Context.Companies.AddAsync(Company);
        await Context.Skills.AddRangeAsync(FirstSkill, SecondSkill, ThirdSkill);
        await Context.JobApplications.AddRangeAsync(ExistingApplication,  OtherApplication);
        
        await Context.ApplicationSkills.AddRangeAsync(
            ApplicationSkill.New(ExistingApplication.Id, FirstSkill.Id),
            ApplicationSkill.New(ExistingApplication.Id, SecondSkill.Id),
            ApplicationSkill.New(OtherApplication.Id, ThirdSkill.Id));

        await Context.ApplicationStatusHistories.AddRangeAsync(
            ApplicationStatusHistory.New(
                ApplicationStatusHistoryId.New(), ExistingApplication.Id, ApplicationStatus.Applied, null),
            ApplicationStatusHistory.New(
                ApplicationStatusHistoryId.New(), OtherApplication.Id, ApplicationStatus.Applied, null));

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }
    
    public async Task DisposeAsync()
    {
        await Context.JobApplications.ExecuteDeleteAsync();
        await Context.Skills.ExecuteDeleteAsync();
        await Context.Companies.ExecuteDeleteAsync();

        Context.ChangeTracker.Clear();
        EmailService.Clear();
        FileStorage.Clear();
    }

    protected async Task<ApplicationDocument> AddDocumentAsync(
        JobApplicationId applicationId,
        string fileName,
        string seed)
    {
        var bytes = TestFiles.Pdf(seed);

        var document = ApplicationDocument.New(
            ApplicationDocumentId.New(),
            applicationId,
            fileName,
            "application/pdf",
            bytes.Length,
            TestFiles.Hash(bytes));

        await Context.ApplicationDocuments.AddAsync(document);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        await FileStorage.Save(document.FilePath, new MemoryStream(bytes), CancellationToken.None);

        return document;
    }
}