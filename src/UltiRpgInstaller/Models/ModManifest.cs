using System.Text.Json.Serialization;

namespace UltiRpgInstaller.Models;

public sealed class ModManifest
{
    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; set; } = 1;

    [JsonPropertyName("generatedAt")]
    public string? GeneratedAt { get; set; }

    [JsonPropertyName("minecraftVersion")]
    public string MinecraftVersion { get; set; } = "1.21.1";

    [JsonPropertyName("fabricLoaderVersion")]
    public string FabricLoaderVersion { get; set; } = string.Empty;

    [JsonPropertyName("profile")]
    public ProfileConfig Profile { get; set; } = new();

    [JsonPropertyName("server")]
    public ServerConfig Server { get; set; } = new();

    [JsonPropertyName("gameOptions")]
    public Dictionary<string, string> GameOptions { get; set; } = new()
    {
        ["lang"] = "ko_kr",
        ["guiScale"] = "4"
    };

    [JsonPropertyName("mods")]
    public List<ModEntry> Mods { get; set; } = [];

    [JsonPropertyName("files")]
    public List<ExtraFileEntry> Files { get; set; } = [];
}

public sealed class ProfileConfig
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "ultirpg";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "얼티메이트 RPG";

    [JsonPropertyName("gameDirName")]
    public string GameDirName { get; set; } = "UltiRPG";

    [JsonPropertyName("defaultRamGb")]
    public int DefaultRamGb { get; set; } = 8;
}

public sealed class ServerConfig
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "얼티메이트 RPG";

    [JsonPropertyName("address")]
    public string Address { get; set; } = string.Empty;
}
