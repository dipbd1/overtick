using Overtick.Cli;
using Overtick.Core;
using Overtick.Models;
using Spectre.Console;
using Spectre.Console.Testing;

namespace Overtick.Tests;

public class HomeDashboardTests
{
    private static TestConsole NewConsole()
    {
        var console = new TestConsole();
        console.Profile.Width = 120;
        return console;
    }

    [Fact]
    public void ShortGpuName_TruncatesLongNames()
    {
        var info = TestData.FakeSystemInfo();
        info = new SystemInfo
        {
            OsVersion = info.OsVersion,
            OsBuild = info.OsBuild,
            IsWindows11 = info.IsWindows11,
            TotalRamGb = info.TotalRamGb,
            IsLaptop = info.IsLaptop,
            OnBattery = info.OnBattery,
            GpuName = new string('X', 40),
            GpuVendor = info.GpuVendor,
            VbsEnabled = info.VbsEnabled,
            HvciEnabled = info.HvciEnabled,
            HypervisorPresent = info.HypervisorPresent,
            WslInstalled = info.WslInstalled,
            DockerRunning = info.DockerRunning,
            IsHddSystemDrive = info.IsHddSystemDrive,
            ActivePowerPlan = info.ActivePowerPlan,
            GameModeEnabled = info.GameModeEnabled,
            HagsEnabled = info.HagsEnabled
        };
        var shortName = HomeDashboard.ShortGpuName(info);
        Assert.True(shortName.Length <= 32);
        Assert.EndsWith("...", shortName);
    }

    [Fact]
    public void BuildTips_PrioritizesActionableItems()
    {
        var info = new SystemInfo
        {
            OsVersion = "Windows 11",
            OsBuild = 22631,
            IsWindows11 = true,
            TotalRamGb = 16,
            IsLaptop = true,
            OnBattery = true,
            GpuName = "GPU",
            GpuVendor = "NVIDIA",
            GameModeEnabled = false,
            HagsEnabled = false
        };
        var counts = new HomeDashboard.StatusCounts();

        var tips = HomeDashboard.BuildTips(info, counts);

        Assert.InRange(tips.Count, 1, 3);
        Assert.Contains(tips, t => t.Contains("Game Mode", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task RenderAsync_WithBracketSystemInfo_DoesNotThrow()
    {
        var defs = new DefinitionLoader().Load();
        var tweaks = TweakCatalog.CreateAll(TestData.FakeSystemInfo(), defs);
        var console = NewConsole();
        var original = AnsiConsole.Console;
        try
        {
            AnsiConsole.Console = console;
            var ex = await Record.ExceptionAsync(() =>
                HomeDashboard.RenderAsync(TestData.FakeSystemInfo(), tweaks, defs));
            Assert.Null(ex);
            Assert.Contains("[4070]", console.Output);
            Assert.Contains("System Overview", console.Output);
        }
        finally
        {
            AnsiConsole.Console = original;
        }
    }
}

public class ProfilePreviewTests
{
    private static TestConsole NewConsole()
    {
        var console = new TestConsole();
        console.Profile.Width = 120;
        return console;
    }

    [Fact]
    public void Summarize_CountsAppliedToApplyAndSkip()
    {
        var rows = new List<ProfilePreview.ProfileRow>
        {
            new(new StubTweak("a"), new TweakDefinition { Id = "a", Name = "A", Category = "Gaming" }, TweakStatus.Applied, new TweakPreview { TweakId = "a" }),
            new(new StubTweak("b"), new TweakDefinition { Id = "b", Name = "B", Category = "Gaming" }, TweakStatus.NotApplied, new TweakPreview { TweakId = "b" }),
            new(new StubTweak("c"), new TweakDefinition { Id = "c", Name = "C", Category = "Gaming" }, TweakStatus.NotApplied, new TweakPreview { TweakId = "c", WouldSkip = true, SkipReason = "blocked" }),
            new(new StubTweak("d"), new TweakDefinition { Id = "d", Name = "D", Category = "Gaming" }, TweakStatus.Blocked, new TweakPreview { TweakId = "d" })
        };

        var summary = ProfilePreview.Summarize(rows);

        Assert.Equal(1, summary.AlreadyApplied);
        Assert.Equal(1, summary.ToApply);
        Assert.Equal(2, summary.WouldSkipOrBlocked);
    }

    [Fact]
    public async Task RenderAsync_WithBracketNames_DoesNotThrow()
    {
        var def = new TweakDefinition
        {
            Id = "tricky",
            Name = "Tricky [NIC] Tweak",
            Category = "Network",
            Risk = RiskLevel.Safe
        };
        var defs = new DefinitionsFile { Tweaks = new List<TweakDefinition> { def } };
        var tweak = new ConfigurableStubTweak("tricky", TweakStatus.NotApplied, new TweakPreview
        {
            TweakId = "tricky",
            WouldSkip = true,
            SkipReason = "Skip [WSL2] detected"
        });

        var console = NewConsole();
        var original = AnsiConsole.Console;
        try
        {
            AnsiConsole.Console = console;
            var ex = await Record.ExceptionAsync(() =>
                ProfilePreview.RenderAsync("Safe [Gamer]", new[] { tweak }, defs));
            Assert.Null(ex);
            Assert.Contains("Profile preview", console.Output);
            Assert.Contains("would skip/block", console.Output);
        }
        finally
        {
            AnsiConsole.Console = original;
        }
    }
}

/// <summary>Stub with configurable status and preview for ProfilePreview tests.</summary>
internal sealed class ConfigurableStubTweak : ITweak
{
    private readonly TweakStatus _status;
    private readonly TweakPreview _preview;

    public ConfigurableStubTweak(string id, TweakStatus status, TweakPreview preview)
    {
        Id = id;
        _status = status;
        _preview = preview;
    }

    public string Id { get; }
    public bool RequiresReboot => false;
    public Task<TweakStatus> GetStatusAsync() => Task.FromResult(_status);
    public Task<TweakPreview> PreviewAsync() => Task.FromResult(_preview);
    public Task<TweakResult> ApplyAsync(IProgress<string>? log = null) => Task.FromResult(TweakResult.Ok(Id));
    public Task<TweakResult> RevertAsync() => Task.FromResult(TweakResult.Ok(Id));
}
