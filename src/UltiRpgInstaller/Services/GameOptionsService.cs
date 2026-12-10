using System.IO;
using System.Text;

namespace UltiRpgInstaller.Services;

public sealed class GameOptionsService
{
    public async Task ApplyOptionsAsync(
        string gameDirectory,
        IReadOnlyDictionary<string, string> enforcedOptions,
        IReadOnlyDictionary<string, string>? defaultOptions = null,
        IProgress<string>? log = null,
        CancellationToken ct = default)
    {
        if (enforcedOptions.Count == 0 && (defaultOptions is null || defaultOptions.Count == 0))
        {
            return;
        }

        Directory.CreateDirectory(gameDirectory);
        string optionsPath = Path.Combine(gameDirectory, "options.txt");

        var outputLines = new List<string>();
        var writtenKeys = new HashSet<string>(StringComparer.Ordinal);

        if (File.Exists(optionsPath))
        {
            string existingContent = await FileCompat.ReadAllTextAsync(optionsPath, ct).ConfigureAwait(false);
            existingContent = existingContent.TrimStart('\uFEFF');

            string[] lines = existingContent.Split(["\r\n", "\n"], StringSplitOptions.None);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];

                // Skip trailing empty element created by final trailing newline
                if (i == lines.Length - 1 && line.Length == 0)
                {
                    continue;
                }

                int colonIdx = line.IndexOf(':');
                if (colonIdx > 0)
                {
                    string key = line.Substring(0, colonIdx);
                    if (enforcedOptions.TryGetValue(key, out string? forcedValue))
                    {
                        outputLines.Add($"{key}:{forcedValue}");
                        writtenKeys.Add(key);
                        continue;
                    }

                    // Preserve user-customized values without letting defaultOptions overwrite them.
                    writtenKeys.Add(key);
                }

                outputLines.Add(line);
            }
        }

        foreach (KeyValuePair<string, string> kvp in enforcedOptions)
        {
            if (!writtenKeys.Contains(kvp.Key))
            {
                outputLines.Add($"{kvp.Key}:{kvp.Value}");
                writtenKeys.Add(kvp.Key);
            }
        }

        if (defaultOptions is not null)
        {
            foreach (KeyValuePair<string, string> kvp in defaultOptions)
            {
                if (!writtenKeys.Contains(kvp.Key))
                {
                    outputLines.Add($"{kvp.Key}:{kvp.Value}");
                    writtenKeys.Add(kvp.Key);
                }
            }
        }

        string finalText = string.Join("\n", outputLines) + "\n";
        string tempPath = optionsPath + ".tmp";
        await FileCompat.WriteAllTextAsync(
            tempPath,
            finalText,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            ct).ConfigureAwait(false);

        FileCompat.MoveOverwrite(tempPath, optionsPath);

        log?.Report(defaultOptions is { Count: > 0 }
            ? "기본 게임 설정 및 조작키 프리셋 적용 완료 (한국어 · GUI 크기 4)"
            : "기본 게임 설정 적용 완료 (한국어 · GUI 크기 4)");
    }
}
