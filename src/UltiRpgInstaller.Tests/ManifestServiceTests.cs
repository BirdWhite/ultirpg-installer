using System.IO;
using System.Text.RegularExpressions;
using UltiRpgInstaller.Models;
using UltiRpgInstaller.Services;
using Xunit;

namespace UltiRpgInstaller.Tests;

public sealed class ManifestServiceTests
{
    [Fact]
    public async Task LoadManifestAsync_LoadsEmbeddedManifestWithExpectedTenMods()
    {
        var service = new ManifestService();

        ModManifest manifest = await service.LoadManifestAsync();

        Assert.Equal("1.21.1", manifest.MinecraftVersion);
        Assert.False(string.IsNullOrWhiteSpace(manifest.FabricLoaderVersion));
        Assert.Equal("UltiRPG", manifest.Profile.GameDirName);
        Assert.Equal(8, manifest.Profile.DefaultRamGb);
        Assert.Equal("Enchanting_Table", manifest.Profile.Icon);
        Assert.Equal("ko_kr", manifest.GameOptions["lang"]);
        Assert.Equal("4", manifest.GameOptions["guiScale"]);
        Assert.Equal(10, manifest.Mods.Count);

        foreach (var mod in manifest.Mods)
        {
            Assert.StartsWith("https://cdn.modrinth.com/", mod.Url);
            Assert.Matches(new Regex("^[0-9a-f]{64}$"), mod.Sha256);
            Assert.EndsWith(".jar", mod.Filename, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Equal(3, manifest.Mods.Count(m => m.Category == "required"));
        Assert.Equal(5, manifest.Mods.Count(m => m.Category == "optimization"));
        Assert.Equal(2, manifest.Mods.Count(m => m.Category == "optional"));
        Assert.DoesNotContain(manifest.Mods, m => m.Id == "imblocker-original");
        Assert.All(
            manifest.Mods.Where(m => m.Category == "optional"),
            m => Assert.True(m.DefaultEnabled));
    }

    [Fact]
    public async Task LoadManifestAsync_ReadsExplicitLocalFileOverride()
    {
        string repoManifestPath = FindRepoManifestPath();
        var service = new ManifestService();

        ModManifest manifest = await service.LoadManifestAsync(repoManifestPath);

        Assert.Equal("1.21.1", manifest.MinecraftVersion);
        Assert.Equal(10, manifest.Mods.Count);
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
