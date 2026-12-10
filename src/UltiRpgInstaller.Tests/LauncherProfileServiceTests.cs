using System.IO;
using System.Text.Json.Nodes;
using UltiRpgInstaller.Models;
using UltiRpgInstaller.Services;
using Xunit;

namespace UltiRpgInstaller.Tests;

public sealed class LauncherProfileServiceTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(
        Path.GetTempPath(),
        "ultirpg-profile-test-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task UpsertProfileAsync_PreservesExistingProfilesAndCreatesBackup()
    {
        Directory.CreateDirectory(_tempDir);
        string profilesPath = Path.Combine(_tempDir, "launcher_profiles.json");
        string initialJson = """
        {
          "profiles": {
            "vanilla-1211": {
              "name": "Latest Release",
              "type": "latest-release",
              "lastVersionId": "1.21.1"
            }
          },
          "settings": {
            "keepLauncherOpen": true
          },
          "version": 3
        }
        """;
        File.WriteAllText(profilesPath, initialJson);

        var service = new LauncherProfileService();
        var config = new ProfileConfig
        {
            Id = "ultirpg",
            Name = "얼티메이트 RPG",
            GameDirName = "UltiRPG",
            DefaultRamGb = 4
        };

        string gameDir = await service.UpsertProfileAsync(
            _tempDir,
            config,
            "fabric-loader-0.20.1-1.21.1",
            ramGb: 6);

        Assert.Equal(Path.Combine(_tempDir, "UltiRPG"), gameDir);
        Assert.True(Directory.Exists(gameDir));
        Assert.NotEmpty(Directory.GetFiles(_tempDir, "launcher_profiles.json.bak.*"));

        JsonObject root = JsonNode.Parse(File.ReadAllText(profilesPath))!.AsObject();
        Assert.True(root["settings"]!["keepLauncherOpen"]!.GetValue<bool>());
        Assert.Equal("Latest Release", root["profiles"]!["vanilla-1211"]!["name"]!.GetValue<string>());

        JsonObject ulti = root["profiles"]!["ultirpg"]!.AsObject();
        Assert.Equal("얼티메이트 RPG", ulti["name"]!.GetValue<string>());
        Assert.Equal("Enchanting_Table", ulti["icon"]!.GetValue<string>());
        Assert.Equal("fabric-loader-0.20.1-1.21.1", ulti["lastVersionId"]!.GetValue<string>());
        Assert.Equal(gameDir, ulti["gameDir"]!.GetValue<string>());
        Assert.Contains("-Xmx6G", ulti["javaArgs"]!.GetValue<string>());
        Assert.Null(ulti["javaDir"]);
    }

    [Fact]
    public async Task UpsertProfileAsync_CreatesFileWhenMissing()
    {
        var service = new LauncherProfileService();
        var config = new ProfileConfig();

        string gameDir = await service.UpsertProfileAsync(
            _tempDir,
            config,
            "fabric-loader-0.20.1-1.21.1",
            ramGb: 4);

        string profilesPath = Path.Combine(_tempDir, "launcher_profiles.json");
        Assert.True(File.Exists(profilesPath));
        JsonObject root = JsonNode.Parse(File.ReadAllText(profilesPath))!.AsObject();
        Assert.Equal(gameDir, root["profiles"]!["ultirpg"]!["gameDir"]!.GetValue<string>());
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}
