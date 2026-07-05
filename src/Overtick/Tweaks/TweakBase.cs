using Overtick.Core;
using Overtick.Models;
using Microsoft.Win32;

namespace Overtick.Tweaks;

public abstract class TweakBase : ITweak
{
    public abstract string Id { get; }
    public virtual bool RequiresReboot => false;

    public abstract Task<TweakStatus> GetStatusAsync();
    public abstract Task<TweakPreview> PreviewAsync();
    public abstract Task<TweakResult> ApplyAsync(IProgress<string>? log = null);
    public abstract Task<TweakResult> RevertAsync();

    protected static TweakPreview BuildPreview(string id, IEnumerable<string> actions, IEnumerable<string>? warnings = null, bool wouldSkip = false, string? skipReason = null) =>
        new()
        {
            TweakId = id,
            Actions = actions.ToList(),
            Warnings = warnings?.ToList() ?? new List<string>(),
            WouldSkip = wouldSkip,
            SkipReason = skipReason
        };
}

public abstract class RegistryTweakBase : TweakBase
{
    protected abstract RegistryHive Hive { get; }
    protected abstract string SubKey { get; }
    protected abstract string ValueName { get; }
    protected abstract int AppliedValue { get; }
    protected abstract int? DefaultNotAppliedValue { get; }

    private RegistrySnapshot? _snapshot;

    public override Task<TweakStatus> GetStatusAsync()
    {
        var current = RegistryHelper.ReadDword(Hive, SubKey, ValueName);
        if (current == null) return Task.FromResult(TweakStatus.Unknown);
        if (current == AppliedValue) return Task.FromResult(TweakStatus.Applied);
        if (DefaultNotAppliedValue.HasValue && current == DefaultNotAppliedValue) return Task.FromResult(TweakStatus.NotApplied);
        return Task.FromResult(TweakStatus.Partial);
    }

    public override Task<TweakPreview> PreviewAsync()
    {
        var hive = Hive == RegistryHive.LocalMachine ? "HKLM" : "HKCU";
        return Task.FromResult(BuildPreview(Id, new[]
        {
            $"Set {hive}\\{SubKey}\\{ValueName} = {AppliedValue} (DWORD)"
        }));
    }

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        _snapshot = RegistryHelper.CaptureValue(Hive, SubKey, ValueName);
        RegistryHelper.WriteDword(Hive, SubKey, ValueName, AppliedValue);
        log?.Report($"Set {SubKey}\\{ValueName} = {AppliedValue}");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        if (_snapshot != null)
            RegistryHelper.RestoreSnapshot(_snapshot);
        else
        {
            var snap = RegistryHelper.CaptureValue(Hive, SubKey, ValueName);
            if (DefaultNotAppliedValue.HasValue)
                RegistryHelper.WriteDword(Hive, SubKey, ValueName, DefaultNotAppliedValue.Value);
            else
                RegistryHelper.DeleteValue(Hive, SubKey, ValueName);
            _ = snap;
        }
        return Task.FromResult(TweakResult.Ok(Id, "Reverted."));
    }
}

public abstract class GuideTweakBase : TweakBase
{
    protected abstract string GuideText { get; }

    public override Task<TweakStatus> GetStatusAsync() => Task.FromResult(TweakStatus.GuideOnly);

    public override Task<TweakPreview> PreviewAsync() =>
        Task.FromResult(BuildPreview(Id, new[] { "Guide-only — no system changes" }, new[] { GuideText }));

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null) =>
        Task.FromResult(TweakResult.Ok(Id, GuideText));

    public override Task<TweakResult> RevertAsync() =>
        Task.FromResult(TweakResult.Ok(Id, "No changes to revert (guide-only)."));
}
