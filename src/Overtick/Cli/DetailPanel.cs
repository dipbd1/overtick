using Overtick.Core;
using Overtick.Models;
using Spectre.Console;

namespace Overtick.Cli;

public static class DetailPanel
{
    public static void Render(TweakDefinition? def, ITweak tweak, TweakStatus status)
    {
        if (def == null)
        {
            AnsiConsole.MarkupLine($"[grey]No definition for {TextEscaping.Escape(tweak.Id)}[/]");
            return;
        }

        var riskColor = def.Risk switch
        {
            RiskLevel.Safe => "green",
            RiskLevel.Moderate => "yellow",
            RiskLevel.Advanced => "orange1",
            RiskLevel.Experimental => "red",
            _ => "white"
        };

        var panel = new Panel(new Markup(
            $"[bold]{TextEscaping.Escape(def.Name)}[/]\n\n" +
            $"[grey]Category:[/] {TextEscaping.Escape(def.Category)}\n" +
            $"[grey]Risk:[/] [{riskColor}]{TextEscaping.Escape(def.Risk.ToString())}[/]\n" +
            $"[grey]Status:[/] {TextEscaping.Escape(status.ToString())}\n" +
            $"[grey]Expected impact:[/] {TextEscaping.Escape(def.ExpectedImpact)}\n" +
            $"[grey]Reversible:[/] {(def.Reversible ? "Yes" : "No")}\n" +
            $"[grey]Reboot required:[/] {(def.RequiresReboot || tweak.RequiresReboot ? "Yes" : "No")}\n" +
            (def.SkipIf != null ? $"[grey]Skip if:[/] {TextEscaping.Escape(def.SkipIf)}\n" : "") +
            $"\n[bold]What it does:[/]\n{TextEscaping.Escape(def.Description)}\n" +
            (string.IsNullOrWhiteSpace(def.Caution) ? "" : $"\n[bold red]CAUTION:[/]\n{TextEscaping.Escape(def.Caution)}")))
        {
            Header = new PanelHeader(TextEscaping.Escape(def.Name)),
            Border = BoxBorder.Rounded,
            Expand = true
        };
        AnsiConsole.Write(panel);
    }
}

public static class ScanReport
{
    public static void Render(SystemInfo info)
    {
        var table = new Table().Border(TableBorder.Rounded).Title("System Scorecard");
        table.AddColumn("Property");
        table.AddColumn("Value");

        table.AddRow("OS", $"{TextEscaping.Escape(info.OsVersion)} (Build {info.OsBuild})");
        table.AddRow("Windows 11", info.IsWindows11 ? "[green]Yes[/]" : "[red]No — unsupported[/]");
        table.AddRow("RAM", $"{info.TotalRamGb} GB");
        table.AddRow("GPU", $"{TextEscaping.Escape(info.GpuName)} ({TextEscaping.Escape(info.GpuVendor)})");
        table.AddRow("Device", info.IsLaptop ? $"Laptop{(info.OnBattery ? " (on battery)" : "")}" : "Desktop");
        table.AddRow("VBS", info.VbsEnabled ? "[yellow]Enabled[/]" : "[green]Disabled[/]");
        table.AddRow("HVCI", info.HvciEnabled ? "[yellow]Enabled[/]" : "[green]Disabled[/]");
        table.AddRow("Hypervisor", info.HypervisorPresent ? "[yellow]Active[/]" : "[green]Off[/]");
        table.AddRow("WSL", info.WslInstalled ? "[yellow]Installed[/]" : "Not detected");
        table.AddRow("Game Mode", info.GameModeEnabled ? "[green]On[/]" : "[red]Off[/]");
        table.AddRow("HAGS", info.HagsEnabled ? "[green]On[/]" : "[red]Off[/]");
        table.AddRow("System Drive", info.IsHddSystemDrive ? "[yellow]HDD[/]" : "SSD/NVMe");

        AnsiConsole.Write(table);

        if (info.TotalRamGb <= 8)
            AnsiConsole.MarkupLine("[yellow]Tip: Consider sysmain-off on 8GB systems.[/]");
        if (info.TotalRamGb >= 16)
            AnsiConsole.MarkupLine("[green]16GB+ RAM — SysMain disable will be auto-skipped.[/]");
    }
}

public static class ApplyReport
{
    public static void Render(ApplySessionResult result)
    {
        var table = new Table().Border(TableBorder.Rounded).Title(result.DryRun ? "Dry Run Preview" : "Apply Results");
        table.AddColumn("Tweak");
        table.AddColumn("Result");
        table.AddColumn("Message");

        foreach (var r in result.Results)
        {
            var color = r.Skipped ? "yellow" : r.Success ? "green" : "red";
            table.AddRow(TextEscaping.Escape(r.TweakId), $"[{color}]{(r.Skipped ? "Skipped" : r.Success ? "OK" : "Failed")}[/]", TextEscaping.Escape(r.Skipped ? r.SkipReason ?? r.Message : r.Message));
        }
        AnsiConsole.Write(table);

        if (result.Previews.Count > 0 && result.DryRun)
        {
            AnsiConsole.WriteLine();
            foreach (var p in result.Previews.Where(p => p.Actions.Count > 0))
            {
                AnsiConsole.MarkupLine($"[bold]{TextEscaping.Escape(p.TweakId)}[/]");
                foreach (var action in p.Actions)
                    AnsiConsole.MarkupLine($"  [grey]→[/] {TextEscaping.Escape(action)}");
            }
        }

        if (result.RebootRequired.Count > 0)
            AnsiConsole.MarkupLine($"\n[yellow]Reboot required for: {TextEscaping.Escape(string.Join(", ", result.RebootRequired))}[/]");
        if (!string.IsNullOrEmpty(result.BackupPath))
            AnsiConsole.MarkupLine($"[grey]Backup saved: {TextEscaping.Escape(result.BackupPath)}[/]");
    }
}

public static class StatusDashboard
{
    public static async Task RenderAsync(IEnumerable<ITweak> tweaks, DefinitionsFile definitions)
    {
        var table = new Table().Border(TableBorder.Rounded).Title("Tweak Status Dashboard");
        table.AddColumn("ID");
        table.AddColumn("Name");
        table.AddColumn("Risk");
        table.AddColumn("Status");

        foreach (var tweak in tweaks)
        {
            var def = definitions.Tweaks.FirstOrDefault(d => d.Id == tweak.Id);
            var status = await tweak.GetStatusAsync();
            var statusColor = status switch
            {
                TweakStatus.Applied => "green",
                TweakStatus.NotApplied => "grey",
                TweakStatus.Blocked => "red",
                TweakStatus.GuideOnly => "blue",
                _ => "yellow"
            };
            table.AddRow(
                TextEscaping.Escape(tweak.Id),
                TextEscaping.Escape(def?.Name ?? tweak.Id),
                TextEscaping.Escape(def?.Risk.ToString() ?? "?"),
                $"[{statusColor}]{TextEscaping.Escape(status.ToString())}[/]");
        }
        AnsiConsole.Write(table);
    }
}

public static class HelpPanel
{
    public static void Render()
    {
        AnsiConsole.Write(new Panel(
            "[bold]Myths & Placebos — Do NOT use:[/]\n\n" +
            "• Random TikTok registry packs\n" +
            "• Disabling Windows Audio or Windows Search entirely\n" +
            "• Global Windows Defender disable\n" +
            "• Pagefile removal\n" +
            "• Bulk service slaughter scripts\n" +
            "• Third-party driver injection\n\n" +
            "[bold]Proven gains:[/]\n" +
            "• VBS/HVCI off (CPU-bound, security tradeoff)\n" +
            "• High/Ultimate Performance power plan\n" +
            "• Game Mode + HAGS\n" +
            "• Background app reduction\n" +
            "• Clean GPU drivers (DDU)\n" +
            "• MMCSS game priority tuning")
        {
            Header = new PanelHeader("Help / Myths"),
            Border = BoxBorder.Rounded
        });
    }
}
