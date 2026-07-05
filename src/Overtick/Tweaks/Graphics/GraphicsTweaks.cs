using Overtick.Core;
using Overtick.Models;
using Microsoft.Win32;

namespace Overtick.Tweaks.Graphics;

public sealed class MouseAccelOffTweak : TweakBase
{
    public override string Id => "mouse-accel-off";
    private RegistrySnapshot? _speed;
    private RegistrySnapshot? _threshold1;
    private RegistrySnapshot? _threshold2;

    public override Task<TweakStatus> GetStatusAsync()
    {
        var speed = RegistryHelper.ReadString(RegistryHive.CurrentUser, @"Control Panel\Mouse", "MouseSpeed");
        return Task.FromResult(speed == "0" ? TweakStatus.Applied : TweakStatus.NotApplied);
    }

    public override Task<TweakPreview> PreviewAsync() =>
        Task.FromResult(BuildPreview(Id, new[]
        {
            "HKCU\\Control Panel\\Mouse\\MouseSpeed = \"0\"",
            "HKCU\\Control Panel\\Mouse\\MouseThreshold1 = \"0\"",
            "HKCU\\Control Panel\\Mouse\\MouseThreshold2 = \"0\""
        }));

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        const string key = @"Control Panel\Mouse";
        _speed = RegistryHelper.CaptureValue(RegistryHive.CurrentUser, key, "MouseSpeed");
        _threshold1 = RegistryHelper.CaptureValue(RegistryHive.CurrentUser, key, "MouseThreshold1");
        _threshold2 = RegistryHelper.CaptureValue(RegistryHive.CurrentUser, key, "MouseThreshold2");
        RegistryHelper.WriteString(RegistryHive.CurrentUser, key, "MouseSpeed", "0");
        RegistryHelper.WriteString(RegistryHive.CurrentUser, key, "MouseThreshold1", "0");
        RegistryHelper.WriteString(RegistryHive.CurrentUser, key, "MouseThreshold2", "0");
        log?.Report("Disabled mouse acceleration (pointer precision)");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        if (_speed != null) RegistryHelper.RestoreSnapshot(_speed);
        if (_threshold1 != null) RegistryHelper.RestoreSnapshot(_threshold1);
        if (_threshold2 != null) RegistryHelper.RestoreSnapshot(_threshold2);
        return Task.FromResult(TweakResult.Ok(Id, "Reverted mouse settings."));
    }
}

public sealed class VisualFxPerformanceTweak : TweakBase
{
    public override string Id => "visual-fx-performance";
    private RegistrySnapshot? _visualFx;

    public override Task<TweakStatus> GetStatusAsync()
    {
        var fx = RegistryHelper.ReadString(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting");
        return Task.FromResult(fx == "2" ? TweakStatus.Applied : TweakStatus.NotApplied);
    }

    public override Task<TweakPreview> PreviewAsync() =>
        Task.FromResult(BuildPreview(Id, new[]
        {
            "HKCU\\...\\Explorer\\VisualEffects\\VisualFXSetting = 2 (Best performance)"
        }));

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        _visualFx = RegistryHelper.CaptureValue(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting");
        RegistryHelper.WriteString(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", "2");
        log?.Report("Set visual effects to Best performance");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        if (_visualFx != null) RegistryHelper.RestoreSnapshot(_visualFx);
        else RegistryHelper.WriteString(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", "0");
        return Task.FromResult(TweakResult.Ok(Id, "Reverted visual effects."));
    }
}

public sealed class TransparencyOffTweak : RegistryTweakBase
{
    public override string Id => "transparency-off";
    protected override RegistryHive Hive => RegistryHive.CurrentUser;
    protected override string SubKey => @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    protected override string ValueName => "EnableTransparency";
    protected override int AppliedValue => 0;
    protected override int? DefaultNotAppliedValue => 1;
}

public sealed class MpoDisableTweak : TweakBase
{
    private readonly SystemInfo _system;
    private RegistrySnapshot? _snapshot;

    public MpoDisableTweak(SystemInfo system) => _system = system;
    public override string Id => "mpo-disable";
    public override bool RequiresReboot => true;

    public override Task<TweakStatus> GetStatusAsync()
    {
        var val = RegistryHelper.ReadDword(RegistryHive.LocalMachine,
            @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode");
        return Task.FromResult(val == 5 ? TweakStatus.Applied : TweakStatus.NotApplied);
    }

    public override Task<TweakPreview> PreviewAsync()
    {
        var warnings = new List<string> { "May fix flicker on some AMD/NVIDIA setups; can affect multi-monitor." };
        if (_system.GpuVendor == "AMD")
            warnings.Add("AMD GPU detected — MPO disable often helps frametime consistency.");
        return Task.FromResult(BuildPreview(Id, new[]
        {
            "HKLM\\SOFTWARE\\Microsoft\\Windows\\Dwm\\OverlayTestMode = 5"
        }, warnings));
    }

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        _snapshot = RegistryHelper.CaptureValue(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode");
        RegistryHelper.WriteDword(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode", 5);
        log?.Report("Disabled Multi-Plane Overlay (MPO)");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        if (_snapshot != null) RegistryHelper.RestoreSnapshot(_snapshot);
        else RegistryHelper.DeleteValue(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode");
        return Task.FromResult(TweakResult.Ok(Id, "Reverted MPO setting."));
    }
}
