using System.IO;
using System.Net.Http;
using UltiRpgInstaller.Constants;
using UltiRpgInstaller.Models;

namespace UltiRpgInstaller.Services;

public sealed class ModInstallerService
{
    private readonly HttpClient _httpClient;

    public ModInstallerService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task InstallAsync(
        string gameDirectory,
        IReadOnlyList<ModEntry> selectedMods,
        IReadOnlyList<ModEntry> deselectedMods,
        IReadOnlyList<ExtraFileEntry> extraFiles,
        IProgress<InstallProgress>? progress = null,
        IProgress<string>? log = null,
        Action<string, string>? modStatusCallback = null,
        CancellationToken ct = default)
    {
        string modsDir = Path.Combine(gameDirectory, "mods");
        Directory.CreateDirectory(modsDir);

        // Remove manifest-known mods that the user explicitly unchecked.
        foreach (ModEntry deselected in deselectedMods)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(deselected.Filename))
            {
                continue;
            }

            string deselectedPath = Path.Combine(modsDir, deselected.Filename);
            if (File.Exists(deselectedPath))
            {
                File.Delete(deselectedPath);
                log?.Report($"선택 해제된 모드 제거: {deselected.Filename}");
            }

            modStatusCallback?.Invoke(deselected.Id, "제외됨");
        }

        int totalItems = selectedMods.Count + extraFiles.Count;
        int completedItems = 0;

        foreach (ModEntry mod in selectedMods)
        {
            ct.ThrowIfCancellationRequested();
            string destPath = Path.Combine(modsDir, mod.Filename);
            modStatusCallback?.Invoke(mod.Id, "확인 중...");

            if (await HashVerifier.VerifyFileAsync(destPath, mod.Sha256, mod.Sha512, ct).ConfigureAwait(false))
            {
                log?.Report($"[유지] {mod.Name} ({mod.Filename}) - 무결성 확인 완료");
                modStatusCallback?.Invoke(mod.Id, "최신");
                completedItems++;
                progress?.Report(new InstallProgress
                {
                    CompletedItems = completedItems,
                    TotalItems = totalItems,
                    CurrentItemName = mod.Name,
                    StatusText = $"{mod.Name} 확인 완료 (이미 설치됨)",
                    ItemPercent = 0
                });
                continue;
            }

            modStatusCallback?.Invoke(mod.Id, "다운로드 중");
            log?.Report($"[다운로드] {mod.Name} {mod.Version} -> {mod.Filename}");

            await DownloadAndVerifyAsync(
                mod.Url,
                destPath,
                mod.Size,
                mod.Sha256,
                mod.Sha512,
                mod.Name,
                completedItems,
                totalItems,
                progress,
                ct).ConfigureAwait(false);

            modStatusCallback?.Invoke(mod.Id, "설치 완료");
            completedItems++;
            progress?.Report(new InstallProgress
            {
                CompletedItems = completedItems,
                TotalItems = totalItems,
                CurrentItemName = mod.Name,
                StatusText = $"{mod.Name} 설치 완료",
                ItemPercent = 0
            });
        }

        foreach (ExtraFileEntry extra in extraFiles)
        {
            ct.ThrowIfCancellationRequested();
            string targetDir = Path.Combine(gameDirectory, extra.TargetDir);
            Directory.CreateDirectory(targetDir);
            string destPath = Path.Combine(targetDir, extra.Filename);

            if (!extra.Overwrite && File.Exists(destPath))
            {
                log?.Report($"[유지] {extra.Name} ({extra.Filename}) - 기존 사용자 파일 보존");
                completedItems++;
                continue;
            }

            if (await HashVerifier.VerifyFileAsync(destPath, extra.Sha256, extra.Sha512, ct).ConfigureAwait(false))
            {
                log?.Report($"[유지] {extra.Name} ({extra.Filename}) - 무결성 확인 완료");
                completedItems++;
                continue;
            }

            log?.Report($"[다운로드] {extra.Name} -> {extra.TargetDir}/{extra.Filename}");
            await DownloadAndVerifyAsync(
                extra.Url,
                destPath,
                extra.Size,
                extra.Sha256,
                extra.Sha512,
                extra.Name,
                completedItems,
                totalItems,
                progress,
                ct).ConfigureAwait(false);

            completedItems++;
        }
    }

    private async Task DownloadAndVerifyAsync(
        string url,
        string destinationPath,
        long expectedSize,
        string? expectedSha256,
        string? expectedSha512,
        string displayName,
        int completedItems,
        int totalItems,
        IProgress<InstallProgress>? progress,
        CancellationToken ct)
    {
        string tempPath = destinationPath + ".downloading";

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.TryAddWithoutValidation("User-Agent", AppConstants.UserAgent);

            using HttpResponseMessage response = await _httpClient
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct)
                .ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            long totalBytes = response.Content.Headers.ContentLength ?? expectedSize;
            await using (var remoteStream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false))
            await using (var fileStream = new FileStream(
                tempPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true))
            {
                byte[] buffer = new byte[81920];
                long receivedBytes = 0;
                int bytesRead;

                while ((bytesRead = await remoteStream.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
                {
                    await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), ct).ConfigureAwait(false);
                    receivedBytes += bytesRead;

                    double itemPct = totalBytes > 0
                        ? Math.Min(100.0, (double)receivedBytes / totalBytes * 100.0)
                        : 0.0;

                    progress?.Report(new InstallProgress
                    {
                        CompletedItems = completedItems,
                        TotalItems = totalItems,
                        CurrentItemName = displayName,
                        StatusText = $"{displayName} 다운로드 중 ({itemPct:F0}%)",
                        ItemPercent = itemPct
                    });
                }
            }

            bool valid = await HashVerifier.VerifyFileAsync(tempPath, expectedSha256, expectedSha512, ct)
                .ConfigureAwait(false);

            if (!valid)
            {
                throw new InvalidDataException($"'{displayName}' 파일의 해시 검증에 실패했습니다.");
            }

            File.Move(tempPath, destinationPath, overwrite: true);
        }
        catch
        {
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch
                {
                    // Best-effort cleanup
                }
            }

            throw;
        }
    }
}
