using System.IO;
using UltiRpgInstaller.Services;
using Xunit;

namespace UltiRpgInstaller.Tests;

public sealed class ServersDatServiceTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(
        Path.GetTempPath(),
        "ultirpg-servers-test-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task EnsureServerEntryAsync_CreatesAndDeduplicatesWhilePreservingExistingTags()
    {
        Directory.CreateDirectory(_tempDir);
        string serversDatPath = Path.Combine(_tempDir, "servers.dat");

        // Pre-populate with an existing server carrying extra NBT fields
        var existingRoot = new NbtCompoundTag();
        var existingList = new NbtListTag(NbtTagType.Compound);
        var existingServer = new NbtCompoundTag();
        existingServer.Set("name", new NbtScalarTag<string>(NbtTagType.String, "Hypixel"));
        existingServer.Set("ip", new NbtScalarTag<string>(NbtTagType.String, "mc.hypixel.net"));
        existingServer.Set("acceptTextures", new NbtScalarTag<sbyte>(NbtTagType.Byte, 1));
        existingList.Items.Add(existingServer);
        existingRoot.Set("servers", existingList);
        await File.WriteAllBytesAsync(serversDatPath, NbtDocument.WriteUncompressed(string.Empty, existingRoot));

        var service = new ServersDatService();

        bool added = await service.EnsureServerEntryAsync(_tempDir, "얼티메이트 RPG", "play.ultirpg.kr");
        Assert.True(added);
        Assert.NotEmpty(Directory.GetFiles(_tempDir, "servers.dat.bak.*"));

        // Second call with different casing should not duplicate
        bool addedAgain = await service.EnsureServerEntryAsync(_tempDir, "얼티메이트 RPG", "PLAY.ULTIRPG.KR");
        Assert.False(addedAgain);

        (_, NbtCompoundTag readRoot) = NbtDocument.ReadUncompressed(await File.ReadAllBytesAsync(serversDatPath));
        NbtListTag servers = readRoot.GetList("servers")!;
        Assert.Equal(2, servers.Items.Count);

        var first = (NbtCompoundTag)servers.Items[0];
        Assert.Equal("mc.hypixel.net", first.GetString("ip"));
        NbtScalarTag<sbyte> acceptTextures = first.Entries
            .Where(e => e.Key == "acceptTextures")
            .Select(e => (NbtScalarTag<sbyte>)e.Value)
            .Single();
        Assert.Equal((sbyte)1, acceptTextures.Value);

        var second = (NbtCompoundTag)servers.Items[1];
        Assert.Equal("얼티메이트 RPG", second.GetString("name"));
        Assert.Equal("play.ultirpg.kr", second.GetString("ip"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}
