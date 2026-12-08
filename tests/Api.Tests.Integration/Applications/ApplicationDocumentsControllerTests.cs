using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Application.JobApplications.Commands;
using Application.JobApplications.Validators;
using Domain.Applications;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Files;
using Xunit;

namespace Api.Tests.Integration.Applications;

public class ApplicationDocumentsControllerTests(IntegrationTestWebFactory factory) : ApplicationTestsBase(factory)
{
    private string UploadRoute(JobApplicationId id, string segment = "images")
        => $"applications/{id}/{segment}";

    [Theory]
    [InlineData("images")]
    [InlineData("documents")]
    public async Task ShouldUploadDocument(string segment)
    {
        // Arrange
        var bytes = TestFiles.Pdf("upload");
        using var content = MultipartContentFactory.CreateFile("cv.pdf", "application/pdf", bytes);

        // Act
        var response = await Client.PostAsync(UploadRoute(ExistingApplication.Id, segment), content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var dto = await response.Content.ReadFromJsonAsync<ApplicationDocumentDto>();
        dto.Should().NotBeNull();
        dto!.OriginalName.Should().Be("cv.pdf");
        dto.SizeBytes.Should().Be(bytes.Length);

        var dbDocument = await Context.ApplicationDocuments
            .SingleAsync(x => x.Id == new ApplicationDocumentId(dto.Id));

        dbDocument.JobApplicationId.Should().Be(ExistingApplication.Id);
        dbDocument.Hash.Should().Be(TestFiles.Hash(bytes));

        dbDocument.FilePath.Should().Be($"{ExistingApplication.Id}/{dbDocument.Id}.pdf");
        FileStorage.GetBytes(dbDocument.FilePath).Should().Equal(bytes);
    }

    [Fact]
    public async Task ShouldNotUploadDocumentBecauseApplicationNotFound()
    {
        // Arrange
        using var content = MultipartContentFactory.CreateFile("cv.pdf", "application/pdf", TestFiles.Pdf("x"));

        // Act
        var response = await Client.PostAsync($"applications/{Guid.NewGuid()}/images", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        (await Context.ApplicationDocuments.CountAsync()).Should().Be(0);
        FileStorage.Paths.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldNotUploadDocumentBecauseSameContentAlreadyUploaded()
    {
        // Arrange
        var bytes = TestFiles.Pdf("duplicate");

        using var first = MultipartContentFactory.CreateFile("cv.pdf", "application/pdf", bytes);
        var firstResponse = await Client.PostAsync(UploadRoute(ExistingApplication.Id), first);
        firstResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        // такий самий під іншою назвою
        using var second = MultipartContentFactory.CreateFile("cv-copy.pdf", "application/pdf", bytes);

        // Act
        var response = await Client.PostAsync(UploadRoute(ExistingApplication.Id), second);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        (await Context.ApplicationDocuments.CountAsync(x => x.JobApplicationId == ExistingApplication.Id))
            .Should().Be(1);
        FileStorage.Paths.Should().HaveCount(1);
    }

    [Fact]
    public async Task ShouldUploadSameContentToAnotherApplication()
    {
        // Arrange
        var bytes = TestFiles.Pdf("shared");

        using var first = MultipartContentFactory.CreateFile("cv.pdf", "application/pdf", bytes);
        await Client.PostAsync(UploadRoute(ExistingApplication.Id), first);

        using var second = MultipartContentFactory.CreateFile("cv.pdf", "application/pdf", bytes);

        // Act
        var response = await Client.PostAsync(UploadRoute(OtherApplication.Id), second);
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        (await Context.ApplicationDocuments.CountAsync()).Should().Be(2);
    }

    [Theory]
    [InlineData("virus.exe")]
    [InlineData("noextension")]
    public async Task ShouldNotUploadDocumentBecauseFileTypeNotAllowed(string fileName)
    {
        // Arrange
        using var content = MultipartContentFactory.CreateFile(fileName, "application/octet-stream", TestFiles.Pdf("type"));

        // Act
        var response = await Client.PostAsync(UploadRoute(ExistingApplication.Id), content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await Context.ApplicationDocuments.CountAsync()).Should().Be(0);
        FileStorage.Paths.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldNotUploadDocumentBecauseFileIsTooLarge()
    {
        // Arrange
        var bytes = new byte[UploadApplicationDocumentCommandValidator.MaxSizeByte + 1];
        using var content = MultipartContentFactory.CreateFile("big.pdf", "application/pdf", bytes);

        // Act
        var response = await Client.PostAsync(UploadRoute(ExistingApplication.Id), content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Context.ApplicationDocuments.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task ShouldDownloadDocument()
    {
        // Arrange
        var document = await AddDocumentAsync(ExistingApplication.Id, "cv.pdf", "download");
        // Act
        var response = await Client.GetAsync($"applications/{ExistingApplication.Id}/documents/{document.Id}");
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
        response.Content.Headers.ContentDisposition!.FileName!.Trim('"').Should().Be("cv.pdf");
        (await response.Content.ReadAsByteArrayAsync()).Should().Equal(TestFiles.Pdf("download"));
    }

    [Fact]
    public async Task ShouldNotDownloadDocumentBecauseDocumentNotFound()
    {
        // Act
        var response = await Client.GetAsync($"applications/{ExistingApplication.Id}/documents/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotDownloadDocumentBecauseFileIsMissingInStorage()
    {
        // Arrange
        var document = await AddDocumentAsync(ExistingApplication.Id, "cv.pdf", "missing");
        await FileStorage.Delete(document.FilePath, CancellationToken.None);
        // Act
        var response = await Client.GetAsync($"applications/{ExistingApplication.Id}/documents/{document.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldDeleteDocument()
    {
        // Arrange
        var document = await AddDocumentAsync(ExistingApplication.Id, "cv.pdf", "remove");

        // Act
        var response = await Client.DeleteAsync($"applications/{ExistingApplication.Id}/documents/{document.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await Context.ApplicationDocuments.AnyAsync(x => x.Id == document.Id)).Should().BeFalse();
        FileStorage.Exists(document.FilePath).Should().BeFalse();
    }

    [Fact]
    public async Task ShouldNotDeleteDocumentBecauseDocumentNotFound()
    {
        // Act
        var response = await Client.DeleteAsync($"applications/{ExistingApplication.Id}/documents/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}