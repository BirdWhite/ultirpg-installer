using System.Runtime.InteropServices;

namespace UltiRpgInstaller.Services;

public sealed record RamOption(int Gigabytes, string Label);

public static class SystemMemoryService
{
    public const int RecommendedRamGb = 8;

    private static readonly int[] CandidateRamGb = [4, 6, 8, 12, 16, 20, 24, 28, 32];

    public static double GetTotalPhysicalMemoryGiB()
    {
        var status = new MEMORYSTATUSEX
        {
            dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>()
        };

        if (GlobalMemoryStatusEx(ref status) && status.ullTotalPhys > 0)
        {
            return status.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
        }

        return 16.0;
    }

    public static IReadOnlyList<RamOption> BuildRamOptions(double totalPhysicalMemoryGiB)
    {
        List<int> allowed = CandidateRamGb
            .Where(gb => gb < totalPhysicalMemoryGiB)
            .ToList();

        if (allowed.Count == 0)
        {
            allowed.Add(CandidateRamGb[0]);
        }

        return allowed
            .Select(gb => new RamOption(
                gb,
                gb == RecommendedRamGb ? $"{gb} GB (권장)" : $"{gb} GB"))
            .ToList();
    }

    public static int SelectDefaultRamGb(
        IReadOnlyList<RamOption> options,
        double totalPhysicalMemoryGiB,
        int preferredRamGb)
    {
        // On 8 GB (or smaller) PCs, Windows + JVM native/OpenGL overhead leaves ~4 GB safe for heap.
        if (totalPhysicalMemoryGiB <= 9.0)
        {
            return options.Any(o => o.Gigabytes == 4) ? 4 : options[0].Gigabytes;
        }

        if (totalPhysicalMemoryGiB < 11.5)
        {
            if (options.Any(o => o.Gigabytes == 6))
            {
                return 6;
            }

            return options.Any(o => o.Gigabytes == 4) ? 4 : options[0].Gigabytes;
        }

        if (options.Any(o => o.Gigabytes == preferredRamGb))
        {
            return preferredRamGb;
        }

        if (options.Any(o => o.Gigabytes == RecommendedRamGb))
        {
            return RecommendedRamGb;
        }

        return options[options.Count - 1].Gigabytes;
    }

    public static RamOption SelectDefaultRamOption(
        IReadOnlyList<RamOption> options,
        double totalPhysicalMemoryGiB,
        int preferredRamGb)
    {
        int targetGb = SelectDefaultRamGb(options, totalPhysicalMemoryGiB, preferredRamGb);
        return options.FirstOrDefault(o => o.Gigabytes == targetGb) ?? options[0];
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);
}
