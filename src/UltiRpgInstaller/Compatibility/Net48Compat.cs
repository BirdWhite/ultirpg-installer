using System.IO;
using System.Text;

namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
}

namespace UltiRpgInstaller.Services
{
    internal static class FileCompat
    {
        public static async Task<string> ReadAllTextAsync(string path, CancellationToken ct = default)
        {
            using var reader = new StreamReader(path, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            ct.ThrowIfCancellationRequested();
            return await reader.ReadToEndAsync().ConfigureAwait(false);
        }

        public static async Task WriteAllTextAsync(
            string path,
            string contents,
            Encoding encoding,
            CancellationToken ct = default)
        {
            using var fs = new FileStream(
                path,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                useAsync: true);
            using var writer = new StreamWriter(fs, encoding);
            ct.ThrowIfCancellationRequested();
            await writer.WriteAsync(contents).ConfigureAwait(false);
            await writer.FlushAsync().ConfigureAwait(false);
        }

        public static void MoveOverwrite(string sourcePath, string destinationPath)
        {
            if (File.Exists(destinationPath))
            {
                File.Delete(destinationPath);
            }

            File.Move(sourcePath, destinationPath);
        }

        public static string ToLowerHex(byte[] bytes)
        {
            var sb = new StringBuilder(bytes.Length * 2);
            for (int i = 0; i < bytes.Length; i++)
            {
                sb.Append(bytes[i].ToString("x2"));
            }

            return sb.ToString();
        }
    }
}
