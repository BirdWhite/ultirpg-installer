using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using UltiRpgInstaller.Constants;

namespace UltiRpgInstaller.Services;

public sealed class FabricInstallerService
{
    private readonly HttpClient _httpClient;

    public FabricInstallerService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> EnsureFabricInstalledAsync(
        string minecraftDirectory,
        string minecraftVersion,
        string fabricLoaderVersion,
        IProgress<string>? log = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(fabricLoaderVersion))
        {
            throw new InvalidOperationException("매니페스트에 Fabric Loader 버전이 지정되어 있지 않습니다.");
        }

        string profileUrl =
            $"{AppConstants.FabricMetaBaseUrl}/versions/loader/{Uri.EscapeDataString(minecraftVersion)}/{Uri.EscapeDataString(fabricLoaderVersion)}/profile/json";

        log?.Report($"Fabric {minecraftVersion} (Loader {fabricLoaderVersion}) 메타데이터 조회 중...");

        using var request = new HttpRequestMessage(HttpMethod.Get, profileUrl);
        request.Headers.TryAddWithoutValidation("User-Agent", AppConstants.UserAgent);

        using HttpResponseMessage response = await _httpClient.SendAsync(request, ct).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        string profileJson = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        using JsonDocument doc = JsonDocument.Parse(profileJson);

        if (!doc.RootElement.TryGetProperty("id", out JsonElement idElement) ||
            string.IsNullOrWhiteSpace(idElement.GetString()))
        {
            throw new InvalidDataException("Fabric Meta API 응답에 버전 'id'가 없습니다.");
        }

        string versionId = idElement.GetString()!;
        string versionDir = Path.Combine(minecraftDirectory, "versions", versionId);
        Directory.CreateDirectory(versionDir);

        string jsonPath = Path.Combine(versionDir, $"{versionId}.json");
        await FileCompat.WriteAllTextAsync(jsonPath, profileJson, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), ct)
            .ConfigureAwait(false);

        string dummyJarPath = Path.Combine(versionDir, $"{versionId}.jar");
        EnsureDummyJarExists(dummyJarPath);

        log?.Report($"Fabric 버전 설치 완료: {versionId}");
        return versionId;
    }

    private static void EnsureDummyJarExists(string jarPath)
    {
        if (File.Exists(jarPath) && new FileInfo(jarPath).Length > 0)
        {
            return;
        }

        string tempPath = jarPath + ".tmp";
        using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
        using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            ZipArchiveEntry entry = zip.CreateEntry("META-INF/MANIFEST.MF", CompressionLevel.Optimal);
            using var writer = new StreamWriter(entry.Open(), Encoding.ASCII);
            writer.Write("Manifest-Version: 1.0\r\nCreated-By: UltiRpgInstaller\r\n");
        }

        FileCompat.MoveOverwrite(tempPath, jarPath);
    }
}
