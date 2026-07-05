using Overtick.Core;
using Overtick.Models;
using Microsoft.Win32;

namespace Overtick.Tweaks.Privacy;

public sealed class BackgroundAppsOffTweak : RegistryTweakBase
{
    public override string Id => "background-apps-off";
    protected override RegistryHive Hive => RegistryHive.CurrentUser;
    protected override string SubKey => @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications";
    protected override string ValueName => "GlobalUserDisabled";
    protected override int AppliedValue => 1;
    protected override int? DefaultNotAppliedValue => 0;
}

public sealed class XboxBgOffTweak : RegistryTweakBase
{
    public override string Id => "xbox-bg-off";
    protected override RegistryHive Hive => RegistryHive.CurrentUser;
    protected override string SubKey => @"Software\Microsoft\GameBar";
    protected override string ValueName => "ShowStartupPanel";
    protected override int AppliedValue => 0;
    protected override int? DefaultNotAppliedValue => 1;
}

public sealed class DeliveryOptimizationOffTweak : RegistryTweakBase
{
    public override string Id => "delivery-optimization-off";
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SOFTWARE\Microsoft\Windows\CurrentVersion\DeliveryOptimization\Config";
    protected override string ValueName => "DODownloadMode";
    protected override int AppliedValue => 0;
    protected override int? DefaultNotAppliedValue => 1;
}

public sealed class SearchIndexLimitedTweak : RegistryTweakBase
{
    public override string Id => "search-index-limited";
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SOFTWARE\Microsoft\Windows Search\Gathering\Policies\PreferMSApp";
    protected override string ValueName => "Enabled";
    protected override int AppliedValue => 0;
    protected override int? DefaultNotAppliedValue => null;
}

public sealed class TelemetryReduceTweak : TweakBase
{
    public override string Id => "telemetry-reduce";
    private RegistrySnapshot? _telemetry;

    public override Task<TweakStatus> GetStatusAsync()
    {
        var level = RegistryHelper.ReadDword(RegistryHive.LocalMachine,
            @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry");
        return Task.FromResult(level == 0 ? TweakStatus.Applied : TweakStatus.NotApplied);
    }

    public override Task<TweakPreview> PreviewAsync() =>
        Task.FromResult(BuildPreview(Id, new[]
        {
            "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection\\AllowTelemetry = 0 (Security/Basic)"
        }));

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        const string key = @"SOFTWARE\Policies\Microsoft\Windows\DataCollection";
        _telemetry = RegistryHelper.CaptureValue(RegistryHive.LocalMachine, key, "AllowTelemetry");
        RegistryHelper.WriteDword(RegistryHive.LocalMachine, key, "AllowTelemetry", 0);
        log?.Report("Reduced diagnostic data collection");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        if (_telemetry != null) RegistryHelper.RestoreSnapshot(_telemetry);
        else RegistryHelper.DeleteValue(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry");
        return Task.FromResult(TweakResult.Ok(Id, "Reverted telemetry settings."));
    }
}

public sealed class ActiveHoursSetTweak : TweakBase
{
    public override string Id => "active-hours-set";
    private RegistrySnapshot? _start;
    private RegistrySnapshot? _end;

    public override Task<TweakStatus> GetStatusAsync()
    {
        var start = RegistryHelper.ReadDword(RegistryHive.LocalMachine,
            @"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", "ActiveHoursStart");
        return Task.FromResult(start.HasValue ? TweakStatus.Applied : TweakStatus.NotApplied);
    }

    public override Task<TweakPreview> PreviewAsync() =>
        Task.FromResult(BuildPreview(Id, new[]
        {
            "Set Windows Update active hours to 10:00 - 02:00 (default gaming window)",
            "HKLM\\SOFTWARE\\Microsoft\\WindowsUpdate\\UX\\Settings\\ActiveHoursStart = 10",
            "HKLM\\SOFTWARE\\Microsoft\\WindowsUpdate\\UX\\Settings\\ActiveHoursEnd = 2"
        }));

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        const string key = @"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings";
        _start = RegistryHelper.CaptureValue(RegistryHive.LocalMachine, key, "ActiveHoursStart");
        _end = RegistryHelper.CaptureValue(RegistryHive.LocalMachine, key, "ActiveHoursEnd");
        RegistryHelper.WriteDword(RegistryHive.LocalMachine, key, "ActiveHoursStart", 10);
        RegistryHelper.WriteDword(RegistryHive.LocalMachine, key, "ActiveHoursEnd", 2);
        RegistryHelper.WriteDword(RegistryHive.LocalMachine, key, "SmartActiveHoursState", 2);
        log?.Report("Set active hours to 10:00 - 02:00");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        if (_start != null) RegistryHelper.RestoreSnapshot(_start);
        if (_end != null) RegistryHelper.RestoreSnapshot(_end);
        return Task.FromResult(TweakResult.Ok(Id, "Reverted active hours."));
    }
}
