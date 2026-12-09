using System.IO;

namespace UltiRpgInstaller.Services;

public sealed class ServersDatService
{
    public async Task<bool> EnsureServerEntryAsync(
        string gameDirectory,
        string serverName,
        string serverAddress,
        IProgress<string>? log = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(serverAddress))
        {
            log?.Report("매니페스트의 서버 주소가 비어 있어 servers.dat 등록을 건너뜁니다.");
            return false;
        }

        string normalizedAddress = serverAddress.Trim();
        string normalizedName = string.IsNullOrWhiteSpace(serverName) ? "얼티메이트 RPG" : serverName.Trim();

        Directory.CreateDirectory(gameDirectory);
        string serversDatPath = Path.Combine(gameDirectory, "servers.dat");

        string rootName = string.Empty;
        NbtCompoundTag root;

        if (File.Exists(serversDatPath))
        {
            byte[] existingBytes = await FileCompat.ReadAllBytesAsync(serversDatPath, ct).ConfigureAwait(false);
            (rootName, root) = NbtDocument.ReadUncompressed(existingBytes);
        }
        else
        {
            root = new NbtCompoundTag();
        }

        NbtListTag? serversList = root.GetList("servers");
        if (serversList is null)
        {
            serversList = new NbtListTag(NbtTagType.Compound);
            root.Set("servers", serversList);
        }

        foreach (NbtTag item in serversList.Items)
        {
            if (item is NbtCompoundTag entry)
            {
                string? existingIp = entry.GetString("ip")?.Trim();
                if (string.Equals(existingIp, normalizedAddress, StringComparison.OrdinalIgnoreCase))
                {
                    log?.Report($"servers.dat에 '{normalizedAddress}' 서버가 이미 등록되어 있습니다.");
                    return false;
                }
            }
        }

        if (File.Exists(serversDatPath))
        {
            string backupName = $"servers.dat.bak.{DateTime.Now:yyyyMMdd_HHmmss}";
            File.Copy(serversDatPath, Path.Combine(gameDirectory, backupName), overwrite: true);
            log?.Report($"기존 servers.dat 백업 완료: {backupName}");
        }

        var newServer = new NbtCompoundTag();
        newServer.Set("name", new NbtScalarTag<string>(NbtTagType.String, normalizedName));
        newServer.Set("ip", new NbtScalarTag<string>(NbtTagType.String, normalizedAddress));
        serversList.Items.Add(newServer);

        byte[] outputBytes = NbtDocument.WriteUncompressed(rootName, root);
        string tempPath = serversDatPath + ".tmp";
        await FileCompat.WriteAllBytesAsync(tempPath, outputBytes, ct).ConfigureAwait(false);
        FileCompat.MoveOverwrite(tempPath, serversDatPath);

        log?.Report($"servers.dat에 '{normalizedName}' ({normalizedAddress}) 서버를 추가했습니다.");
        return true;
    }
}
