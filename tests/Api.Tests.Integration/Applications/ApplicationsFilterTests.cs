using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.Applications;
using Domain.Companies;
using Domain.Skills;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Applications;
using Xunit;

namespace Api.Tests.Integration.Applications;

public class ApplicationsFilterTests : BaseIntegrationTest, IAsyncLifetime
{
    private static readonly DateTime Today = DateTime.UtcNow.Date;

    private readonly Company _acme = Company.New(CompanyId.New(), "Acme", null, null);
    private readonly Company _globex = Company.New(CompanyId.New(), "Globex", null, null);

    private readonly Skill _python = Skill.New(SkillId.New(), "Python");
    private readonly Skill _sql = Skill.New(SkillId.New(), "SQL");
    private readonly Skill _react = Skill.New(SkillId.New(), "React");

    private readonly JobApplication _first;   // Applied, Remote, FullTime, Acme, Python
    private readonly JobApplication _second;  // Interview, Hybrid, FullTime, Globex, SQL
    private readonly JobApplication _third;   // Rejected, Office, Internship, Acme, React
    private readonly JobApplication _fourth;  // Offer, Remote, Contract, Globex, Python + SQL

    public ApplicationsFilterTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _first = JobApplicationsTestData.Create(
            _acme.Id, "Junior Python Developer, Acme", "Remote role with mentoring",
            DateOnly.FromDateTime(Today.AddDays(-30)), WorkFormat.Remote, EmploymentType.FullTime,
            ApplicationAttributes.Empty(), ApplicationStatus.Applied, Today.AddDays(-30));

        _second = JobApplicationsTestData.Create(
            _globex.Id, "Middle .NET Developer, Globex", "Backend role with databases",
            DateOnly.FromDateTime(Today.AddDays(-20)), WorkFormat.Hybrid, EmploymentType.FullTime,
            ApplicationAttributes.Empty(), ApplicationStatus.Interview, Today.AddDays(-20));

        _third = JobApplicationsTestData.Create(
            _acme.Id, "Trainee React Developer, Acme", "Frontend internship program",
            DateOnly.FromDateTime(Today.AddDays(-10)), WorkFormat.Office, EmploymentType.Internship,
            ApplicationAttributes.Empty(), ApplicationStatus.Rejected, Today.AddDays(-10));

        _fourth = JobApplicationsTestData.Create(
            _globex.Id, "Senior Go Engineer, Globex", "Offer received for senior role",
            DateOnly.FromDateTime(Today.AddDays(-2)), WorkFormat.Remote, EmploymentType.Contract,
            ApplicationAttributes.Empty(), ApplicationStatus.Offer, Today.AddDays(-2));
    }

    private static SearchJobApplicationDto NoFilter()
        => new(null, null, null, null, null, null, null, null, null, null, null);

    private async Task<List<Guid>> FilterIdsAsync(SearchJobApplicationDto request)
    {
        var response = await Client.PostAsJsonAsync("applications/filter", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dtos = await response.Content.ReadFromJsonAsync<List<JobApplicationDto>>();
        dtos.Should().NotBeNull();

        return dtos!.Select(x => x.Id).ToList();
    }

    private static Guid[] Ids(params JobApplication[] applications)
        => applications.Select(x => x.Id.Value).ToArray();

    [Fact]
    public async Task ShouldFilterByTitle()
    {
        // Arrange
        var request = NoFilter() with { Title = "python" };

        // Act
        var ids = await FilterIdsAsync(request);

        // Assert
        ids.Should().BeEquivalentTo(Ids(_first));
    }

    [Fact]
    public async Task ShouldFilterByTitleIgnoringCase()
    {
        // Arrange
        var request = NoFilter() with { Title = "DEVELOPER" };

        // Act
        var ids = await FilterIdsAsync(request);

        // Assert
        ids.Should().BeEquivalentTo(Ids(_first, _second, _third));
    }

    [Fact]
    public async Task ShouldTreatPercentSignInTitleLiterally()
    {
        // Arrange
        var request = NoFilter() with { Title = "%" };

        // Act
        var ids = await FilterIdsAsync(request);

        // Assert
        ids.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldFilterByDescription()
    {
        // Arrange
        var request = NoFilter() with { Description = "role" };

        // Act
        var ids = await FilterIdsAsync(request);

        // Assert
        ids.Should().BeEquivalentTo(Ids(_first, _second, _fourth));
    }

    [Fact]
    public async Task ShouldFilterByCompany()
    {
        // Arrange
        var request = NoFilter() with { CompanyId = _globex.Id.Value };

        // Act
        var ids = await FilterIdsAsync(request);

        // Assert
        ids.Should().BeEquivalentTo(Ids(_second, _fourth));
    }

    [Fact]
    public async Task ShouldFilterBySkill()
    {
        // Arrange
        var request = NoFilter() with { SkillId = _python.Id.Value };

        // Act
        var ids = await FilterIdsAsync(request);

        // Assert
        ids.Should().BeEquivalentTo(Ids(_first, _fourth));
    }

    [Fact]
    public async Task ShouldFilterByStatus()
    {
        // Arrange
        var request = NoFilter() with { Status = "Interview" };

        // Act
        var ids = await FilterIdsAsync(request);

        // Assert
        ids.Should().BeEquivalentTo(Ids(_second));
    }

    [Fact]
    public async Task ShouldFilterByWorkFormat()
    {
        // Arrange
        var request = NoFilter() with { WorkFormat = "Remote" };

        // Act
        var ids = await FilterIdsAsync(request);

        // Assert
        ids.Should().BeEquivalentTo(Ids(_first, _fourth));
    }

    [Fact]
    public async Task ShouldFilterByEmploymentType()
    {
        // Arrange
        var request = NoFilter() with { EmploymentType = "Internship" };

        // Act
        var ids = await FilterIdsAsync(request);

        // Assert
        ids.Should().BeEquivalentTo(Ids(_third));
    }

    [Fact]
    public async Task ShouldFilterByAppliedAtFromInclusive()
    {
        // Arrange
        var request = NoFilter() with { AppliedAtFrom = _second.AppliedAt };

        // Act
        var ids = await FilterIdsAsync(request);

        // Assert
        ids.Should().BeEquivalentTo(Ids(_second, _third, _fourth));
    }

    [Fact]
    public async Task ShouldFilterByAppliedAtToInclusive()
    {
        // Arrange
        var request = NoFilter() with { AppliedAtTo = _second.AppliedAt };

        // Act
        var ids = await FilterIdsAsync(request);

        // Assert
        ids.Should().BeEquivalentTo(Ids(_first, _second));
    }

    [Fact]
    public async Task ShouldFilterByAppliedAtRange()
    {
        // Arrange
        var request = NoFilter() with
        {
            AppliedAtFrom = _second.AppliedAt,
            AppliedAtTo = _third.AppliedAt
        };

        // Act
        var ids = await FilterIdsAsync(request);

        // Assert
        ids.Should().BeEquivalentTo(Ids(_second, _third));
    }

    [Fact]
    public async Task ShouldFilterByCreatedAtFromInclusive()
    {
        // Arrange
        var request = NoFilter() with { CreatedAtFrom = Today.AddDays(-20) };

        // Act
        var ids = await FilterIdsAsync(request);

        // Assert
        ids.Should().BeEquivalentTo(Ids(_second, _third, _fourth));
    }

    [Fact]
    public async Task ShouldFilterByCreatedAtToInclusive()
    {
        // Arrange
        var request = NoFilter() with { CreatedAtTo = Today.AddDays(-20) };

        // Act
        var ids = await FilterIdsAsync(request);

        // Assert
        ids.Should().BeEquivalentTo(Ids(_first, _second));
    }

    [Fact]
    public async Task ShouldFilterByCombinationOfParameters()
    {
        // Arrange
        var request = NoFilter() with
        {
            WorkFormat = "Remote",
            CompanyId = _globex.Id.Value
        };

        // Act
        var ids = await FilterIdsAsync(request);

        // Assert
        ids.Should().BeEquivalentTo(Ids(_fourth));
    }

    [Fact]
    public async Task ShouldReturnAllApplicationsWithoutParameters()
    {
        // Arrange
        var request = NoFilter();

        // Act
        var ids = await FilterIdsAsync(request);

        // Assert
        ids.Should().BeEquivalentTo(Ids(_first, _second, _third, _fourth));
    }

    [Fact]
    public async Task ShouldReturnEmptyListWhenNothingMatches()
    {
        // Arrange
        var request = NoFilter() with { Title = "nonexistent" };

        // Act
        var ids = await FilterIdsAsync(request);

        // Assert
        ids.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldRejectUnknownStatusFilter()
    {
        var request = NoFilter() with { Status = "Unknown" };

        var response = await Client.PostAsJsonAsync("applications/filter", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    public async Task InitializeAsync()
    {
        await Context.Companies.AddRangeAsync(_acme, _globex);
        await Context.Skills.AddRangeAsync(_python, _sql, _react);
        await Context.JobApplications.AddRangeAsync(_first, _second, _third, _fourth);

        await Context.ApplicationSkills.AddRangeAsync(
            ApplicationSkill.New(_first.Id, _python.Id),
            ApplicationSkill.New(_second.Id, _sql.Id),
            ApplicationSkill.New(_third.Id, _react.Id),
            ApplicationSkill.New(_fourth.Id, _python.Id),
            ApplicationSkill.New(_fourth.Id, _sql.Id));

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        await Context.JobApplications.ExecuteDeleteAsync();
        await Context.Skills.ExecuteDeleteAsync();
        await Context.Companies.ExecuteDeleteAsync();

        Context.ChangeTracker.Clear();
    }
}