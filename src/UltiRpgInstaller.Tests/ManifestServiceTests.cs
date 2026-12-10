using System.IO;
using System.Text.RegularExpressions;
using UltiRpgInstaller.Models;
using UltiRpgInstaller.Services;
using Xunit;

namespace UltiRpgInstaller.Tests;

public sealed class ManifestServiceTests
{
    [Fact]
    public async Task LoadManifestAsync_LoadsEmbeddedManifestWithExpectedElevenModsAndKeyPreset()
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
        Assert.Equal(11, manifest.Mods.Count);

        foreach (var mod in manifest.Mods)
        {
            Assert.True(
                mod.Url.StartsWith("https://cdn.modrinth.com/", StringComparison.Ordinal) ||
                mod.Url.StartsWith("https://github.com/UltiRPG/", StringComparison.Ordinal),
                $"Unexpected download URL for {mod.Id}: {mod.Url}");
            Assert.Matches(new Regex("^[0-9a-f]{64}$"), mod.Sha256);
            Assert.EndsWith(".jar", mod.Filename, StringComparison.OrdinalIgnoreCase);
        }

        ModEntry ultiClient = Assert.Single(manifest.Mods, m => m.Id == "ultirpg-client");
        Assert.Equal("required", ultiClient.Category);
        Assert.Equal("ultirpg-client.jar", ultiClient.Filename);
        Assert.Equal(
            "https://github.com/UltiRPG/ultirpg-client/releases/latest/download/ultirpg-client.jar",
            ultiClient.Url);

        Assert.Equal(4, manifest.Mods.Count(m => m.Category == "required"));
        Assert.Equal(5, manifest.Mods.Count(m => m.Category == "optimization"));
        Assert.Equal(2, manifest.Mods.Count(m => m.Category == "optional"));
        Assert.DoesNotContain(manifest.Mods, m => m.Id == "imblocker-original");
        Assert.All(
            manifest.Mods.Where(m => m.Category == "optional"),
            m => Assert.True(m.DefaultEnabled));

        Assert.Equal("key.keyboard.r", manifest.GameOptions["key_key.ultirpg.skill_1"]);
        Assert.Equal("key.keyboard.left.alt", manifest.GameOptions["key_key.push_to_talk"]);
        Assert.Equal("key.keyboard.m", manifest.GameOptions["key_key.journeymap.map_toggle_alt"]);

        List<string> boundKeyValues = manifest.GameOptions
            .Where(kv => kv.Key.StartsWith("key_", StringComparison.Ordinal))
            .Select(kv => kv.Value)
            .Where(v => !string.Equals(v, "key.keyboard.unknown", StringComparison.Ordinal))
            .ToList();
        Assert.Equal(boundKeyValues.Count, boundKeyValues.Distinct(StringComparer.Ordinal).Count());

        Assert.Equal(8, manifest.Files.Count);
        foreach (ExtraFileEntry file in manifest.Files)
        {
            Assert.Equal("journeymap/config/6.0", file.TargetDir);
            Assert.True(file.Overwrite);
            Assert.False(file.Optional);
            Assert.StartsWith(
                "https://raw.githubusercontent.com/UltiRPG/ultirpg-installer/main/presets/journeymap/config/6.0/",
                file.Url,
                StringComparison.Ordinal);
            Assert.Matches(new Regex("^[0-9a-f]{64}$"), file.Sha256);
        }
    }

    [Fact]
    public async Task LoadManifestAsync_ReadsExplicitLocalFileOverride()
    {
        string repoManifestPath = FindRepoManifestPath();
        var service = new ManifestService();

        ModManifest manifest = await service.LoadManifestAsync(repoManifestPath);

        Assert.Equal("1.21.1", manifest.MinecraftVersion);
        Assert.Equal(11, manifest.Mods.Count);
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
