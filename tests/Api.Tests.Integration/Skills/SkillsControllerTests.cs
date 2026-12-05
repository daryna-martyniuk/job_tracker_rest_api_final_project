using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using FluentAssertions;
using Tests.Common;
using Xunit;

namespace Api.Tests.Integration.Skills;

public class SkillsControllerTests(IntegrationTestWebFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task ShouldCreateSkill()
    {
        // Arrange
        var request = new CreateSkillDto("Python");

        // Act
        var response = await Client.PostAsJsonAsync("skills", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }
}