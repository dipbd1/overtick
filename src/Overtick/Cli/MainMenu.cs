using Overtick.Core;
using Overtick.Models;
using Spectre.Console;

namespace Overtick.Cli;

public sealed class MainMenu
{
    private readonly TweakEngine _engine;
    private readonly DefinitionsFile _definitions;
    private readonly IReadOnlyList<ITweak> _tweaks;
    private readonly SystemInfo _systemInfo;

    public MainMenu(TweakEngine engine, DefinitionsFile definitions, IReadOnlyList<ITweak> tweaks, SystemInfo systemInfo)
    {
        _engine = engine;
        _definitions = definitions;
        _tweaks = tweaks;
        _systemInfo = systemInfo;
    }

    public async Task RunAsync()
    {
        if (!_systemInfo.IsWindows11)
            AnsiConsole.MarkupLine("[yellow]Warning: Windows 11 (build 22000+) recommended. Some tweaks may not apply correctly.[/]");

        while (true)
        {
            AnsiConsole.Clear();
            RenderBanner();
            await HomeDashboard.RenderAsync(_systemInfo, _tweaks, _definitions);

            var choice = AnsiConsole.Prompt(new SelectionPrompt<string>()
                .Title("[bold green]Overtick[/] — Windows 11 Gaming Optimizer")
                .PageSize(12)
                .AddChoices(new[]
                {
                    "1. Quick Scan",
                    "2. Browse Tweaks by Category",
                    "3. Apply Profile",
                    "4. Custom Selection",
                    "5. Dry Run (all profiles preview)",
                    "6. Undo / Revert",
                    "7. Status Dashboard",
                    "8. Help / Myths",
                    "9. Exit"
                }));

            switch (choice[0])
            {
                case '1': ScanReport.Render(_systemInfo); Pause(); break;
                case '2': await BrowseByCategoryAsync(); break;
                case '3': await ApplyProfileAsync(); break;
                case '4': await CustomSelectionAsync(); break;
                case '5': await DryRunMenuAsync(); break;
                case '6': await UndoAsync(); break;
                case '7': await StatusDashboard.RenderAsync(_tweaks, _definitions); Pause(); break;
                case '8': HelpPanel.Render(); Pause(); break;
                case '9': return;
            }
        }
    }

    private static void RenderBanner()
    {
        AnsiConsole.Write(new FigletText("Overtick").Color(Color.Green));
        AnsiConsole.MarkupLine("[grey]Evidence-based Windows 11 gaming optimizer[/]\n");
    }

    private static void Pause()
    {
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine("[grey]Press any key to continue...[/]");
        Console.ReadKey(true);
    }

    private async Task BrowseByCategoryAsync()
    {
        var categories = _definitions.Tweaks.Select(t => t.Category).Distinct().OrderBy(c => c).ToList();
        // Escape category names for display, but keep a mapping back to the raw category
        // so the subsequent definition lookup (d.Category == category) still matches.
        var displayToRaw = new Dictionary<string, string>(StringComparer.Ordinal);
        var categoryChoices = new List<string>();
        foreach (var c in categories)
        {
            var display = TweakChoiceLabels.CategoryChoice(c);
            displayToRaw[display] = c;
            categoryChoices.Add(display);
        }
        categoryChoices.Add("<< Back");

        var selectedCategory = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Select category")
            .AddChoices(categoryChoices));

        if (selectedCategory == "<< Back") return;
        var category = displayToRaw[selectedCategory];

        var items = _tweaks
            .Where(t => _definitions.Tweaks.Any(d => d.Id == t.Id && d.Category == category))
            .ToList();

        await BrowseTweakListAsync(items, TweakChoiceLabels.CategoryTitle(category));
    }

    private async Task BrowseTweakListAsync(IReadOnlyList<ITweak> items, string title)
    {
        while (true)
        {
            var choices = new List<string>();
            foreach (var t in items)
            {
                var def = _definitions.Tweaks.FirstOrDefault(d => d.Id == t.Id);
                var status = await t.GetStatusAsync();
                choices.Add(TweakChoiceLabels.TweakListChoice(def?.Name ?? t.Id, status));
            }
            choices.Add("<< Back");

            var selected = AnsiConsole.Prompt(new SelectionPrompt<string>().Title(title).PageSize(15).AddChoices(choices));
            if (selected == "<< Back") return;

            var idx = choices.IndexOf(selected);
            var tweak = items[idx];
            var tweakDef = _definitions.Tweaks.First(d => d.Id == tweak.Id);
            var tweakStatus = await tweak.GetStatusAsync();

            AnsiConsole.Clear();
            DetailPanel.Render(tweakDef, tweak, tweakStatus);

            var action = AnsiConsole.Prompt(new SelectionPrompt<string>()
                .AddChoices("Apply", "Revert", "Preview (dry-run)", "Back"));

            switch (action)
            {
                case "Apply":
                    await ApplySingleAsync(tweak);
                    break;
                case "Revert":
                    var rev = await tweak.RevertAsync();
                    AnsiConsole.MarkupLine(rev.Success ? $"[green]{TextEscaping.Escape(rev.Message)}[/]" : $"[red]{TextEscaping.Escape(rev.Message)}[/]");
                    Pause();
                    break;
                case "Preview (dry-run)":
                    var preview = await tweak.PreviewAsync();
                    foreach (var a in preview.Actions)
                        AnsiConsole.MarkupLine($"  [grey]→[/] {TextEscaping.Escape(a)}");
                    if (preview.WouldSkip)
                        AnsiConsole.MarkupLine($"[yellow]Would skip: {TextEscaping.Escape(preview.SkipReason)}[/]");
                    Pause();
                    break;
            }
        }
    }

    private async Task ApplyProfileAsync()
    {
        var profile = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Select profile")
            .AddChoices("Safe Gamer", "Competitive Online", "Max Performance", "Cancel"));

        if (profile == "Cancel") return;

        var profileKey = profile switch
        {
            "Safe Gamer" => "safe",
            "Competitive Online" => "competitive",
            "Max Performance" => "max",
            _ => "safe"
        };

        var ids = TweakCatalog.GetProfileTweakIds(profileKey);
        var selected = _tweaks.Where(t => ids.Contains(t.Id)).ToList();

        await ProfilePreview.RenderAsync(profile, selected, _definitions);

        if (!AnsiConsole.Confirm("Create restore point and apply?", defaultValue: false))
            return;

        var result = await _engine.ApplyTweaksAsync(selected, dryRun: false, createRestorePoint: true,
            log: new Progress<string>(m => AnsiConsole.MarkupLine($"[grey]{TextEscaping.Escape(m)}[/]")));
        ApplyReport.Render(result);
        Pause();
    }

    private async Task CustomSelectionAsync()
    {
        var automated = _tweaks
            .Where(t =>
            {
                var def = _definitions.Tweaks.FirstOrDefault(d => d.Id == t.Id);
                return def is { GuideOnly: false };
            })
            .ToList();

        // The choice string returned by the prompt is the exact (markup-escaped) string
        // we add here, so keying the lookup on that string avoids parsing the name back
        // out and comparing it against the unescaped definition name.
        var choiceToTweak = new Dictionary<string, ITweak>(StringComparer.Ordinal);
        var choices = new List<string>();
        foreach (var t in automated)
        {
            var def = _definitions.Tweaks.First(d => d.Id == t.Id);
            var label = TweakChoiceLabels.CustomSelectionChoice(def.Name, def.Risk);
            choiceToTweak[label] = t;
            choices.Add(label);
        }

        var selected = AnsiConsole.Prompt(new MultiSelectionPrompt<string>()
            .Title("Select tweaks to apply")
            .PageSize(20)
            .Required()
            .AddChoices(choices));

        var tweaks = selected.Where(choiceToTweak.ContainsKey).Select(s => choiceToTweak[s]).ToList();

        if (tweaks.Count == 0) return;

        var dryRunResult = await _engine.ApplyTweaksAsync(tweaks, dryRun: true, createRestorePoint: false);
        ApplyReport.Render(dryRunResult);

        if (!AnsiConsole.Confirm($"Apply {tweaks.Count} selected tweak(s)?", defaultValue: false))
            return;

        ApplySessionResult? result = null;
        await AnsiConsole.Progress()
            .Columns(new ProgressColumn[]
            {
                new TaskDescriptionColumn(),
                new ProgressBarColumn(),
                new PercentageColumn()
            })
            .StartAsync(async ctx =>
            {
                var task = ctx.AddTask("[green]Applying tweaks[/]", maxValue: tweaks.Count);
                result = await _engine.ApplyTweaksAsync(tweaks, dryRun: false, createRestorePoint: true,
                    log: new Progress<string>(m =>
                    {
                        if (m.StartsWith("[apply]", StringComparison.Ordinal))
                            task.Increment(1);
                    }),
                    continueOnFailure: true);
                task.Value = tweaks.Count;
            });

        ApplyReport.Render(result!);
        Pause();
    }

    private async Task DryRunMenuAsync()
    {
        var profile = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Dry-run profile")
            .AddChoices("Safe Gamer", "Competitive Online", "Max Performance", "All automated tweaks"));

        var tweaks = profile switch
        {
            "Safe Gamer" => _tweaks.Where(t => TweakCatalog.GetProfileTweakIds("safe").Contains(t.Id)).ToList(),
            "Competitive Online" => _tweaks.Where(t => TweakCatalog.GetProfileTweakIds("competitive").Contains(t.Id)).ToList(),
            "Max Performance" => _tweaks.Where(t => TweakCatalog.GetProfileTweakIds("max").Contains(t.Id)).ToList(),
            _ => _tweaks.Where(t => _definitions.Tweaks.Any(d => d.Id == t.Id && !d.GuideOnly)).ToList()
        };

        var result = await _engine.ApplyTweaksAsync(tweaks, dryRun: true, createRestorePoint: false);
        ApplyReport.Render(result);
        Pause();
    }

    private async Task UndoAsync()
    {
        var backupManager = new BackupManager();
        var backups = backupManager.ListBackups();

        if (backups.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]No backups found.[/]");
            Pause();
            return;
        }

        var choice = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Revert individual tweak or from session?")
            .AddChoices("Revert individual tweak", "Revert all from last session", "Cancel"));

        if (choice == "Cancel") return;

        if (choice == "Revert individual tweak")
        {
            var displayToTweak = new Dictionary<string, ITweak>(StringComparer.Ordinal);
            var tweakChoices = new List<string>();
            foreach (var t in _tweaks)
            {
                var def = _definitions.Tweaks.FirstOrDefault(d => d.Id == t.Id);
                var status = await t.GetStatusAsync();
                var display = TweakChoiceLabels.TweakListChoice(def?.Name ?? t.Id, status);
                displayToTweak[display] = t;
                tweakChoices.Add(display);
            }

            var selectedTweak = AnsiConsole.Prompt(new SelectionPrompt<string>()
                .Title("Select tweak to revert")
                .AddChoices(tweakChoices));

            if (!displayToTweak.TryGetValue(selectedTweak, out var tweak))
            {
                AnsiConsole.MarkupLine($"[red]Unknown tweak: {TextEscaping.Escape(selectedTweak)}[/]");
                Pause();
                return;
            }
            var result = await tweak.RevertAsync();
            AnsiConsole.MarkupLine(result.Success ? $"[green]{TextEscaping.Escape(result.Message)}[/]" : $"[red]{TextEscaping.Escape(result.Message)}[/]");
        }
        else
        {
            var last = backups[0];
            var session = backupManager.LoadSession(last);
            AnsiConsole.MarkupLine($"[grey]Reverting session {TextEscaping.Escape(session.SessionId)} ({session.AppliedTweakIds.Count} tweaks)[/]");
            var toRevert = session.AppliedTweakIds
                .Select(id => TweakCatalog.FindById(_tweaks, id))
                .Where(t => t != null)
                .Cast<ITweak>()
                .ToList();
            var results = await _engine.RevertTweaksAsync(toRevert,
                log: new Progress<string>(m => AnsiConsole.MarkupLine($"[grey]{TextEscaping.Escape(m)}[/]")));
            foreach (var r in results)
                AnsiConsole.MarkupLine(r.Success ? $"[green]{TextEscaping.Escape(r.TweakId)}: {TextEscaping.Escape(r.Message)}[/]" : $"[red]{TextEscaping.Escape(r.TweakId)}: {TextEscaping.Escape(r.Message)}[/]");
        }
        Pause();
    }

    private async Task ApplySingleAsync(ITweak tweak)
    {
        var def = _definitions.Tweaks.First(d => d.Id == tweak.Id);
        if (def.GuideOnly)
        {
            var result = await tweak.ApplyAsync();
            AnsiConsole.WriteLine(result.Message);
            Pause();
            return;
        }

        if (def.Risk >= RiskLevel.Advanced &&
            !AnsiConsole.Confirm($"[red]Advanced/Experimental tweak. Proceed?[/]", defaultValue: false))
            return;

        var preview = await tweak.PreviewAsync();
        if (preview.WouldSkip)
        {
            AnsiConsole.MarkupLine($"[yellow]Skipped: {TextEscaping.Escape(preview.SkipReason)}[/]");
            Pause();
            return;
        }

        if (!AnsiConsole.Confirm("Apply this tweak?", defaultValue: false)) return;

        var applyResult = await _engine.ApplyTweaksAsync(new[] { tweak }, dryRun: false, createRestorePoint: true);
        ApplyReport.Render(applyResult);
        Pause();
    }
}
