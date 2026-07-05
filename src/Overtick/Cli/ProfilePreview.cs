using Overtick.Models;
using Spectre.Console;

namespace Overtick.Cli;

/// <summary>
/// Pre-apply profile summary: tweak list with current status and apply/skip counts.
/// </summary>
public static class ProfilePreview
{
    public static async Task<ProfilePreviewSummary> RenderAsync(
        string profileDisplayName,
        IReadOnlyList<ITweak> tweaks,
        DefinitionsFile definitions)
    {
        var rows = new List<ProfileRow>();
        foreach (var tweak in tweaks)
        {
            var def = definitions.Tweaks.FirstOrDefault(d => d.Id == tweak.Id);
            var status = await tweak.GetStatusAsync();
            var preview = await tweak.PreviewAsync();
            rows.Add(new ProfileRow(tweak, def, status, preview));
        }

        var summary = Summarize(rows);

        AnsiConsole.MarkupLine($"[bold]Profile preview: {TextEscaping.Escape(profileDisplayName)}[/]");
        AnsiConsole.MarkupLine(
            $"[grey]{summary.AlreadyApplied} already applied · {summary.ToApply} to apply · {summary.WouldSkipOrBlocked} would skip/block[/]\n");

        var table = new Table().Border(TableBorder.Rounded).Title("Profile tweaks");
        table.AddColumn("Tweak");
        table.AddColumn("Status");
        table.AddColumn("Apply?");

        foreach (var row in rows)
        {
            var name = TextEscaping.Escape(row.Definition?.Name ?? row.Tweak.Id);
            var statusColor = StatusColor(row.Status);
            var applyNote = row.Preview.WouldSkip
                ? $"[yellow]Skip[/]"
                : row.Status == TweakStatus.Applied
                    ? "[grey]Done[/]"
                    : row.Status == TweakStatus.Blocked
                        ? "[red]Blocked[/]"
                        : "[green]Will apply[/]";

            table.AddRow(
                name,
                $"[{statusColor}]{TextEscaping.Escape(row.Status.ToString())}[/]",
                applyNote);
        }

        AnsiConsole.Write(table);

        var skipReasons = rows
            .Where(r => r.Preview.WouldSkip && !string.IsNullOrWhiteSpace(r.Preview.SkipReason))
            .ToList();
        if (skipReasons.Count > 0)
        {
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[bold]Skip reasons[/]");
            foreach (var row in skipReasons)
            {
                var name = TextEscaping.Escape(row.Definition?.Name ?? row.Tweak.Id);
                AnsiConsole.MarkupLine($"  [yellow]{name}:[/] {TextEscaping.Escape(row.Preview.SkipReason)}");
            }
        }

        AnsiConsole.WriteLine();
        return summary;
    }

    internal static ProfilePreviewSummary Summarize(IReadOnlyList<ProfileRow> rows)
    {
        var alreadyApplied = 0;
        var toApply = 0;
        var wouldSkipOrBlocked = 0;

        foreach (var row in rows)
        {
            if (row.Status == TweakStatus.Applied)
                alreadyApplied++;
            else if (row.Status == TweakStatus.Blocked || row.Preview.WouldSkip)
                wouldSkipOrBlocked++;
            else
                toApply++;
        }

        return new ProfilePreviewSummary(alreadyApplied, toApply, wouldSkipOrBlocked);
    }

    internal static string StatusColor(TweakStatus status) => status switch
    {
        TweakStatus.Applied => "green",
        TweakStatus.NotApplied => "grey",
        TweakStatus.Blocked => "red",
        TweakStatus.GuideOnly => "blue",
        _ => "yellow"
    };

    internal sealed record ProfileRow(ITweak Tweak, TweakDefinition? Definition, TweakStatus Status, TweakPreview Preview);

    public sealed record ProfilePreviewSummary(int AlreadyApplied, int ToApply, int WouldSkipOrBlocked);
}
