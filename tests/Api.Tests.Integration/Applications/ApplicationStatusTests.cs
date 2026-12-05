using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.Applications;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Xunit;

namespace Api.Tests.Integration.Applications;

public class ApplicationStatusTests(IntegrationTestWebFactory factory) : ApplicationTestsBase(factory)
{
    private string StatusRoute(JobApplicationId id) => $"applications/{id}/status";

    [Fact]
    public async Task ShouldChangeStatus()
    {
        // Arrange
        var request = new ChangeApplicationStatusDto(ApplicationStatus.Interview, "HR call on Thursday");

        // Act
        var response = await Client.PatchAsJsonAsync(StatusRoute(ExistingApplication.Id), request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dto = await response.Content.ReadFromJsonAsync<JobApplicationDto>();
        dto.Should().NotBeNull();
        dto!.Status.Should().Be(ApplicationStatus.Interview);
        dto.StatusHistory.Should().HaveCount(2);

        var dbApplication = await Context.JobApplications
            .Include(x => x.StatusHistory)
            .SingleAsync(x => x.Id == ExistingApplication.Id);

        dbApplication.Status.Should().Be(ApplicationStatus.Interview);
        dbApplication.UpdatedAt.Should().NotBeNull();
        dbApplication.StatusHistory!.Should().ContainSingle(x =>
            x.Status == ApplicationStatus.Interview && x.Comment == "HR call on Thursday");
    }

    [Fact]
    public async Task ShouldNotAddHistoryWhenStatusIsUnchanged()
    {
        // Arrange
        var request = new ChangeApplicationStatusDto(ApplicationStatus.Applied, null);

        // Act
        var response = await Client.PatchAsJsonAsync(StatusRoute(ExistingApplication.Id), request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        (await Context.ApplicationStatusHistories.CountAsync(x => x.JobApplicationId == ExistingApplication.Id))
            .Should().Be(1);
    }

    [Fact]
    public async Task ShouldNotChangeStatusBecauseStatusIsInvalid()
    {
        // Arrange
        var request = new ChangeApplicationStatusDto((ApplicationStatus)99, null);

        // Act
        var response = await Client.PatchAsJsonAsync(StatusRoute(ExistingApplication.Id), request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var dbApplication = await Context.JobApplications.SingleAsync(x => x.Id == ExistingApplication.Id);
        dbApplication.Status.Should().Be(ApplicationStatus.Applied);
    }

    [Fact]
    public async Task ShouldNotChangeStatusBecauseApplicationNotFound()
    {
        // Arrange
        var request = new ChangeApplicationStatusDto(ApplicationStatus.Offer, null);

        // Act
        var response = await Client.PatchAsJsonAsync($"applications/{Guid.NewGuid()}/status", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}