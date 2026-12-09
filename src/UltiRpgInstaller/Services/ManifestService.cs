using System.IO;
using System.Net.Http;
using System.Text.Json;
using UltiRpgInstaller.Constants;
using UltiRpgInstaller.Models;

namespace UltiRpgInstaller.Services;

public sealed record ManifestLoadResult(
    ModManifest Manifest,
    string SourceLabel,
    bool IsLocalFallback,
    string? WarningMessage);

public sealed class ManifestService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;

    public ManifestService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ManifestLoadResult> LoadManifestAsync(
        string? explicitSource = null,
        CancellationToken ct = default)
    {
        string? overrideSource = !string.IsNullOrWhiteSpace(explicitSource)
            ? explicitSource.Trim()
            : Environment.GetEnvironmentVariable(AppConstants.ManifestPathEnvVar)?.Trim();

        if (!string.IsNullOrWhiteSpace(overrideSource))
        {
            ModManifest manifest = await LoadFromExplicitSourceAsync(overrideSource, ct).ConfigureAwait(false);
            ValidateManifest(manifest);
            return new ManifestLoadResult(manifest, $"지정 경로 ({overrideSource})", IsLocalFallback: true, WarningMessage: null);
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, AppConstants.DefaultManifestUrl);
            request.Headers.TryAddWithoutValidation("User-Agent", AppConstants.UserAgent);
            using HttpResponseMessage response = await _httpClient.SendAsync(request, ct).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            string json = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            ModManifest manifest = ParseManifest(json);
            ValidateManifest(manifest);
            return new ManifestLoadResult(manifest, "원격 GitHub 매니페스트", IsLocalFallback: false, WarningMessage: null);
        }
        catch (Exception remoteEx) when (remoteEx is HttpRequestException or TaskCanceledException or JsonException or InvalidDataException)
        {
            string? fallbackPath = FindLocalFallbackManifestPath();
            if (fallbackPath is null)
            {
                throw new InvalidOperationException(
                    $"원격 매니페스트를 불러오지 못했고 로컬 대체 파일도 찾지 못했습니다. ({remoteEx.Message})",
                    remoteEx);
            }

            string json = await File.ReadAllTextAsync(fallbackPath, ct).ConfigureAwait(false);
            ModManifest manifest = ParseManifest(json);
            ValidateManifest(manifest);
            return new ManifestLoadResult(
                manifest,
                $"로컬 대체 파일 ({fallbackPath})",
                IsLocalFallback: true,
                WarningMessage: $"원격 매니페스트 연결에 실패해 로컬 파일을 불러왔습니다: {remoteEx.Message}");
        }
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

    private async Task<ModManifest> LoadFromExplicitSourceAsync(string source, CancellationToken ct)
    {
        if (Uri.TryCreate(source, UriKind.Absolute, out Uri? uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.TryAddWithoutValidation("User-Agent", AppConstants.UserAgent);
            using HttpResponseMessage response = await _httpClient.SendAsync(request, ct).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            string json = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            return ParseManifest(json);
        }

        if (!File.Exists(source))
        {
            throw new FileNotFoundException($"지정한 매니페스트 파일을 찾을 수 없습니다: {source}", source);
        }

        string fileJson = await File.ReadAllTextAsync(source, ct).ConfigureAwait(false);
        return ParseManifest(fileJson);
    }

    private static string? FindLocalFallbackManifestPath()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        for (int i = 0; i < 8 && dir is not null; i++)
        {
            string direct = Path.Combine(dir.FullName, "mods.json");
            if (File.Exists(direct))
            {
                return direct;
            }

            string underManifest = Path.Combine(dir.FullName, "manifest", "mods.json");
            if (File.Exists(underManifest))
            {
                return underManifest;
            }

            dir = dir.Parent;
        }

        return null;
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
