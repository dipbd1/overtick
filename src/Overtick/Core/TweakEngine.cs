using Overtick.Models;

namespace Overtick.Core;

public sealed class TweakEngine
{
    private readonly BackupManager _backupManager = new();
    private readonly RestorePointManager _restorePointManager = new();
    private readonly SystemScanner _scanner = new();

    public SystemInfo SystemInfo => _scanner.Scan();

    public async Task<ApplySessionResult> ApplyTweaksAsync(
        IEnumerable<ITweak> tweaks,
        bool dryRun,
        bool createRestorePoint,
        IProgress<string>? log = null,
        bool continueOnFailure = false)
    {
        var tweakList = tweaks.ToList();
        var previews = new List<TweakPreview>();
        foreach (var tweak in tweakList)
            previews.Add(await tweak.PreviewAsync());

        if (dryRun)
        {
            return new ApplySessionResult
            {
                DryRun = true,
                Previews = previews,
                Results = previews.Select(p => TweakResult.Ok(p.TweakId, p.WouldSkip ? $"Would skip: {p.SkipReason}" : "Would apply")).ToList()
            };
        }

        string? backupPath = null;
        if (createRestorePoint)
        {
            var (rpOk, rpMsg) = _restorePointManager.CreateRestorePoint();
            log?.Report(rpOk ? $"[restore] {rpMsg}" : $"[warn] {rpMsg}");
        }

        backupPath = _backupManager.CreateSessionBackup();
        log?.Report($"[backup] Session backup: {backupPath}");

        var results = new List<TweakResult>();
        foreach (var tweak in tweakList)
        {
            log?.Report($"[apply] {tweak.Id}...");
            try
            {
                var preview = previews.First(p => p.TweakId == tweak.Id);
                if (preview.WouldSkip)
                {
                    results.Add(TweakResult.SkippedResult(tweak.Id, preview.SkipReason ?? "Skipped"));
                    continue;
                }

                var result = await tweak.ApplyAsync(log);
                if (result.Success && !result.Skipped)
                {
                    _backupManager.AddEntry(backupPath, new BackupEntry
                    {
                        TweakId = tweak.Id,
                        Data = new Dictionary<string, object?> { ["applied"] = true }
                    });
                }
                results.Add(result);

                if (!result.Success && !continueOnFailure)
                    break;
            }
            catch (Exception ex)
            {
                results.Add(TweakResult.Fail(tweak.Id, ex.Message));
                if (!continueOnFailure) break;
            }
        }

        return new ApplySessionResult
        {
            BackupPath = backupPath,
            Results = results,
            Previews = previews,
            RebootRequired = tweakList.Where((t, i) => results.ElementAtOrDefault(i)?.Success == true && t.RequiresReboot).Select(t => t.Id).ToList()
        };
    }

    public async Task<List<TweakResult>> RevertTweaksAsync(IEnumerable<ITweak> tweaks, IProgress<string>? log = null)
    {
        var results = new List<TweakResult>();
        foreach (var tweak in tweaks.Reverse())
        {
            log?.Report($"[revert] {tweak.Id}...");
            try
            {
                results.Add(await tweak.RevertAsync());
            }
            catch (Exception ex)
            {
                results.Add(TweakResult.Fail(tweak.Id, ex.Message));
            }
        }
        return results;
    }

    public async Task<Dictionary<string, TweakStatus>> GetStatusMapAsync(IEnumerable<ITweak> tweaks)
    {
        var map = new Dictionary<string, TweakStatus>();
        foreach (var tweak in tweaks)
            map[tweak.Id] = await tweak.GetStatusAsync();
        return map;
    }
}

public sealed class ApplySessionResult
{
    public bool DryRun { get; init; }
    public string? BackupPath { get; init; }
    public List<TweakResult> Results { get; init; } = new();
    public List<TweakPreview> Previews { get; init; } = new();
    public List<string> RebootRequired { get; init; } = new();
}
