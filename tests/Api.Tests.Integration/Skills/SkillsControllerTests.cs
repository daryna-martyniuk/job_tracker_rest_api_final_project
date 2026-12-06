using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.Skills;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Skills;
using Xunit;

namespace Api.Tests.Integration.Skills;

public class SkillsControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private readonly Skill _firstTestSkill;   // немає в бд
    private readonly Skill _secondTestSkill;  

    private readonly string _skillsRoute;
    private readonly string _secondSkillRoute;

    public SkillsControllerTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _firstTestSkill = SkillsTestData.FirstTestSkill();
        _secondTestSkill = SkillsTestData.SecondTestSkill();

        _skillsRoute = "skills";
        _secondSkillRoute = $"skills/{_secondTestSkill.Id}";
    }

    [Fact]
    public async Task ShouldCreateSkill()
    {
        // Arrange
        var request = new CreateSkillDto(_firstTestSkill.Name);

        // Act
        var response = await Client.PostAsJsonAsync(_skillsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var dto = await response.Content.ReadFromJsonAsync<SkillDto>();
        dto.Should().NotBeNull();
        dto!.Id.Should().NotBeEmpty();

        var dbSkill = await Context.Skills.SingleAsync(x => x.Id == new SkillId(dto.Id));
        dbSkill.Name.Should().Be(_firstTestSkill.Name);
    }

    [Fact]
    public async Task ShouldNotCreateSkillBecauseNameAlreadyTaken()
    {
        // Arrange
        var request = new CreateSkillDto(_secondTestSkill.Name);

        // Act
        var response = await Client.PostAsJsonAsync(_skillsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var dbSkill = await Context.Skills.SingleAsync(x => x.Name == _secondTestSkill.Name);
        dbSkill.Id.Should().Be(_secondTestSkill.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" Python")]
    [InlineData("Python ")]
    public async Task ShouldNotCreateSkillBecauseRequestIsInvalid(string name)
    {
        // Arrange
        var request = new CreateSkillDto(name);

        // Act
        var response = await Client.PostAsJsonAsync(_skillsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await response.Content.ReadAsStringAsync()).Should().Contain("Name");
        (await Context.Skills.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task ShouldNotCreateSkillBecauseNameIsTooLong()
    {
        // Arrange
        var request = new CreateSkillDto(new string('a', 256));

        // Act
        var response = await Client.PostAsJsonAsync(_skillsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Context.Skills.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task ShouldGetSkill()
    {
        // Act
        var response = await Client.GetAsync(_secondSkillRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dto = await response.Content.ReadFromJsonAsync<SkillDto>();
        dto.Should().NotBeNull();
        dto!.Id.Should().Be(_secondTestSkill.Id.Value);
        dto.Name.Should().Be(_secondTestSkill.Name);
    }

    [Fact]
    public async Task ShouldNotGetSkillBecauseSkillNotFound()
    {
        // Act
        var response = await Client.GetAsync($"skills/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotGetSkillBecauseIdIsEmpty()
    {
        // Act
        var response = await Client.GetAsync($"skills/{Guid.Empty}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldGetSkills()
    {
        // Act
        var response = await Client.GetAsync(_skillsRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dtos = await response.Content.ReadFromJsonAsync<List<SkillDto>>();
        dtos.Should().NotBeNull();
        dtos!.Select(x => x.Id).Should().BeEquivalentTo(new[] { _secondTestSkill.Id.Value });
    }
    
    [Fact]
    public async Task ShouldNotCreateSkillBecauseNameDiffersOnlyByCase()
    {
        // Arrange
        var request = new CreateSkillDto(_secondTestSkill.Name.ToUpperInvariant());

        // Act
        var response = await Client.PostAsJsonAsync(_skillsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Context.Skills.CountAsync()).Should().Be(1);
    }

    public async Task InitializeAsync()
    {
        await Context.Skills.AddAsync(_secondTestSkill);

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        await Context.Skills.ExecuteDeleteAsync();

        Context.ChangeTracker.Clear();
    }
}