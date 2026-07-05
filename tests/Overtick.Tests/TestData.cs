using Overtick.Models;

namespace Overtick.Tests;

/// <summary>
/// Shared fakes for Spectre.Console rendering tests. The fake system info deliberately
/// includes literal brackets in GPU/OS strings to exercise markup escaping in ScanReport.
/// </summary>
internal static class TestData
{
    public static SystemInfo FakeSystemInfo() => new()
    {
        OsVersion = "Microsoft Windows 11 Pro [Test]",
        OsBuild = 22631,
        IsWindows11 = true,
        TotalRamGb = 16,
        IsLaptop = false,
        OnBattery = false,
        GpuName = "NVIDIA GeForce RTX [4070]",
        GpuVendor = "NVIDIA",
        VbsEnabled = false,
        HvciEnabled = false,
        HypervisorPresent = false,
        WslInstalled = false,
        DockerRunning = false,
        IsHddSystemDrive = false,
        ActivePowerPlan = "High Performance [Test]",
        GameModeEnabled = true,
        HagsEnabled = true
    };
}

/// <summary>
/// Minimal ITweak double used by DetailPanel/preview tests. Avoids invoking real
/// powercfg/bcdedit commands that the concrete tweak implementations would call.
/// </summary>
internal sealed class StubTweak : ITweak
{
    public StubTweak(string id, bool requiresReboot = false)
    {
        Id = id;
        RequiresReboot = requiresReboot;
    }

    public string Id { get; }
    public bool RequiresReboot { get; }
    public Task<TweakStatus> GetStatusAsync() => Task.FromResult(TweakStatus.NotApplied);
    public Task<TweakPreview> PreviewAsync() => Task.FromResult(new TweakPreview { TweakId = Id });
    public Task<TweakResult> ApplyAsync(IProgress<string>? log = null) => Task.FromResult(TweakResult.Ok(Id));
    public Task<TweakResult> RevertAsync() => Task.FromResult(TweakResult.Ok(Id));
}
