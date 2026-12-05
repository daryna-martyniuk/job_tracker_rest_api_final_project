using Domain.Applications;
using Tests.Data.Files;

namespace Tests.Data.Applications;

public static class ApplicationDocumentsTestData
{
    public static ApplicationDocument FirstTestDocument(JobApplicationId applicationId)
    {
        var bytes = TestFiles.Pdf("first");

        return ApplicationDocument.New(
            ApplicationDocumentId.New(),
            applicationId,
            "first-cv.pdf",
            "application/pdf",
            bytes.Length,
            TestFiles.Hash(bytes));
    }
}