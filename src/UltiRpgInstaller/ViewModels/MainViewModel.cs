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
    private readonly ServersDatService _serversDatService;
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
        _serversDatService = new ServersDatService();
        _gameOptionsService = new GameOptionsService();

        _totalRamGiB = SystemMemoryService.GetTotalPhysicalMemoryGiB();
        RamOptions = SystemMemoryService.BuildRamOptions(_totalRamGiB);
        SystemMemorySummary = $"시스템 메모리: {Math.Round(_totalRamGiB):F0} GB";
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
    private string serverTitle = "얼티메이트 RPG";

    [ObservableProperty]
    private string versionSummary = "Minecraft 1.21.1 · Fabric 준비 중...";

    [ObservableProperty]
    private string? manifestErrorMessage;

    [ObservableProperty]
    private string minecraftDirectory;

    [ObservableProperty]
    private string pathStatusMessage = string.Empty;

    [ObservableProperty]
    private bool isPathValid = true;

    [ObservableProperty]
    private bool isLauncherRunning;

    [ObservableProperty]
    private RamOption selectedRamOption;

    public int SelectedRamGb => SelectedRamOption.Gigabytes;

    [ObservableProperty]
    private bool addServerEntry = true;

    [ObservableProperty]
    private string serverAddressLabel = string.Empty;

    [ObservableProperty]
    private bool isManifestLoading = true;

    [ObservableProperty]
    private bool isInstalling;

    [ObservableProperty]
    private bool isInstallCompleted;

    [ObservableProperty]
    private double overallProgress;

    [ObservableProperty]
    private double itemProgress;

    [ObservableProperty]
    private string progressStatusText = "설치 준비 완료";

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

            ServerTitle = string.IsNullOrWhiteSpace(_manifest.Profile.Name)
                ? "얼티메이트 RPG"
                : _manifest.Profile.Name;
            VersionSummary = $"Minecraft {_manifest.MinecraftVersion} · Fabric {_manifest.FabricLoaderVersion}";

            SelectedRamOption = SystemMemoryService.SelectDefaultRamOption(
                RamOptions,
                _totalRamGiB,
                _manifest.Profile.DefaultRamGb);

            if (_totalRamGiB <= 9.0)
            {
                AppendLog($"시스템 메모리({Math.Round(_totalRamGiB):F0} GB) 안정성을 위해 할당 RAM이 {SelectedRamGb} GB로 자동 설정되었습니다.");
            }

            ServerAddressLabel = string.IsNullOrWhiteSpace(_manifest.Server.Address)
                ? "(서버 주소 미설정)"
                : $"{_manifest.Server.Name} ({_manifest.Server.Address})";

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

            AppendLog($"설치 구성 준비 완료 ({_manifest.Mods.Count}개 모드)");
            ProgressStatusText = "설치 준비 완료";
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
        ItemProgress = 0;
        _installCts = new CancellationTokenSource();

        var logProgress = new Progress<string>(AppendLog);
        var syncProgress = new Progress<InstallProgress>(p =>
        {
            OverallProgress = p.OverallPercent;
            ItemProgress = p.ItemPercent;
            ProgressStatusText = p.StatusText;
        });

        try
        {
            CancellationToken ct = _installCts.Token;

            ProgressStatusText = "Fabric 로더 설치 중...";
            string fabricVersionId = await _fabricService.EnsureFabricInstalledAsync(
                MinecraftDirectory,
                _manifest.MinecraftVersion,
                _manifest.FabricLoaderVersion,
                logProgress,
                ct);

            ProgressStatusText = "전용 프로필 생성/갱신 중...";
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

            if (AddServerEntry)
            {
                ProgressStatusText = "서버 목록(servers.dat) 확인 중...";
                await _serversDatService.EnsureServerEntryAsync(
                    gameDir,
                    _manifest.Server.Name,
                    _manifest.Server.Address,
                    logProgress,
                    ct);
            }

            ProgressStatusText = "게임 기본 설정(options.txt) 적용 중...";
            await _gameOptionsService.ApplyOptionsAsync(
                gameDir,
                _manifest.GameOptions,
                logProgress,
                ct);

            OverallProgress = 100;
            ItemProgress = 100;
            IsInstallCompleted = true;
            ProgressStatusText = $"설치 완료! 공식 런처에서 '{_manifest.Profile.Name}' 프로필을 선택해 실행하세요.";
            AppendLog("=== 모든 설치 작업이 성공적으로 완료되었습니다! ===");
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
