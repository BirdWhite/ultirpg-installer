using System.Text.Json.Serialization;

namespace UltiRpgInstaller.Models;

public sealed class ModEntry
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; set; } = "optional";

    [JsonPropertyName("defaultEnabled")]
    public bool DefaultEnabled { get; set; }

    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;

    [JsonPropertyName("filename")]
    public string Filename { get; set; } = string.Empty;

    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;

    [JsonPropertyName("size")]
    public long Size { get; set; }

    [JsonPropertyName("sha256")]
    public string Sha256 { get; set; } = string.Empty;

    [JsonPropertyName("sha512")]
    public string? Sha512 { get; set; }

    [JsonIgnore]
    public bool IsRequired => string.Equals(Category, "required", StringComparison.OrdinalIgnoreCase);

    [JsonIgnore]
    public bool IsOptimization => string.Equals(Category, "optimization", StringComparison.OrdinalIgnoreCase);
}
