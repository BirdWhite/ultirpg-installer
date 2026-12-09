using System.IO;
using System.Security.Cryptography;

namespace UltiRpgInstaller.Services;

public static class HashVerifier
{
    public static async Task<string> ComputeSha256Async(string filePath, CancellationToken ct = default)
    {
        await using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            useAsync: true);

        byte[] hash = await SHA256.HashDataAsync(stream, ct).ConfigureAwait(false);
        return Convert.ToHexStringLower(hash);
    }

    public static async Task<string> ComputeSha512Async(string filePath, CancellationToken ct = default)
    {
        await using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            useAsync: true);

        byte[] hash = await SHA512.HashDataAsync(stream, ct).ConfigureAwait(false);
        return Convert.ToHexStringLower(hash);
    }

    public static async Task<bool> VerifyFileAsync(
        string filePath,
        string? expectedSha256,
        string? expectedSha512,
        CancellationToken ct = default)
    {
        if (!File.Exists(filePath))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(expectedSha256))
        {
            string actual = await ComputeSha256Async(filePath, ct).ConfigureAwait(false);
            return string.Equals(actual, expectedSha256.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        if (!string.IsNullOrWhiteSpace(expectedSha512))
        {
            string actual = await ComputeSha512Async(filePath, ct).ConfigureAwait(false);
            return string.Equals(actual, expectedSha512.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        return true;
    }
}
