using System.ComponentModel;
using System.Diagnostics;
using System.IO;

namespace UltiRpgInstaller.Services;

public sealed record DirectoryValidationResult(bool IsValid, bool DirectoryExists, string Message);

public sealed class MinecraftPathService
{
    private static readonly string[] LauncherProcessNames =
    [
        "Minecraft",
        "MinecraftLauncher",
        "Minecraft.Windows"
    ];

    public string GetDefaultMinecraftPath()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, ".minecraft");
    }

    public bool IsLauncherRunning()
    {
        foreach (string procName in LauncherProcessNames)
        {
            Process[] matches = [];
            try
            {
                matches = Process.GetProcessesByName(procName);
                if (matches.Length > 0)
                {
                    return true;
                }
            }
            catch (Win32Exception)
            {
                // Ignore protected system process access errors
            }
            finally
            {
                foreach (Process p in matches)
                {
                    p.Dispose();
                }
            }
        }

        return false;
    }

    public DirectoryValidationResult ValidateMinecraftDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return new DirectoryValidationResult(false, false, "마인크래프트 경로를 입력해 주세요.");
        }

        try
        {
            string fullPath = Path.GetFullPath(path.Trim());
            if (Directory.Exists(fullPath))
            {
                bool hasLauncherProfiles = File.Exists(Path.Combine(fullPath, "launcher_profiles.json"));
                string msg = hasLauncherProfiles
                    ? "공식 마인크래프트 폴더가 확인되었습니다."
                    : "폴더가 확인되었습니다. (launcher_profiles.json이 없어 새로 생성됩니다.)";
                return new DirectoryValidationResult(true, true, msg);
            }

            string? parent = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent))
            {
                return new DirectoryValidationResult(true, false, "폴더가 아직 없어 설치 시 자동으로 생성됩니다.");
            }

            return new DirectoryValidationResult(false, false, "상위 경로가 존재하지 않습니다. 올바른 경로를 선택해 주세요.");
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return new DirectoryValidationResult(false, false, $"유효하지 않은 경로입니다: {ex.Message}");
        }
    }
}
