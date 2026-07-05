using Overtick.Models;
using Spectre.Console;

namespace Overtick.Cli;

/// <summary>
/// Compact home screen shown on each main-menu iteration: key system facts,
/// tweak status summary, and actionable scan tips.
/// </summary>
public static class HomeDashboard
{
    public static async Task RenderAsync(SystemInfo info, IEnumerable<ITweak> tweaks, DefinitionsFile definitions)
    {
        var statusCounts = await CountStatusesAsync(tweaks);

        var table = new Table().Border(TableBorder.Rounded).Title("System Overview");
        table.AddColumn("Item");
        table.AddColumn("Value");

        table.AddRow("RAM", $"{info.TotalRamGb} GB");
        table.AddRow("GPU", TextEscaping.Escape(ShortGpuName(info)));
        table.AddRow("Device", FormatDevice(info));
        table.AddRow("Game Mode", info.GameModeEnabled ? "[green]On[/]" : "[red]Off[/]");
        table.AddRow("HAGS", info.HagsEnabled ? "[green]On[/]" : "[red]Off[/]");
        table.AddRow("Windows 11", info.IsWindows11 ? "[green]Yes[/]" : "[red]No[/]");

        table.AddEmptyRow();
        table.AddRow("Applied", $"[green]{statusCounts.Applied}[/]");
        table.AddRow("Not applied", $"[grey]{statusCounts.NotApplied}[/]");
        table.AddRow("Blocked", statusCounts.Blocked > 0 ? $"[red]{statusCounts.Blocked}[/]" : "0");
        table.AddRow("Guide only", $"[blue]{statusCounts.GuideOnly}[/]");

        AnsiConsole.Write(table);

        var tips = BuildTips(info, statusCounts);
        if (tips.Count > 0)
        {
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[bold]Tips[/]");
            foreach (var tip in tips)
                AnsiConsole.MarkupLine($"  [yellow]→[/] {tip}");
        }

        AnsiConsole.WriteLine();
    }

    internal static string ShortGpuName(SystemInfo info)
    {
        var name = info.GpuName;
        if (string.IsNullOrWhiteSpace(name))
            return "Unknown";
        if (name.Length <= 32)
            return name;
        return name[..29] + "...";
    }

    internal static string FormatDevice(SystemInfo info)
    {
        if (!info.IsLaptop)
            return "Desktop";
        return info.OnBattery
            ? "[yellow]Laptop (on battery)[/]"
            : "Laptop (plugged in)";
    }

    internal static List<string> BuildTips(SystemInfo info, StatusCounts counts)
    {
        var candidates = new List<(int Priority, string Tip)>();

        if (!info.IsWindows11)
            candidates.Add((0, "Upgrade to Windows 11 (build 22000+) for full tweak support."));
        if (!info.GameModeEnabled)
            candidates.Add((1, "Game Mode is off — enable it via Quick Scan tweaks or Browse → Gaming."));
        if (!info.HagsEnabled)
            candidates.Add((2, "HAGS is off — consider enabling for GPU scheduling gains (Browse → Graphics)."));
        if (info.IsLaptop && info.OnBattery)
            candidates.Add((1, "On battery — plug in before power-plan or aggressive performance tweaks."));
        if (info.IsHddSystemDrive)
            candidates.Add((2, "System drive is HDD — expect limited gains; SSD upgrade helps more than tweaks."));
        if (info.TotalRamGb >= 16)
            candidates.Add((3, "16 GB+ RAM — SysMain disable will be auto-skipped during apply."));
        if (info.TotalRamGb <= 8)
            candidates.Add((2, "8 GB or less — consider sysmain-off in Browse → Advanced for RAM relief."));
        if (counts.Blocked > 0)
            candidates.Add((3, $"{counts.Blocked} tweak(s) blocked on this system — check Status Dashboard for details."));

        return candidates
            .OrderBy(c => c.Priority)
            .ThenBy(c => c.Tip)
            .Take(3)
            .Select(c => TextEscaping.Escape(c.Tip))
            .ToList();
    }

    private static async Task<StatusCounts> CountStatusesAsync(IEnumerable<ITweak> tweaks)
    {
        var counts = new StatusCounts();
        foreach (var tweak in tweaks)
        {
            switch (await tweak.GetStatusAsync())
            {
                case TweakStatus.Applied:
                    counts.Applied++;
                    break;
                case TweakStatus.Blocked:
                    counts.Blocked++;
                    break;
                case TweakStatus.GuideOnly:
                    counts.GuideOnly++;
                    break;
                default:
                    counts.NotApplied++;
                    break;
            }
        }
        return counts;
    }

    internal sealed class StatusCounts
    {
        public int Applied { get; set; }
        public int NotApplied { get; set; }
        public int Blocked { get; set; }
        public int GuideOnly { get; set; }
    }
}
