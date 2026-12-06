using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.Companies;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Companies;
using Xunit;

namespace Api.Tests.Integration.Companies;

public class CompaniesControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private readonly Company _firstTestCompany;
    private readonly Company _secondTestCompany;
    private readonly Company _thirdTestCompany;

    private readonly string _companiesRoute;
    private readonly string _secondCompanyRoute;

    public CompaniesControllerTests(IntegrationTestWebFactory factory)
        : base(factory)
    {
        _firstTestCompany = CompaniesTestData.FirstTestCompany();
        _secondTestCompany = CompaniesTestData.SecondTestCompany();
        _thirdTestCompany =  CompaniesTestData.ThirdTestCompany();

        _companiesRoute = "companies";
        _secondCompanyRoute = $"companies/{_secondTestCompany.Id.Value}";
    }

    [Fact]
    public async Task ShouldCreateCompany()
    {
        // Arrange
        var request = new CreateCompanyDto(
            _firstTestCompany.Name,
            _firstTestCompany.Website,
            _firstTestCompany.Notes);

        // Act
        var response = await Client.PostAsJsonAsync(_companiesRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var dto = await response.Content.ReadFromJsonAsync<CompanyDto>();
        dto.Should().NotBeNull();

        var dbCompany = await Context.Companies.SingleAsync(x => x.Id == new CompanyId(dto!.Id));
        dbCompany.Name.Should().Be(_firstTestCompany.Name);
        dbCompany.Website.Should().Be(_firstTestCompany.Website);
        dbCompany.Notes.Should().Be(_firstTestCompany.Notes);
    }

    [Fact]
    public async Task ShouldStoreNullInsteadOfEmptyOptionalStrings()
    {
        // Arrange
        var request = new CreateCompanyDto("Company", "", "    ");

        // Act
        var response = await Client.PostAsJsonAsync(_companiesRoute, request);
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var dbCompany = await Context.Companies.SingleAsync(x => x.Name == "Company");
        dbCompany.Website.Should().BeNull();
        dbCompany.Notes.Should().BeNull();
    }

    [Fact]
    public async Task ShouldNotCreateCompanyBecauseNameAlreadyTaken()
    {
        // Arrange
        var request = new CreateCompanyDto(
            _secondTestCompany.Name,
            _secondTestCompany.Website,
            _secondTestCompany.Notes);
        // Act
        var response = await Client.PostAsJsonAsync(_companiesRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var dbCompany = await Context.Companies.SingleAsync(x => x.Name == _secondTestCompany.Name);
        dbCompany.Id.Should().Be(_secondTestCompany.Id);
    }

    [Fact]
    public async Task ShouldNotCreateCompanyBecauseWebsiteIsInvalid()
    {
        // Arrange
        var request = new CreateCompanyDto(
            Name: "Invalid Website Company",
            Website: "not-a-valid-url",
            Notes: _firstTestCompany.Notes);

        // Act
        var response = await Client.PostAsJsonAsync(_companiesRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var companyExists = await Context.Companies.AnyAsync(x => x.Name == request.Name);
        companyExists.Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ShouldNotCreateCompanyBecauseRequestIsInvalid(string invalidName)
    {
        // Arrange
        var request = new CreateCompanyDto(invalidName, "https://example.com", "Some notes");
        // Act
        var response = await Client.PostAsJsonAsync(_companiesRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldGetCompany()
    {
        // Act
        var response = await Client.GetAsync(_secondCompanyRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var company = await response.Content.ReadFromJsonAsync<CompanyDto>();
        company.Should().NotBeNull();
        company!.Id.Should().Be(_secondTestCompany.Id.Value);
        company.Name.Should().Be(_secondTestCompany.Name);
        company.Website.Should().Be(_secondTestCompany.Website);
        company.Notes.Should().Be(_secondTestCompany.Notes);
    }

    [Fact]
    public async Task ShouldNotGetCompanyBecauseNotFound()
    {
        // Arrange
        var nonExistingCompanyId = Guid.NewGuid();

        // Act
        var response = await Client.GetAsync($"{_companiesRoute}/{nonExistingCompanyId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotGetCompanyBecauseIdIsEmpty()
    {
        // Act
        var response = await Client.GetAsync($"{_companiesRoute}/{Guid.Empty}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldGetCompanies()
    {
        // Act
        var response = await Client.GetAsync(_companiesRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var companies = await response.Content.ReadFromJsonAsync<List<CompanyDto>>();
        companies.Should().NotBeNull();
        companies!.Select(x => x.Id).Should().BeEquivalentTo([_secondTestCompany.Id.Value, _thirdTestCompany.Id.Value]);
    }
    
    [Fact]
    public async Task ShouldNotCreateCompanyBecauseNameDiffersOnlyByCase()
    {
        // Arrange
        var request = new CreateCompanyDto(_secondTestCompany.Name.ToLowerInvariant(), null, null);

        // Act
        var response = await Client.PostAsJsonAsync("companies", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Context.Companies.CountAsync()).Should().Be(2);
    }
    
    
        [Fact]
    public async Task ShouldUpdateCompany()
    {
        // Arrange
        var request = new UpdateCompanyDto("Globex Corporation", "https://globex.example.com", "Updated notes");

        // Act
        var response = await Client.PutAsJsonAsync($"companies/{_secondTestCompany.Id}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dbCompany = await Context.Companies.SingleAsync(x => x.Id == _secondTestCompany.Id);
        dbCompany.Name.Should().Be("Globex Corporation");
        dbCompany.Website.Should().Be("https://globex.example.com");
        dbCompany.Notes.Should().Be("Updated notes");
        dbCompany.UpdatedAt.Should().NotBeNull();
        dbCompany.CreatedAt.Should().BeCloseTo(_secondTestCompany.CreatedAt, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task ShouldUpdateCompanyWithoutChangingName()
    {
        // Arrange
        var request = new UpdateCompanyDto(_secondTestCompany.Name, null, "Only notes changed");

        // Act
        var response = await Client.PutAsJsonAsync($"companies/{_secondTestCompany.Id}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ShouldNotUpdateCompanyBecauseNameTakenByAnotherCompany()
    {
        // Arrange
        var request = new UpdateCompanyDto(_thirdTestCompany.Name, null, null);

        // Act
        var response = await Client.PutAsJsonAsync($"companies/{_secondTestCompany.Id}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var dbCompany = await Context.Companies.SingleAsync(x => x.Id == _secondTestCompany.Id);
        dbCompany.Name.Should().Be(_secondTestCompany.Name);
    }

    [Fact]
    public async Task ShouldNotUpdateCompanyBecauseCompanyNotFound()
    {
        // Act
        var response = await Client.PutAsJsonAsync($"companies/{Guid.NewGuid()}", new UpdateCompanyDto("Hooli", null, null));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotUpdateCompanyBecauseRequestIsInvalid()
    {
        // Act
        var response = await Client.PutAsJsonAsync(
            $"companies/{_secondTestCompany.Id}",
            new UpdateCompanyDto("", "не-посилання", null));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldNotUpdateCompanyBecauseIdIsEmpty()
    {
        // Act
        var response = await Client.PutAsJsonAsync($"companies/{Guid.Empty}", new UpdateCompanyDto("Hooli", null, null));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    public async Task InitializeAsync()
    {
        await Context.Companies.AddRangeAsync(_secondTestCompany, _thirdTestCompany);

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        await Context.Companies.ExecuteDeleteAsync();
    }
}