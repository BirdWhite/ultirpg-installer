using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using UltiRpgInstaller.Models;
using UltiRpgInstaller.Services;
using Xunit;

namespace UltiRpgInstaller.Tests;

public sealed class ModInstallerServiceTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(
        Path.GetTempPath(),
        "ultirpg-mods-test-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task InstallAsync_DownloadsVerifiesSkipsAndRemovesDeselectedMods()
    {
        byte[] modBytes = Encoding.UTF8.GetBytes("fake-mod-jar-payload");
        string sha256;
        using (var sha = SHA256.Create())
        {
            sha256 = BitConverter.ToString(sha.ComputeHash(modBytes)).Replace("-", "").ToLowerInvariant();
        }

        int downloadCount = 0;
        var handler = new StubHttpMessageHandler(_ =>
        {
            downloadCount++;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(modBytes)
            };
        });

        var service = new ModInstallerService(new HttpClient(handler));
        var selectedMod = new ModEntry
        {
            Id = "sodium",
            Name = "Sodium",
            Category = "optimization",
            Filename = "sodium.jar",
            Url = "https://example.invalid/sodium.jar",
            Size = modBytes.Length,
            Sha256 = sha256
        };

        var optionalMod = new ModEntry
        {
            Id = "iris",
            Name = "Iris",
            Category = "optional",
            Filename = "iris.jar",
            Url = "https://example.invalid/iris.jar",
            Size = modBytes.Length,
            Sha256 = sha256
        };

        string modsDir = Path.Combine(_tempDir, "mods");
        Directory.CreateDirectory(modsDir);
        File.WriteAllBytes(Path.Combine(modsDir, "iris.jar"), modBytes);

        // First run: downloads sodium.jar and deletes deselected iris.jar
        await service.InstallAsync(_tempDir, [selectedMod], [optionalMod], []);

        Assert.Equal(1, downloadCount);
        Assert.True(File.Exists(Path.Combine(modsDir, "sodium.jar")));
        Assert.False(File.Exists(Path.Combine(modsDir, "iris.jar")));

        // Second run: sodium.jar matches SHA-256, so download is skipped
        await service.InstallAsync(_tempDir, [selectedMod], [], []);
        Assert.Equal(1, downloadCount);
    }

    [Fact]
    public async Task InstallAsync_ThrowsAndCleansTempFileOnHashMismatch()
    {
        byte[] modBytes = Encoding.UTF8.GetBytes("corrupted-payload");
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(modBytes)
        });

        var service = new ModInstallerService(new HttpClient(handler));
        var badMod = new ModEntry
        {
            Id = "fabric-api",
            Name = "Fabric API",
            Category = "required",
            Filename = "fabric-api.jar",
            Url = "https://example.invalid/fabric-api.jar",
            Size = modBytes.Length,
            Sha256 = new string('0', 64)
        };

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            service.InstallAsync(_tempDir, [badMod], [], []));

        string modsDir = Path.Combine(_tempDir, "mods");
        Assert.False(File.Exists(Path.Combine(modsDir, "fabric-api.jar")));
        Assert.False(File.Exists(Path.Combine(modsDir, "fabric-api.jar.downloading")));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }
}
