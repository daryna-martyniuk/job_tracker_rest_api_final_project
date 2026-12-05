using System.Security.Cryptography;
using System.Text;

namespace Tests.Data.Files;

public static class TestFiles
{
    public static byte[] Pdf(string seed) => Encoding.UTF8.GetBytes($"%PDF-1.4 test file {seed}");

    public static string Hash(byte[] content) => Convert.ToHexString(SHA256.HashData(content));
}