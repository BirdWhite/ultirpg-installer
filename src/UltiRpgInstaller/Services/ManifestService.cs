using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;
using UltiRpgInstaller.Constants;
using UltiRpgInstaller.Models;

namespace UltiRpgInstaller.Services;

public sealed class ManifestService
{
    public const string EmbeddedManifestResourceName = "UltiRpgInstaller.manifest.mods.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<ModManifest> LoadManifestAsync(
        string? explicitFilePath = null,
        CancellationToken ct = default)
    {
        string? overridePath = !string.IsNullOrWhiteSpace(explicitFilePath)
            ? explicitFilePath!.Trim()
            : Environment.GetEnvironmentVariable(AppConstants.ManifestPathEnvVar)?.Trim();

        string json;
        if (!string.IsNullOrWhiteSpace(overridePath))
        {
            string resolvedPath = overridePath!;
            if (!File.Exists(resolvedPath))
            {
                throw new FileNotFoundException($"지정한 매니페스트 파일을 찾을 수 없습니다: {resolvedPath}", resolvedPath);
            }

            json = await FileCompat.ReadAllTextAsync(resolvedPath, ct).ConfigureAwait(false);
        }
        else
        {
            json = await ReadEmbeddedManifestAsync(ct).ConfigureAwait(false);
        }

        ModManifest manifest = ParseManifest(json);
        ValidateManifest(manifest);
        return manifest;
    }

    public static ModManifest ParseManifest(string json)
    {
        ModManifest? manifest = JsonSerializer.Deserialize<ModManifest>(json, JsonOptions);
        if (manifest is null)
        {
            throw new InvalidDataException("매니페스트 JSON을 해석할 수 없습니다.");
        }

        return manifest;
    }

    private static async Task<string> ReadEmbeddedManifestAsync(CancellationToken ct)
    {
        Assembly assembly = typeof(ManifestService).Assembly;
        using Stream stream = assembly.GetManifestResourceStream(EmbeddedManifestResourceName)
            ?? throw new InvalidOperationException(
                $"내장 매니페스트 리소스('{EmbeddedManifestResourceName}')를 찾을 수 없습니다.");

        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        ct.ThrowIfCancellationRequested();
        return await reader.ReadToEndAsync().ConfigureAwait(false);
    }

    private static void ValidateManifest(ModManifest manifest)
    {
        if (string.IsNullOrWhiteSpace(manifest.MinecraftVersion))
        {
            throw new InvalidDataException("매니페스트에 minecraftVersion이 없습니다.");
        }

        if (string.IsNullOrWhiteSpace(manifest.FabricLoaderVersion))
        {
            throw new InvalidDataException("매니페스트에 고정된 fabricLoaderVersion이 없습니다.");
        }
    }
}
