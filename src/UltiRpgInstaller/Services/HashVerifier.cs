using System.IO;
using System.Security.Cryptography;

namespace UltiRpgInstaller.Services;

public static class HashVerifier
{
    public static async Task<string> ComputeSha256Async(string filePath, CancellationToken ct = default)
    {
        using var sha = SHA256.Create();
        return await ComputeHashAsync(filePath, sha, ct).ConfigureAwait(false);
    }

    public static async Task<string> ComputeSha512Async(string filePath, CancellationToken ct = default)
    {
        using var sha = SHA512.Create();
        return await ComputeHashAsync(filePath, sha, ct).ConfigureAwait(false);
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
            return string.Equals(actual, expectedSha256!.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        if (!string.IsNullOrWhiteSpace(expectedSha512))
        {
            string actual = await ComputeSha512Async(filePath, ct).ConfigureAwait(false);
            return string.Equals(actual, expectedSha512!.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        return true;
    }

    private static async Task<string> ComputeHashAsync(
        string filePath,
        HashAlgorithm algorithm,
        CancellationToken ct)
    {
        using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            useAsync: true);

        byte[] buffer = new byte[81920];
        int bytesRead;
        while ((bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, ct).ConfigureAwait(false)) > 0)
        {
            algorithm.TransformBlock(buffer, 0, bytesRead, null, 0);
        }

        algorithm.TransformFinalBlock([], 0, 0);
        return FileCompat.ToLowerHex(algorithm.Hash ?? []);
    }
}
