using System.IO;
using System.Text;
using UltiRpgInstaller.Services;
using Xunit;

namespace UltiRpgInstaller.Tests;

public sealed class GameOptionsServiceTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(
        Path.GetTempPath(),
        "ultirpg-options-test-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task ApplyOptionsAsync_CreatesOptionsTxtWithoutUtf8Bom()
    {
        var service = new GameOptionsService();
        var options = new Dictionary<string, string>
        {
            ["lang"] = "ko_kr",
            ["guiScale"] = "4"
        };

        await service.ApplyOptionsAsync(_tempDir, options);

        string optionsPath = Path.Combine(_tempDir, "options.txt");
        Assert.True(File.Exists(optionsPath));

        byte[] raw = File.ReadAllBytes(optionsPath);
        Assert.False(raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF);

        string[] lines = File.ReadAllLines(optionsPath, Encoding.UTF8);
        Assert.Contains("lang:ko_kr", lines);
        Assert.Contains("guiScale:4", lines);
    }

    [Fact]
    public async Task ApplyOptionsAsync_OverridesEnforcedKeysAndPreservesExistingSettings()
    {
        Directory.CreateDirectory(_tempDir);
        string optionsPath = Path.Combine(_tempDir, "options.txt");
        File.WriteAllText(
            optionsPath,
            "fov:0.5\nlang:en_us\nguiScale:0\nrenderDistance:12\n",
            new UTF8Encoding(false));

        var service = new GameOptionsService();
        var options = new Dictionary<string, string>
        {
            ["lang"] = "ko_kr",
            ["guiScale"] = "4"
        };

        await service.ApplyOptionsAsync(_tempDir, options);

        string[] lines = File.ReadAllLines(optionsPath, Encoding.UTF8);
        Assert.Equal(
            new[] { "fov:0.5", "lang:ko_kr", "guiScale:4", "renderDistance:12" },
            lines);
    }

    [Fact]
    public async Task ApplyOptionsAsync_WritesDefaultOptionsWhenMissing()
    {
        var service = new GameOptionsService();
        var enforced = new Dictionary<string, string>
        {
            ["lang"] = "ko_kr",
            ["guiScale"] = "4"
        };
        var defaults = new Dictionary<string, string>
        {
            ["key_key.ultirpg.skill_1"] = "key.keyboard.r",
            ["key_key.push_to_talk"] = "key.keyboard.left.alt"
        };

        await service.ApplyOptionsAsync(_tempDir, enforced, defaults);

        string[] lines = File.ReadAllLines(Path.Combine(_tempDir, "options.txt"), Encoding.UTF8);
        Assert.Contains("lang:ko_kr", lines);
        Assert.Contains("guiScale:4", lines);
        Assert.Contains("key_key.ultirpg.skill_1:key.keyboard.r", lines);
        Assert.Contains("key_key.push_to_talk:key.keyboard.left.alt", lines);
    }

    [Fact]
    public async Task ApplyOptionsAsync_PreservesExistingUserKeysWhileApplyingMissingDefaults()
    {
        Directory.CreateDirectory(_tempDir);
        string optionsPath = Path.Combine(_tempDir, "options.txt");
        File.WriteAllText(
            optionsPath,
            "lang:en_us\nkey_key.ultirpg.skill_1:key.mouse.4\n",
            new UTF8Encoding(false));

        var service = new GameOptionsService();
        var enforced = new Dictionary<string, string>
        {
            ["lang"] = "ko_kr",
            ["guiScale"] = "4"
        };
        var defaults = new Dictionary<string, string>
        {
            ["key_key.ultirpg.skill_1"] = "key.keyboard.r",
            ["key_key.ultirpg.skill_2"] = "key.keyboard.z"
        };

        await service.ApplyOptionsAsync(_tempDir, enforced, defaults);

        string[] lines = File.ReadAllLines(optionsPath, Encoding.UTF8);
        Assert.Contains("lang:ko_kr", lines);
        Assert.Contains("guiScale:4", lines);
        Assert.Contains("key_key.ultirpg.skill_1:key.mouse.4", lines);
        Assert.DoesNotContain("key_key.ultirpg.skill_1:key.keyboard.r", lines);
        Assert.Contains("key_key.ultirpg.skill_2:key.keyboard.z", lines);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}
