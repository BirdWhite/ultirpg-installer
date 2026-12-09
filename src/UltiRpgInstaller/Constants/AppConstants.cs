namespace UltiRpgInstaller.Constants;

public static class AppConstants
{
    public const string RepoOwner = "BirdWhite";
    public const string RepoName = "ultirpg-installer";
    public const string DefaultManifestUrl =
        $"https://raw.githubusercontent.com/{RepoOwner}/{RepoName}/main/manifest/mods.json";
    public const string UserAgent =
        $"{RepoOwner}/{RepoName}/1.0.0 (https://github.com/{RepoOwner}/{RepoName})";
    public const string ManifestPathEnvVar = "ULTIRPG_MANIFEST_PATH";
    public const string FabricMetaBaseUrl = "https://meta.fabricmc.net/v2";
}
