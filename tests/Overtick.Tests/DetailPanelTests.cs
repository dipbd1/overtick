using Overtick.Cli;
using Overtick.Core;
using Overtick.Models;
using Spectre.Console;
using Spectre.Console.Testing;

namespace Overtick.Tests;

/// <summary>
/// Renders <see cref="DetailPanel"/> for every tweak (and a bracket-heavy synthetic
/// definition) and asserts no markup exception is thrown. The DetailPanel redirects
/// through the static <c>AnsiConsole</c>, so each test swaps in a <c>TestConsole</c>
/// and restores the original console afterwards.
/// </summary>
public class DetailPanelTests
{
    private static TestConsole NewConsole()
    {
        var console = new TestConsole();
        console.Profile.Width = 120;
        return console;
    }

    [Fact]
    public void RenderDetailPanel_ForEveryTweak_AndAllStatuses_DoesNotThrow()
    {
        var defs = new DefinitionLoader().Load();
        var tweaks = TweakCatalog.CreateAll(TestData.FakeSystemInfo(), defs);
        var console = NewConsole();
        var original = AnsiConsole.Console;
        try
        {
            AnsiConsole.Console = console;
            foreach (var t in tweaks)
            {
                var def = defs.Tweaks.First(d => d.Id == t.Id);
                foreach (var status in Enum.GetValues<TweakStatus>())
                {
                    var ex = Record.Exception(() => DetailPanel.Render(def, t, status));
                    Assert.Null(ex);
                }
            }
        }
        finally
        {
            AnsiConsole.Console = original;
        }
    }

    [Fact]
    public void RenderDetailPanel_WithBracketHeavyDefinition_DoesNotThrow()
    {
        var def = new TweakDefinition
        {
            Id = "tricky-test",
            Name = "Tricky [NIC] Tweak [Moderate]",
            Category = "Network [LAN]",
            Risk = RiskLevel.Moderate,
            Description = "Disables [Nagle] on [NIC]. Affects 1% lows.",
            ExpectedImpact = "Fixes [stutter] on 1% lows",
            Caution = "Do NOT apply if [WSL2] or [Docker] active.",
            SkipIf = "Skip if [Hyper-V] detected",
            Reversible = true,
            RequiresReboot = false
        };

        var console = NewConsole();
        var original = AnsiConsole.Console;
        try
        {
            AnsiConsole.Console = console;
            var ex = Record.Exception(() => DetailPanel.Render(def, new StubTweak("tricky-test"), TweakStatus.NotApplied));
            Assert.Null(ex);

            // The literal bracket text must survive escaping and appear in the rendered output.
            // TestConsole strips ANSI, so Output is plain text and the assertion is unambiguous.
            Assert.Contains("[NIC]", console.Output);
            Assert.Contains("[Nagle]", console.Output);
        }
        finally
        {
            AnsiConsole.Console = original;
        }
    }

    [Fact]
    public void RenderDetailPanel_NullDefinition_WithBracketId_DoesNotThrow()
    {
        var console = NewConsole();
        var original = AnsiConsole.Console;
        try
        {
            AnsiConsole.Console = console;
            var ex = Record.Exception(() => DetailPanel.Render(null, new StubTweak("some-[id]"), TweakStatus.Unknown));
            Assert.Null(ex);
            Assert.Contains("some-[id]", console.Output);
        }
        finally
        {
            AnsiConsole.Console = original;
        }
    }

    [Fact]
    public void ScanReport_WithBracketSystemInfo_DoesNotThrow()
    {
        var console = NewConsole();
        var original = AnsiConsole.Console;
        try
        {
            AnsiConsole.Console = console;
            var ex = Record.Exception(() => ScanReport.Render(TestData.FakeSystemInfo()));
            Assert.Null(ex);
            // The bracketed GPU name must render as literal text after escaping.
            Assert.Contains("[4070]", console.Output);
        }
        finally
        {
            AnsiConsole.Console = original;
        }
    }

    [Fact]
    public void ApplyReport_WithBracketContent_DoesNotThrow()
    {
        var result = new ApplySessionResult
        {
            DryRun = true,
            BackupPath = @"C:\backups\[test]\backup.json",
            Results = new List<TweakResult>
            {
                TweakResult.Ok("nagle-off", "Disabled [Nagle] on [NIC]."),
                TweakResult.SkippedResult("sysmain-off", "Skipped: [RAM] 16GB+"),
                TweakResult.Fail("bad-[tweak]", "Failed: [error] reason")
            },
            Previews = new List<TweakPreview>
            {
                new() { TweakId = "nagle-off", Actions = new List<string> { "Set [NIC] TcpNoDelay = 1" } }
            },
            RebootRequired = new List<string> { "hags-on", "hvci-[off]" }
        };

        var console = NewConsole();
        var original = AnsiConsole.Console;
        try
        {
            AnsiConsole.Console = console;
            var ex = Record.Exception(() => ApplyReport.Render(result));
            Assert.Null(ex);
            // Escaped brackets render as literal text in every part of the report.
            Assert.Contains("[Nagle]", console.Output);
            Assert.Contains("[NIC]", console.Output);
            Assert.Contains("bad-[tweak]", console.Output);
            Assert.Contains("hvci-[off]", console.Output);
            Assert.Contains("[test]", console.Output);
        }
        finally
        {
            AnsiConsole.Console = original;
        }
    }
}
