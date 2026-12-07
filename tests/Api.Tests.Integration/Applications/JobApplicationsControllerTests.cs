using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.Applications;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Xunit;

namespace Api.Tests.Integration.Applications;

public class JobApplicationsControllerTests(IntegrationTestWebFactory factory) : ApplicationTestsBase(factory)
{
    private const string ApplicationsRoute = "applications";

    private CreateJobApplicationDto CreateRequest(
        string title,
        List<Guid> skillIds,
        Guid? companyId = null)
        => new(
            CompanyId: companyId ?? Company.Id.Value,
            Title: title,
            Description: NewApplication.Description,
            AppliedAt: NewApplication.AppliedAt,
            WorkFormat: NewApplication.WorkFormat?.ToString(),
            EmploymentType: NewApplication.EmploymentType?.ToString(),
            Attributes: ApplicationAttributesDto.FromDomainModel(NewApplication.Attributes),
            SkillIds: skillIds);

    [Fact]
    public async Task ShouldCreateApplication()
    {
        // Arrange
        var request = CreateRequest(NewApplication.Title, [FirstSkill.Id.Value, ThirdSkill.Id.Value]);

        // Act
        var response = await Client.PostAsJsonAsync(ApplicationsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var dto = await response.Content.ReadFromJsonAsync<JobApplicationDto>();
        dto.Should().NotBeNull();
        dto!.Status.Should().Be(ApplicationStatus.Applied.ToString());
        dto.CompanyName.Should().Be(Company.Name);
        dto.Skills.Select(x => x.Id).Should().BeEquivalentTo(new[] { FirstSkill.Id.Value, ThirdSkill.Id.Value });

        var dbApplication = await Context.JobApplications
            .Include(x => x.ApplicationSkills)
            .Include(x => x.StatusHistory)
            .SingleAsync(x => x.Id == new JobApplicationId(dto.Id));

        dbApplication.Title.Should().Be(NewApplication.Title);
        dbApplication.Description.Should().Be(NewApplication.Description);
        dbApplication.WorkFormat.Should().Be(NewApplication.WorkFormat);
        dbApplication.EmploymentType.Should().Be(NewApplication.EmploymentType);
        dbApplication.AppliedAt.Should().Be(NewApplication.AppliedAt);

        dbApplication.Attributes.SalaryMin.Should().Be(NewApplication.Attributes.SalaryMin);
        dbApplication.Attributes.SalaryMax.Should().Be(NewApplication.Attributes.SalaryMax);
        dbApplication.Attributes.Currency.Should().Be(NewApplication.Attributes.Currency);
        dbApplication.Attributes.Location.Should().Be(NewApplication.Attributes.Location);
        dbApplication.Attributes.Source.Should().Be(NewApplication.Attributes.Source);
        dbApplication.Attributes.Priority.Should().Be(NewApplication.Attributes.Priority);

        dbApplication.ApplicationSkills!.Select(x => x.SkillId)
            .Should().BeEquivalentTo(new[] { FirstSkill.Id, ThirdSkill.Id });

        dbApplication.StatusHistory!.Should().ContainSingle(x => x.Status == ApplicationStatus.Applied);

        EmailService.CreatedApplicationIds.Should().ContainSingle(x => x == dbApplication.Id);
    }

    [Fact]
    public async Task ShouldNotCreateApplicationBecauseSkillNotFound()
    {
        // Arrange
        var missingSkillId = Guid.NewGuid();
        var request = CreateRequest(NewApplication.Title, [FirstSkill.Id.Value, missingSkillId]);
        // Act
        var response = await Client.PostAsJsonAsync(ApplicationsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync()).Should().Contain(missingSkillId.ToString());

        (await Context.JobApplications.CountAsync()).Should().Be(2);
        EmailService.CreatedApplicationIds.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldNotCreateApplicationBecauseCompanyNotFound()
    {
        // Arrange
        var request = CreateRequest(NewApplication.Title, [FirstSkill.Id.Value], companyId: Guid.NewGuid());

        // Act
        var response = await Client.PostAsJsonAsync(ApplicationsRoute, request);
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Context.JobApplications.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task ShouldNotCreateApplicationBecauseTitleAlreadyTaken()
    {
        // Arrange
        var request = CreateRequest(ExistingApplication.Title, [FirstSkill.Id.Value]);
        // Act
        var response = await Client.PostAsJsonAsync(ApplicationsRoute, request);
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var dbApplication = await Context.JobApplications.SingleAsync(x => x.Title == ExistingApplication.Title);
        dbApplication.Id.Should().Be(ExistingApplication.Id);
        EmailService.CreatedApplicationIds.Should().BeEmpty();
        
    }

    [Fact]
    public async Task ShouldNotCreateApplicationBecauseTitleIsTooShort()
    {
        // Arrange
        var request = CreateRequest("ab", [FirstSkill.Id.Value]);
        // Act
        var response = await Client.PostAsJsonAsync(ApplicationsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Title");
        (await Context.JobApplications.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task ShouldNotCreateApplicationBecauseSkillListIsEmpty()
    {
        // Arrange
        var request = CreateRequest(NewApplication.Title, []);

        // Act
        var response = await Client.PostAsJsonAsync(ApplicationsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Context.JobApplications.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task ShouldNotCreateApplicationBecauseSkillListHasDuplicates()
    {
        // Arrange
        var request = CreateRequest(NewApplication.Title, [FirstSkill.Id.Value, FirstSkill.Id.Value]);

        // Act
        var response = await Client.PostAsJsonAsync(ApplicationsRoute, request);
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldNotCreateApplicationBecauseSalaryRangeIsInvalid()
    {
        // Arrange
        var attributes = new ApplicationAttributesDto(2000, 1000, Currency.USD.ToString(), null, null, null, null, null);
        var request = CreateRequest(NewApplication.Title, [FirstSkill.Id.Value]) with { Attributes = attributes };

        // Act
        var response = await Client.PostAsJsonAsync(ApplicationsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Context.JobApplications.CountAsync()).Should().Be(2);
        
    }

    [Fact]
    public async Task ShouldNotCreateApplicationBecauseWorkFormatIsInvalid()
    {
        var request = CreateRequest(NewApplication.Title, [FirstSkill.Id.Value]) with { WorkFormat = "Onsite" };

        var response = await Client.PostAsJsonAsync(ApplicationsRoute, request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldNotCreateApplicationBecauseEmploymentTypeIsInvalid()
    {
        var request = CreateRequest(NewApplication.Title, [FirstSkill.Id.Value]) with { EmploymentType = "Permanent" };

        var response = await Client.PostAsJsonAsync(ApplicationsRoute, request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldNotCreateApplicationBecauseCurrencyIsInvalid()
    {
        var attributes = new ApplicationAttributesDto(null, null, "GBP", null, null, null, null, null);
        var request = CreateRequest(NewApplication.Title, [FirstSkill.Id.Value]) with { Attributes = attributes };

        var response = await Client.PostAsJsonAsync(ApplicationsRoute, request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldNormalizeWorkFormatAndCurrencyCase()
    {
        var attributes = new ApplicationAttributesDto(800, 1200, "usd", null, null, null, null, null);
        var request = CreateRequest(NewApplication.Title, [FirstSkill.Id.Value]) with
        {
            WorkFormat = "remote",
            Attributes = attributes
        };

        var response = await Client.PostAsJsonAsync(ApplicationsRoute, request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var dto = await response.Content.ReadFromJsonAsync<JobApplicationDto>();
        dto.Should().NotBeNull();
        dto!.WorkFormat.Should().Be("Remote");
        dto.Attributes.Currency.Should().Be("USD");

        var application = await Context.JobApplications.SingleAsync(x => x.Id == new JobApplicationId(dto.Id));
        application.WorkFormat.Should().Be(WorkFormat.Remote);
        application.Attributes.Currency.Should().Be(Currency.USD);
    }
    
        [Fact]
    public async Task ShouldGetApplications()
    {
        // Act
        var response = await Client.GetAsync(ApplicationsRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dtos = await response.Content.ReadFromJsonAsync<List<JobApplicationDto>>();
        dtos.Should().NotBeNull();
        dtos!.Select(x => x.Id).Should()
            .BeEquivalentTo(new[] { ExistingApplication.Id.Value, OtherApplication.Id.Value });

        var existing = dtos.Single(x => x.Id == ExistingApplication.Id.Value);
        existing.Skills.Select(x => x.Id).Should()
            .BeEquivalentTo(new[] { FirstSkill.Id.Value, SecondSkill.Id.Value });
    }

    [Fact]
    public async Task ShouldGetApplicationsWithDocumentsAndStatusHistory()
    {
        // Arrange
        var document = await AddDocumentAsync(ExistingApplication.Id, "cv.pdf", "list");

        // Act
        var response = await Client.GetAsync(ApplicationsRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dtos = await response.Content.ReadFromJsonAsync<List<JobApplicationDto>>();
        var existing = dtos!.Single(x => x.Id == ExistingApplication.Id.Value);

        existing.Documents.Select(x => x.Id).Should().BeEquivalentTo(new[] { document.Id.Value });
        existing.StatusHistory.Should().ContainSingle(x => x.Status == ApplicationStatus.Applied.ToString());
    }

    [Fact]
    public async Task ShouldGetApplication()
    {
        // Act
        var response = await Client.GetAsync($"{ApplicationsRoute}/{ExistingApplication.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dto = await response.Content.ReadFromJsonAsync<JobApplicationDto>();
        dto.Should().NotBeNull();
        dto!.Id.Should().Be(ExistingApplication.Id.Value);
        dto.Title.Should().Be(ExistingApplication.Title);
        dto.CompanyName.Should().Be(Company.Name);
        dto.WorkFormat.Should().Be(ExistingApplication.WorkFormat?.ToString());
        dto.Attributes.SalaryMin.Should().Be(ExistingApplication.Attributes.SalaryMin);
        dto.Skills.Should().HaveCount(2);
    }

    [Fact]
    public async Task ShouldNotGetApplicationBecauseApplicationNotFound()
    {
        // Act
        var response = await Client.GetAsync($"{ApplicationsRoute}/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotGetApplicationBecauseIdIsEmpty()
    {
        // Act
        var response = await Client.GetAsync($"{ApplicationsRoute}/{Guid.Empty}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
    
    
    private UpdateJobApplicationDto UpdateRequest(string title, List<Guid> skillIds)
    => new(
        Title: title,
        Description: "Updated description",
        WorkFormat: WorkFormat.Office.ToString(),
        EmploymentType: EmploymentType.Contract.ToString(),
        Attributes: ApplicationAttributesDto.FromDomainModel(NewApplication.Attributes),
        SkillIds: skillIds);

    [Fact]
    public async Task ShouldUpdateApplication()
    {
        // Arrange
        var request = UpdateRequest(NewApplication.Title, [SecondSkill.Id.Value, ThirdSkill.Id.Value]);

        // Act
        var response = await Client.PutAsJsonAsync($"{ApplicationsRoute}/{ExistingApplication.Id}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dto = await response.Content.ReadFromJsonAsync<JobApplicationDto>();
        dto.Should().NotBeNull();
        dto!.Id.Should().Be(ExistingApplication.Id.Value);

        var dbApplication = await Context.JobApplications
            .Include(x => x.ApplicationSkills)
            .SingleAsync(x => x.Id == ExistingApplication.Id);

        dbApplication.Title.Should().Be(NewApplication.Title);
        dbApplication.Description.Should().Be("Updated description");
        dbApplication.WorkFormat.Should().Be(WorkFormat.Office);
        dbApplication.EmploymentType.Should().Be(EmploymentType.Contract);
        dbApplication.Attributes.SalaryMin.Should().Be(NewApplication.Attributes.SalaryMin);
        dbApplication.UpdatedAt.Should().NotBeNull();

        dbApplication.ApplicationSkills!.Select(x => x.SkillId)
            .Should().BeEquivalentTo(new[] { SecondSkill.Id, ThirdSkill.Id });
    }

    [Fact]
    public async Task ShouldUpdateApplicationWithoutChangingTitle()
    {
        // Arrange
        var request = UpdateRequest(ExistingApplication.Title, [FirstSkill.Id.Value]);

        // Act
        var response = await Client.PutAsJsonAsync($"{ApplicationsRoute}/{ExistingApplication.Id}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
    }

    [Fact]
    public async Task ShouldNotUpdateApplicationBecauseSkillNotFound()
    {
        // Arrange
        var request = UpdateRequest(NewApplication.Title, [FirstSkill.Id.Value, Guid.NewGuid()]);

        // Act
        var response = await Client.PutAsJsonAsync($"{ApplicationsRoute}/{ExistingApplication.Id}", request);
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var dbApplication = await Context.JobApplications
            .Include(x => x.ApplicationSkills)
            .SingleAsync(x => x.Id == ExistingApplication.Id);

        dbApplication.Title.Should().Be(ExistingApplication.Title);
        dbApplication.ApplicationSkills!.Select(x => x.SkillId)
            .Should().BeEquivalentTo(new[] { FirstSkill.Id, SecondSkill.Id });
    }

    [Fact]
    public async Task ShouldNotUpdateApplicationBecauseApplicationNotFound()
    {
        // Arrange
        var request = UpdateRequest(NewApplication.Title, [FirstSkill.Id.Value]);

        // Act
        var response = await Client.PutAsJsonAsync($"{ApplicationsRoute}/{Guid.NewGuid()}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotUpdateApplicationBecauseTitleTakenByAnotherApplication()
    {
        // Arrange
        var request = UpdateRequest(OtherApplication.Title, [FirstSkill.Id.Value]);

        // Act
        var response = await Client.PutAsJsonAsync($"{ApplicationsRoute}/{ExistingApplication.Id}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var dbApplication = await Context.JobApplications.SingleAsync(x => x.Id == ExistingApplication.Id);
        dbApplication.Title.Should().Be(ExistingApplication.Title);
    }

    [Fact]
    public async Task ShouldNotUpdateApplicationBecauseRequestIsInvalid()
    {
        // Arrange
        var request = UpdateRequest("ab", []);
        // Act
        var response = await Client.PutAsJsonAsync($"{ApplicationsRoute}/{ExistingApplication.Id}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var dbApplication = await Context.JobApplications.SingleAsync(x => x.Id == ExistingApplication.Id);
        dbApplication.Title.Should().Be(ExistingApplication.Title);
    }

    [Fact]
    public async Task ShouldDeleteApplication()
    {
        // Arrange
        var document = await AddDocumentAsync(ExistingApplication.Id, "cv.pdf", "delete");

        // Act
        var response = await Client.DeleteAsync($"{ApplicationsRoute}/{ExistingApplication.Id}");
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await Context.JobApplications.AnyAsync(x => x.Id == ExistingApplication.Id)).Should().BeFalse();
        (await Context.ApplicationSkills.AnyAsync(x => x.JobApplicationId == ExistingApplication.Id)).Should().BeFalse();
        (await Context.ApplicationDocuments.AnyAsync(x => x.JobApplicationId == ExistingApplication.Id)).Should().BeFalse();
        (await Context.ApplicationStatusHistories.AnyAsync(x => x.JobApplicationId == ExistingApplication.Id)).Should().BeFalse();

        (await Context.Skills.CountAsync()).Should().Be(3);

        // файл прибрано зі сховища
        FileStorage.Exists(document.FilePath).Should().BeFalse();
    }

    [Fact]
    public async Task ShouldNotDeleteApplicationBecauseApplicationNotFound()
    {
        // Act
        var response = await Client.DeleteAsync($"{ApplicationsRoute}/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Context.JobApplications.CountAsync()).Should().Be(2);
    }
}