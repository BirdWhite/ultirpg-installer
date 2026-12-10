using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UltiRpgInstaller.Models;
using UltiRpgInstaller.Services;

namespace UltiRpgInstaller.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly HttpClient _httpClient;
    private readonly ManifestService _manifestService;
    private readonly MinecraftPathService _pathService;
    private readonly FabricInstallerService _fabricService;
    private readonly LauncherProfileService _profileService;
    private readonly ModInstallerService _modService;
    private readonly GameOptionsService _gameOptionsService;
    private readonly string? _explicitManifestSource;
    private readonly double _totalRamGiB;

    private ModManifest? _manifest;
    private CancellationTokenSource? _installCts;

    public MainViewModel(string? explicitManifestSource = null)
    {
        _explicitManifestSource = explicitManifestSource;

        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(10)
        };
        _manifestService = new ManifestService();
        _pathService = new MinecraftPathService();
        _fabricService = new FabricInstallerService(_httpClient);
        _profileService = new LauncherProfileService();
        _modService = new ModInstallerService(_httpClient);
        _gameOptionsService = new GameOptionsService();

        _totalRamGiB = SystemMemoryService.GetTotalPhysicalMemoryGiB();
        RamOptions = SystemMemoryService.BuildRamOptions(_totalRamGiB);
        SystemMemorySummary = $"내 메모리 {Math.Round(_totalRamGiB):F0} GB";
        selectedRamOption = SystemMemoryService.SelectDefaultRamOption(
            RamOptions,
            _totalRamGiB,
            SystemMemoryService.RecommendedRamGb);

        minecraftDirectory = _pathService.GetDefaultMinecraftPath();
        ValidateDirectory();
        CheckLauncher();
    }

    public ObservableCollection<ModItemViewModel> RequiredMods { get; } = [];
    public ObservableCollection<ModItemViewModel> OptimizationMods { get; } = [];
    public ObservableCollection<ModItemViewModel> OptionalMods { get; } = [];
    public ObservableCollection<string> LogEntries { get; } = [];
    public IReadOnlyList<RamOption> RamOptions { get; }
    public string SystemMemorySummary { get; }

    [ObservableProperty]
    private string minecraftVersionBadge = "1.21.1";

    [ObservableProperty]
    private string? manifestErrorMessage;

    [ObservableProperty]
    private string minecraftDirectory;

    [ObservableProperty]
    private string pathStatusMessage = string.Empty;

    [ObservableProperty]
    private string? pathErrorMessage;

    [ObservableProperty]
    private bool isPathValid = true;

    [ObservableProperty]
    private bool isLauncherRunning;

    [ObservableProperty]
    private RamOption selectedRamOption;

    public int SelectedRamGb => SelectedRamOption.Gigabytes;

    [ObservableProperty]
    private bool isManifestLoading = true;

    [ObservableProperty]
    private bool isInstalling;

    [ObservableProperty]
    private bool isInstallCompleted;

    [ObservableProperty]
    private double overallProgress;

    [ObservableProperty]
    private string progressStatusText = "준비 완료";

    [ObservableProperty]
    private string logText = string.Empty;

    public bool CanStartInstall => !IsManifestLoading && !IsInstalling && IsPathValid && _manifest is not null;

    partial void OnMinecraftDirectoryChanged(string value)
    {
        ValidateDirectory();
    }

    partial void OnIsManifestLoadingChanged(bool value) => OnPropertyChanged(nameof(CanStartInstall));
    partial void OnIsInstallingChanged(bool value) => OnPropertyChanged(nameof(CanStartInstall));
    partial void OnIsPathValidChanged(bool value) => OnPropertyChanged(nameof(CanStartInstall));

    public async Task InitializeAsync()
    {
        IsManifestLoading = true;
        ManifestErrorMessage = null;

        try
        {
            ModManifest manifest = await _manifestService.LoadManifestAsync(_explicitManifestSource);
            _manifest = manifest;

            MinecraftVersionBadge = _manifest.MinecraftVersion;

            SelectedRamOption = SystemMemoryService.SelectDefaultRamOption(
                RamOptions,
                _totalRamGiB,
                _manifest.Profile.DefaultRamGb);

            if (_totalRamGiB <= 9.0)
            {
                AppendLog($"내 메모리({Math.Round(_totalRamGiB):F0} GB)에 맞춰 할당 메모리를 {SelectedRamGb} GB로 자동 설정했습니다.");
            }

            RequiredMods.Clear();
            OptimizationMods.Clear();
            OptionalMods.Clear();

            foreach (ModEntry mod in _manifest.Mods)
            {
                var vm = new ModItemViewModel(mod);
                if (mod.IsRequired)
                {
                    RequiredMods.Add(vm);
                }
                else if (mod.IsOptimization)
                {
                    OptimizationMods.Add(vm);
                }
                else
                {
                    OptionalMods.Add(vm);
                }
            }

            AppendLog($"준비 완료 (모드 {_manifest.Mods.Count}개)");
            ProgressStatusText = "준비 완료";
        }
        catch (Exception ex)
        {
            ManifestErrorMessage = $"설치 구성을 불러오지 못했습니다: {ex.Message}";
            ProgressStatusText = "설치 구성 로드 실패";
            AppendLog($"[오류] {ex.Message}");
        }
        finally
        {
            IsManifestLoading = false;
            OnPropertyChanged(nameof(CanStartInstall));
        }
    }

    [RelayCommand]
    private void BrowseMinecraftPath()
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = ".minecraft 폴더 선택",
            SelectedPath = Directory.Exists(MinecraftDirectory)
                ? MinecraftDirectory
                : Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            ShowNewFolderButton = true
        };

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK &&
            !string.IsNullOrWhiteSpace(dialog.SelectedPath))
        {
            MinecraftDirectory = dialog.SelectedPath;
        }
    }

    [RelayCommand]
    private void CheckLauncher()
    {
        IsLauncherRunning = _pathService.IsLauncherRunning();
        if (IsLauncherRunning)
        {
            AppendLog("[주의] 공식 마인크래프트 런처가 실행 중입니다. 설치 전 종료해 주세요.");
        }
    }

    [RelayCommand]
    private async Task InstallAsync()
    {
        if (_manifest is null || IsInstalling)
        {
            return;
        }

        ValidateDirectory();
        if (!IsPathValid)
        {
            ProgressStatusText = "유효한 마인크래프트 경로를 선택해 주세요.";
            return;
        }

        CheckLauncher();
        if (IsLauncherRunning)
        {
            ProgressStatusText = "마인크래프트 런처를 먼저 종료한 뒤 다시 시도해 주세요.";
            return;
        }

        IsInstalling = true;
        IsInstallCompleted = false;
        OverallProgress = 0;
        _installCts = new CancellationTokenSource();

        var logProgress = new Progress<string>(AppendLog);
        var syncProgress = new Progress<InstallProgress>(p =>
        {
            OverallProgress = p.OverallPercent;
            ProgressStatusText = p.StatusText;
        });

        try
        {
            CancellationToken ct = _installCts.Token;

            ProgressStatusText = "Fabric 준비 중...";
            string fabricVersionId = await _fabricService.EnsureFabricInstalledAsync(
                MinecraftDirectory,
                _manifest.MinecraftVersion,
                _manifest.FabricLoaderVersion,
                logProgress,
                ct);

            ProgressStatusText = "프로필 설정 중...";
            string gameDir = await _profileService.UpsertProfileAsync(
                MinecraftDirectory,
                _manifest.Profile,
                fabricVersionId,
                SelectedRamGb,
                logProgress,
                ct);

            List<ModItemViewModel> allModItems =
                [.. RequiredMods, .. OptimizationMods, .. OptionalMods];

            List<ModEntry> selectedMods = allModItems
                .Where(m => m.IsRequired || m.IsSelected)
                .Select(m => m.Mod)
                .ToList();

            List<ModEntry> deselectedMods = allModItems
                .Where(m => !m.IsRequired && !m.IsSelected)
                .Select(m => m.Mod)
                .ToList();

            List<ExtraFileEntry> selectedExtraFiles = _manifest.Files
                .Where(f => !f.Optional || f.DefaultEnabled)
                .ToList();

            await _modService.InstallAsync(
                gameDir,
                selectedMods,
                deselectedMods,
                selectedExtraFiles,
                syncProgress,
                logProgress,
                (modId, badge) => UpdateModBadge(allModItems, modId, badge),
                ct);

            ProgressStatusText = "게임 설정 적용 중...";
            await _gameOptionsService.ApplyOptionsAsync(
                gameDir,
                _manifest.GameOptions,
                _manifest.DefaultGameOptions,
                logProgress,
                ct);

            OverallProgress = 100;
            IsInstallCompleted = true;
            ProgressStatusText = $"설치 완료! 런처에서 '{_manifest.Profile.Name}' 프로필을 실행하세요.";
            AppendLog("설치가 완료되었습니다.");
        }
        catch (OperationCanceledException)
        {
            ProgressStatusText = "설치가 취소되었습니다.";
            AppendLog("[취소] 사용자가 설치를 취소했습니다.");
        }
        catch (Exception ex)
        {
            ProgressStatusText = $"설치 중 오류 발생: {ex.Message}";
            AppendLog($"[오류] {ex.Message}");
        }
        finally
        {
            _installCts.Dispose();
            _installCts = null;
            IsInstalling = false;
        }
    }

    [RelayCommand]
    private void CancelInstall()
    {
        _installCts?.Cancel();
    }

    [RelayCommand]
    private void OpenGameDir()
    {
        if (_manifest is null)
        {
            return;
        }

        string gameDir = Path.Combine(MinecraftDirectory, _manifest.Profile.GameDirName);
        if (!Directory.Exists(gameDir))
        {
            Directory.CreateDirectory(gameDir);
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = gameDir,
            UseShellExecute = true
        });
    }

    private void ValidateDirectory()
    {
        DirectoryValidationResult validation = _pathService.ValidateMinecraftDirectory(MinecraftDirectory);
        IsPathValid = validation.IsValid;
        PathStatusMessage = validation.Message;
        PathErrorMessage = validation.IsValid ? null : validation.Message;
    }

    private void UpdateModBadge(IEnumerable<ModItemViewModel> items, string modId, string badge)
    {
        foreach (ModItemViewModel item in items)
        {
            if (string.Equals(item.Id, modId, StringComparison.Ordinal))
            {
                item.StatusBadge = badge;
                break;
            }
        }
    }

    private void AppendLog(string message)
    {
        string line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        LogEntries.Add(line);
        LogText = string.Join(Environment.NewLine, LogEntries);
    }
}
