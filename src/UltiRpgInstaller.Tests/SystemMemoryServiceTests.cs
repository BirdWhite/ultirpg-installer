using UltiRpgInstaller.Services;
using Xunit;

namespace UltiRpgInstaller.Tests;

public sealed class SystemMemoryServiceTests
{
    [Fact]
    public void BuildRamOptions_ExcludesSystemMaxAndMarksOnly8GbRecommended()
    {
        IReadOnlyList<RamOption> options32 = SystemMemoryService.BuildRamOptions(32.0);
        Assert.Equal([4, 6, 8, 12, 16, 20, 24, 28], options32.Select(o => o.Gigabytes).ToArray());
        Assert.Equal("8 GB (권장)", options32.Single(o => o.Gigabytes == 8).Label);
        Assert.DoesNotContain(options32, o => o.Gigabytes != 8 && o.Label.Contains("권장"));
        Assert.Equal("28 GB", options32.Single(o => o.Gigabytes == 28).Label);
    }

    [Theory]
    [InlineData(31.8, new[] { 4, 6, 8, 12, 16, 20, 24, 28 })]
    [InlineData(16.0, new[] { 4, 6, 8, 12 })]
    [InlineData(64.0, new[] { 4, 6, 8, 12, 16, 20, 24, 28, 32 })]
    [InlineData(8.0, new[] { 4, 6 })]
    [InlineData(4.0, new[] { 4 })]
    public void BuildRamOptions_AdaptsToInstalledSystemRam(double systemGiB, int[] expectedValues)
    {
        IReadOnlyList<RamOption> options = SystemMemoryService.BuildRamOptions(systemGiB);
        Assert.Equal(expectedValues, options.Select(o => o.Gigabytes).ToArray());
    }

    [Theory]
    [InlineData(32.0, 8, 8)]
    [InlineData(16.0, 8, 8)]
    [InlineData(12.0, 8, 8)]
    [InlineData(10.0, 8, 6)]
    [InlineData(8.0, 8, 4)]
    [InlineData(7.8, 8, 4)]
    [InlineData(4.0, 8, 4)]
    public void SelectDefaultRamGb_ChoosesSafeHeapForSystemMemory(
        double systemGiB,
        int preferredRamGb,
        int expectedDefaultGb)
    {
        IReadOnlyList<RamOption> options = SystemMemoryService.BuildRamOptions(systemGiB);
        int actual = SystemMemoryService.SelectDefaultRamGb(options, systemGiB, preferredRamGb);
        Assert.Equal(expectedDefaultGb, actual);
    }
}
