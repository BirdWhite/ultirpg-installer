using CommunityToolkit.Mvvm.ComponentModel;

namespace UltiRpgInstaller.Models;

public sealed class InstallOptions
{
    public string MinecraftDirectory { get; init; } = string.Empty;
    public int RamGb { get; init; } = 4;
    public bool AddServerEntry { get; init; } = true;
    public IReadOnlyList<ModEntry> SelectedMods { get; init; } = [];
    public IReadOnlyList<ModEntry> DeselectedMods { get; init; } = [];
    public IReadOnlyList<ExtraFileEntry> SelectedExtraFiles { get; init; } = [];
}

public sealed record InstallProgress
{
    public int CompletedItems { get; init; }
    public int TotalItems { get; init; }
    public string CurrentItemName { get; init; } = string.Empty;
    public string StatusText { get; init; } = string.Empty;
    public double ItemPercent { get; init; }
    public double OverallPercent =>
        TotalItems <= 0 ? 0 : Math.Min(100.0, ((CompletedItems + ItemPercent / 100.0) / TotalItems) * 100.0);
}

public sealed partial class ModItemViewModel : ObservableObject
{
    public ModItemViewModel(ModEntry mod)
    {
        Mod = mod;
        isSelected = mod.IsRequired || mod.DefaultEnabled;
    }

    public ModEntry Mod { get; }
    public string Id => Mod.Id;
    public string Name => Mod.Name;
    public string Description => Mod.Description;
    public string Version => Mod.Version;
    public string Category => Mod.Category;
    public bool IsRequired => Mod.IsRequired;
    public bool CanToggle => !Mod.IsRequired;

    [ObservableProperty]
    private bool isSelected;

    [ObservableProperty]
    private string statusBadge = "대기";
}
