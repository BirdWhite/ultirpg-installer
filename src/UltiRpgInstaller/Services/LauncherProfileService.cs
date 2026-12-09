using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using UltiRpgInstaller.Models;

namespace UltiRpgInstaller.Services;

public sealed class LauncherProfileService
{
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true
    };

    public async Task<string> UpsertProfileAsync(
        string minecraftDirectory,
        ProfileConfig profileConfig,
        string fabricVersionId,
        int ramGb,
        IProgress<string>? log = null,
        CancellationToken ct = default)
    {
        Directory.CreateDirectory(minecraftDirectory);

        string gameDir = Path.Combine(minecraftDirectory, profileConfig.GameDirName);
        Directory.CreateDirectory(gameDir);

        string profilesPath = Path.Combine(minecraftDirectory, "launcher_profiles.json");
        JsonObject root;

        if (File.Exists(profilesPath))
        {
            string backupName = $"launcher_profiles.json.bak.{DateTime.Now:yyyyMMdd_HHmmss}";
            string backupPath = Path.Combine(minecraftDirectory, backupName);
            File.Copy(profilesPath, backupPath, overwrite: true);
            log?.Report($"기존 launcher_profiles.json 백업 완료: {backupName}");

            string existingJson = await FileCompat.ReadAllTextAsync(profilesPath, ct).ConfigureAwait(false);
            root = JsonNode.Parse(existingJson) as JsonObject
                   ?? throw new InvalidDataException("기존 launcher_profiles.json 형식이 올바른 JSON 객체가 아닙니다.");
        }
        else
        {
            root = new JsonObject
            {
                ["profiles"] = new JsonObject(),
                ["version"] = 3
            };
        }

        if (root["profiles"] is not JsonObject profilesNode)
        {
            profilesNode = new JsonObject();
            root["profiles"] = profilesNode;
        }

        string profileKey = FindExistingProfileKey(profilesNode, profileConfig, gameDir) ?? profileConfig.Id;
        JsonObject profileEntry = profilesNode[profileKey] as JsonObject ?? new JsonObject();

        string nowIso = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
        if (profileEntry["created"] is null)
        {
            profileEntry["created"] = nowIso;
        }

        profileEntry["name"] = profileConfig.Name;
        profileEntry["type"] = "custom";
        profileEntry["icon"] = profileEntry["icon"]?.GetValue<string>() ?? "Furnace";
        profileEntry["lastUsed"] = nowIso;
        profileEntry["lastVersionId"] = fabricVersionId;
        profileEntry["gameDir"] = gameDir;
        profileEntry["javaArgs"] =
            $"-Xmx{ramGb}G -XX:+UnlockExperimentalVMOptions -XX:+UseG1GC -XX:G1NewSizePercent=20 -XX:G1ReservePercent=20 -XX:MaxGCPauseMillis=50 -XX:G1HeapRegionSize=32M";

        // Intentionally never set javaDir so the official launcher uses its bundled Java runtime.
        profilesNode[profileKey] = profileEntry;

        string outputJson = root.ToJsonString(WriteOptions);
        string tempPath = profilesPath + ".tmp";
        await FileCompat.WriteAllTextAsync(
            tempPath,
            outputJson + Environment.NewLine,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            ct).ConfigureAwait(false);

        FileCompat.MoveOverwrite(tempPath, profilesPath);
        log?.Report($"런처 프로필 저장 완료: '{profileConfig.Name}' (gameDir: {gameDir}, RAM: {ramGb}G)");

        return gameDir;
    }

    private static string? FindExistingProfileKey(
        JsonObject profilesNode,
        ProfileConfig config,
        string targetGameDir)
    {
        if (profilesNode.ContainsKey(config.Id))
        {
            return config.Id;
        }

        foreach (KeyValuePair<string, JsonNode?> kvp in profilesNode)
        {
            if (kvp.Value is not JsonObject obj)
            {
                continue;
            }

            string? existingGameDir = obj["gameDir"]?.GetValue<string>();
            if (!string.IsNullOrWhiteSpace(existingGameDir) &&
                string.Equals(
                    Path.GetFullPath(existingGameDir),
                    Path.GetFullPath(targetGameDir),
                    StringComparison.OrdinalIgnoreCase))
            {
                return kvp.Key;
            }

            string? existingName = obj["name"]?.GetValue<string>();
            if (string.Equals(existingName, config.Name, StringComparison.Ordinal))
            {
                return kvp.Key;
            }
        }

        return null;
    }
}
