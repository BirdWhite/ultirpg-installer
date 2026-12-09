using System.IO;
using System.Text;

namespace UltiRpgInstaller.Services;

public sealed class GameOptionsService
{
    public async Task ApplyOptionsAsync(
        string gameDirectory,
        IReadOnlyDictionary<string, string> enforcedOptions,
        IProgress<string>? log = null,
        CancellationToken ct = default)
    {
        if (enforcedOptions.Count == 0)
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

        string finalText = string.Join("\n", outputLines) + "\n";
        string tempPath = optionsPath + ".tmp";
        await FileCompat.WriteAllTextAsync(
            tempPath,
            finalText,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            ct).ConfigureAwait(false);

        FileCompat.MoveOverwrite(tempPath, optionsPath);

        string summary = string.Join(", ", enforcedOptions.Select(kvp => $"{kvp.Key}={kvp.Value}"));
        log?.Report($"게임 기본 설정 강제 적용 완료 (options.txt): {summary}");
    }
}
