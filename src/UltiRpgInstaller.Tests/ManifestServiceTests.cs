using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;
using UltiRpgInstaller.Services;
using Xunit;

namespace UltiRpgInstaller.Tests;

public sealed class ManifestServiceTests
{
    [Fact]
    public async Task LoadManifestAsync_ReadsRepositoryManifestWithAllElevenMods()
    {
        string repoManifestPath = FindRepoManifestPath();
        var service = new ManifestService(new HttpClient());

        ManifestLoadResult result = await service.LoadManifestAsync(repoManifestPath);

        Assert.Equal("1.21.1", result.Manifest.MinecraftVersion);
        Assert.False(string.IsNullOrWhiteSpace(result.Manifest.FabricLoaderVersion));
        Assert.Equal("UltiRPG", result.Manifest.Profile.GameDirName);
        Assert.Equal(11, result.Manifest.Mods.Count);

        foreach (var mod in result.Manifest.Mods)
        {
            Assert.StartsWith("https://cdn.modrinth.com/", mod.Url);
            Assert.Matches(new Regex("^[0-9a-f]{64}$"), mod.Sha256);
            Assert.EndsWith(".jar", mod.Filename, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Equal(3, result.Manifest.Mods.Count(m => m.Category == "required"));
        Assert.Equal(5, result.Manifest.Mods.Count(m => m.Category == "optimization"));
        Assert.Equal(3, result.Manifest.Mods.Count(m => m.Category == "optional"));
    }

    private static string FindRepoManifestPath()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null)
        {
            string candidate = Path.Combine(dir.FullName, "manifest", "mods.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("Could not locate repository manifest/mods.json from test output directory.");
    }
}
