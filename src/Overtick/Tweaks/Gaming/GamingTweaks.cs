using Overtick.Core;
using Overtick.Models;
using Microsoft.Win32;

namespace Overtick.Tweaks.Gaming;

public sealed class GameModeOnTweak : RegistryTweakBase
{
    public override string Id => "game-mode-on";
    protected override RegistryHive Hive => RegistryHive.CurrentUser;
    protected override string SubKey => @"Software\Microsoft\GameBar";
    protected override string ValueName => "AutoGameModeEnabled";
    protected override int AppliedValue => 1;
    protected override int? DefaultNotAppliedValue => 0;
}

public sealed class HagsOnTweak : RegistryTweakBase
{
    public override string Id => "hags-on";
    public override bool RequiresReboot => true;
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers";
    protected override string ValueName => "HwSchMode";
    protected override int AppliedValue => 2;
    protected override int? DefaultNotAppliedValue => 1;
}

public sealed class GameDvrOffTweak : TweakBase
{
    public override string Id => "game-dvr-off";
    private RegistrySnapshot? _gameDvr;
    private RegistrySnapshot? _appCapture;

    public override Task<TweakStatus> GetStatusAsync()
    {
        var dvr = RegistryHelper.ReadDword(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled");
        var capture = RegistryHelper.ReadDword(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled");
        if (dvr == 0 && capture == 0) return Task.FromResult(TweakStatus.Applied);
        if (dvr == 1 || capture == 1) return Task.FromResult(TweakStatus.NotApplied);
        return Task.FromResult(TweakStatus.Partial);
    }

    public override Task<TweakPreview> PreviewAsync() =>
        Task.FromResult(BuildPreview(Id, new[]
        {
            "HKCU\\System\\GameConfigStore\\GameDVR_Enabled = 0",
            "HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR\\AppCaptureEnabled = 0"
        }));

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        _gameDvr = RegistryHelper.CaptureValue(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled");
        _appCapture = RegistryHelper.CaptureValue(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled");
        RegistryHelper.WriteDword(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 0);
        RegistryHelper.WriteDword(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0);
        log?.Report("Disabled Game DVR / background capture");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        if (_gameDvr != null) RegistryHelper.RestoreSnapshot(_gameDvr);
        if (_appCapture != null) RegistryHelper.RestoreSnapshot(_appCapture);
        return Task.FromResult(TweakResult.Ok(Id, "Reverted Game DVR settings."));
    }
}

public sealed class WindowedOptOnTweak : RegistryTweakBase
{
    public override string Id => "windowed-opt-on";
    protected override RegistryHive Hive => RegistryHive.CurrentUser;
    protected override string SubKey => @"System\GameConfigStore";
    protected override string ValueName => "GameDVR_FSEBehaviorMode";
    protected override int AppliedValue => 2;
    protected override int? DefaultNotAppliedValue => 0;
}

public sealed class TimerResolutionTweak : RegistryTweakBase
{
    public override string Id => "timer-resolution";
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
    protected override string ValueName => "SystemResponsiveness";
    protected override int AppliedValue => 10;
    protected override int? DefaultNotAppliedValue => 20;
}

public sealed class MmcssGamePriorityTweak : TweakBase
{
    public override string Id => "mmcss-game-priority";
    private const string KeyPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games";
    private RegistrySnapshot? _priority;
    private RegistrySnapshot? _scheduling;

    public override Task<TweakStatus> GetStatusAsync()
    {
        var priority = RegistryHelper.ReadString(RegistryHive.LocalMachine, KeyPath, "Priority");
        return Task.FromResult(priority == "6" ? TweakStatus.Applied : TweakStatus.NotApplied);
    }

    public override Task<TweakPreview> PreviewAsync() =>
        Task.FromResult(BuildPreview(Id, new[]
        {
            $"HKLM\\{KeyPath}\\Priority = \"6\" (High)",
            $"HKLM\\{KeyPath}\\Scheduling Category = \"High\""
        }));

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        _priority = RegistryHelper.CaptureValue(RegistryHive.LocalMachine, KeyPath, "Priority");
        _scheduling = RegistryHelper.CaptureValue(RegistryHive.LocalMachine, KeyPath, "Scheduling Category");
        RegistryHelper.WriteString(RegistryHive.LocalMachine, KeyPath, "Priority", "6");
        RegistryHelper.WriteString(RegistryHive.LocalMachine, KeyPath, "Scheduling Category", "High");
        log?.Report("Set MMCSS Games priority to High");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        if (_priority != null) RegistryHelper.RestoreSnapshot(_priority);
        else RegistryHelper.WriteString(RegistryHive.LocalMachine, KeyPath, "Priority", "2");
        if (_scheduling != null) RegistryHelper.RestoreSnapshot(_scheduling);
        else RegistryHelper.WriteString(RegistryHive.LocalMachine, KeyPath, "Scheduling Category", "Medium");
        return Task.FromResult(TweakResult.Ok(Id, "Reverted MMCSS Games priority."));
    }
}

public sealed class HvciOffTweak : TweakBase
{
    private const string KeyPath = @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity";
    private readonly SystemInfo _system;
    private RegistrySnapshot? _snapshot;

    public HvciOffTweak(SystemInfo system) => _system = system;
    public override string Id => "hvci-off";
    public override bool RequiresReboot => true;

    private bool IsBlocked() => _system.WslInstalled || _system.HypervisorPresent || _system.DockerRunning;

    public override Task<TweakStatus> GetStatusAsync()
    {
        if (IsBlocked()) return Task.FromResult(TweakStatus.Blocked);
        var enabled = RegistryHelper.ReadDword(RegistryHive.LocalMachine, KeyPath, "Enabled");
        return Task.FromResult(enabled == 0 ? TweakStatus.Applied : TweakStatus.NotApplied);
    }

    public override Task<TweakPreview> PreviewAsync()
    {
        if (IsBlocked())
            return Task.FromResult(BuildPreview(Id, Array.Empty<string>(),
                new[] { "WSL/Hyper-V/Docker detected — HVCI disable not recommended." }, true,
                "Blocked: WSL, Hyper-V, or Docker detected"));
        return Task.FromResult(BuildPreview(Id, new[]
        {
            $"HKLM\\{KeyPath}\\Enabled = 0"
        }, new[] { "Reduces kernel exploit protection. Security tradeoff." }));
    }

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        if (IsBlocked())
            return Task.FromResult(TweakResult.SkippedResult(Id, "Blocked: WSL/Hyper-V/Docker detected"));
        _snapshot = RegistryHelper.CaptureValue(RegistryHive.LocalMachine, KeyPath, "Enabled");
        RegistryHelper.WriteDword(RegistryHive.LocalMachine, KeyPath, "Enabled", 0);
        log?.Report("Disabled Memory Integrity (HVCI)");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        if (_snapshot != null) RegistryHelper.RestoreSnapshot(_snapshot);
        else RegistryHelper.WriteDword(RegistryHive.LocalMachine, KeyPath, "Enabled", 1);
        return Task.FromResult(TweakResult.Ok(Id, "Reverted HVCI."));
    }
}

public sealed class VbsRegistryOffTweak : TweakBase
{
    private readonly SystemInfo _system;
    private RegistrySnapshot? _vbsSnap;
    private RegistrySnapshot? _cgSnap;

    public VbsRegistryOffTweak(SystemInfo system) => _system = system;
    public override string Id => "vbs-registry-off";
    public override bool RequiresReboot => true;

    public override Task<TweakStatus> GetStatusAsync()
    {
        var vbs = RegistryHelper.ReadDword(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity");
        return Task.FromResult(vbs == 0 ? TweakStatus.Applied : TweakStatus.NotApplied);
    }

    public override Task<TweakPreview> PreviewAsync()
    {
        var warnings = new List<string> { "Requires reboot. May affect Credential Guard." };
        if (_system.WslInstalled || _system.HypervisorPresent)
            warnings.Add("WSL/Hyper-V detected — proceed with caution.");
        return Task.FromResult(BuildPreview(Id, new[]
        {
            "HKLM\\...\\DeviceGuard\\EnableVirtualizationBasedSecurity = 0",
            "HKLM\\...\\DeviceGuard\\RequirePlatformSecurityFeatures = 0"
        }, warnings));
    }

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        _vbsSnap = RegistryHelper.CaptureValue(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity");
        _cgSnap = RegistryHelper.CaptureValue(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "RequirePlatformSecurityFeatures");
        RegistryHelper.WriteDword(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity", 0);
        RegistryHelper.WriteDword(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "RequirePlatformSecurityFeatures", 0);
        log?.Report("Disabled VBS via registry");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        if (_vbsSnap != null) RegistryHelper.RestoreSnapshot(_vbsSnap);
        if (_cgSnap != null) RegistryHelper.RestoreSnapshot(_cgSnap);
        return Task.FromResult(TweakResult.Ok(Id, "Reverted VBS registry settings."));
    }
}

public sealed class GameBarOverlayOffTweak : RegistryTweakBase
{
    public override string Id => "game-bar-overlay-off";
    protected override RegistryHive Hive => RegistryHive.CurrentUser;
    protected override string SubKey => @"Software\Microsoft\GameBar";
    protected override string ValueName => "UseNexusForGameBarEnabled";
    protected override int AppliedValue => 0;
    protected override int? DefaultNotAppliedValue => 1;
}

public sealed class FullscreenOptGuideTweak : GuideTweakBase
{
    public override string Id => "fullscreen-opt-info";
    protected override string GuideText =>
        "Per-game fullscreen optimizations (right-click game .exe → Properties → Compatibility → " +
        "disable 'Fullscreen optimizations' for stutter fixes). Cannot be set safely globally.";
}

public sealed class GpuDriverGuideTweak : GuideTweakBase
{
    public override string Id => "gpu-driver-guide";
    protected override string GuideText =>
        "DDU + clean driver install checklist:\n" +
        "1. Download latest GPU driver from NVIDIA/AMD/Intel\n" +
        "2. Boot to Safe Mode\n" +
        "3. Run Display Driver Uninstaller (DDU)\n" +
        "4. Reboot and install fresh driver\n" +
        "5. Enable HAGS and test frametimes\n" +
        "Expected gain: 2-5% when drivers are stale.";
}
