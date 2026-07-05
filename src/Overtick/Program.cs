using Overtick.Cli;
using Overtick.Core;
using Overtick.Models;
using Spectre.Console;

namespace Overtick;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (!ElevationHelper.IsAdministrator())
        {
            AnsiConsole.MarkupLine("[yellow]Administrator privileges required. Relaunching elevated...[/]");
            if (ElevationHelper.RelaunchElevated(args))
                return 0;
            AnsiConsole.MarkupLine("[red]Elevation declined. Exiting.[/]");
            return 1;
        }

        var loader = new DefinitionLoader();
        var definitions = loader.Load();
        var engine = new TweakEngine();
        var systemInfo = engine.SystemInfo;
        var tweaks = TweakCatalog.CreateAll(systemInfo, definitions);

        if (args.Length > 0)
            return await RunHeadlessAsync(args, engine, definitions, tweaks, systemInfo);

        var menu = new MainMenu(engine, definitions, tweaks, systemInfo);
        await menu.RunAsync();
        return 0;
    }

    private static async Task<int> RunHeadlessAsync(
        string[] args,
        TweakEngine engine,
        DefinitionsFile definitions,
        IReadOnlyList<ITweak> tweaks,
        SystemInfo systemInfo)
    {
        var command = args[0].ToLowerInvariant();

        switch (command)
        {
            case "--status":
            case "status":
                await StatusDashboard.RenderAsync(tweaks, definitions);
                return 0;

            case "--dry-run":
            {
                var profile = GetArgValue(args, "--profile") ?? "safe";
                var ids = TweakCatalog.GetProfileTweakIds(profile);
                var selected = tweaks.Where(t => ids.Contains(t.Id)).ToList();
                var result = await engine.ApplyTweaksAsync(selected, dryRun: true, createRestorePoint: false);
                ApplyReport.Render(result);
                return 0;
            }

            case "--apply-profile":
            {
                var profile = GetArgValue(args, "--profile") ?? args.ElementAtOrDefault(1) ?? "safe";
                var ids = TweakCatalog.GetProfileTweakIds(profile);
                if (ids.Count == 0)
                {
                    AnsiConsole.MarkupLine("[red]Unknown profile. Use: safe, competitive, max[/]");
                    return 1;
                }
                var selected = tweaks.Where(t => ids.Contains(t.Id)).ToList();
                AnsiConsole.MarkupLine($"[bold]Applying profile: {TextEscaping.Escape(profile)}[/] ({selected.Count} tweaks)");
                var result = await engine.ApplyTweaksAsync(selected, dryRun: false, createRestorePoint: true,
                    log: new Progress<string>(m => AnsiConsole.MarkupLine($"[grey]{TextEscaping.Escape(m)}[/]")));
                ApplyReport.Render(result);
                return result.Results.Any(r => !r.Success && !r.Skipped) ? 1 : 0;
            }

            case "--scan":
                ScanReport.Render(systemInfo);
                return 0;

            case "--help":
            case "-h":
                PrintHelp();
                return 0;

            default:
                AnsiConsole.MarkupLine($"[red]Unknown argument: {TextEscaping.Escape(args[0])}[/]");
                PrintHelp();
                return 1;
        }
    }

    private static string? GetArgValue(string[] args, string flag)
    {
        for (var i = 0; i < args.Length - 1; i++)
            if (args[i].Equals(flag, StringComparison.OrdinalIgnoreCase))
                return args[i + 1];
        return null;
    }

    private static void PrintHelp()
    {
        AnsiConsole.WriteLine("Overtick — Windows 11 Gaming Optimizer");
        AnsiConsole.WriteLine();
        AnsiConsole.WriteLine("Usage:");
        AnsiConsole.WriteLine("  Overtick.exe                    Interactive menu");
        AnsiConsole.WriteLine("  Overtick.exe status             Show tweak status dashboard");
        AnsiConsole.WriteLine("  Overtick.exe --scan             System scorecard");
        AnsiConsole.WriteLine("  Overtick.exe --dry-run --profile safe|competitive|max");
        AnsiConsole.WriteLine("  Overtick.exe --apply-profile --profile safe|competitive|max");
        AnsiConsole.WriteLine("  Overtick.exe --help             Show this help");
    }
}
