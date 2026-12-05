using System.Net.Http.Headers;

namespace Tests.Common;

public static class MultipartContentFactory
{
    public static MultipartFormDataContent CreateFile(string fileName, string contentType, byte[] bytes)
    {
        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);

        return new MultipartFormDataContent
        {
            { fileContent, "file", fileName }
        };
    }
}