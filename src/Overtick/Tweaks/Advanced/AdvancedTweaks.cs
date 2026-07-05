using Overtick.Core;
using Overtick.Models;
using Microsoft.Win32;

namespace Overtick.Tweaks.Advanced;

public sealed class SysMainOffTweak : TweakBase
{
    private readonly SystemInfo _system;
    private int? _originalStart;

    public SysMainOffTweak(SystemInfo system) => _system = system;
    public override string Id => "sysmain-off";

    private bool ShouldSkip() => _system.TotalRamGb >= 16;

    public override Task<TweakStatus> GetStatusAsync()
    {
        if (ShouldSkip()) return Task.FromResult(TweakStatus.Blocked);
        var start = RegistryHelper.ReadDword(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Services\SysMain", "Start");
        return Task.FromResult(start == 4 ? TweakStatus.Applied : TweakStatus.NotApplied);
    }

    public override Task<TweakPreview> PreviewAsync()
    {
        if (ShouldSkip())
            return Task.FromResult(BuildPreview(Id, Array.Empty<string>(),
                new[] { "RAM >= 16GB — SysMain disable not recommended." }, true,
                "Skipped: 16GB+ RAM detected"));
        return Task.FromResult(BuildPreview(Id, new[]
        {
            "HKLM\\SYSTEM\\CurrentControlSet\\Services\\SysMain\\Start = 4 (Disabled)"
        }, new[] { "Only recommended for 8GB RAM systems. Harmful on 16GB+ SSD setups." }));
    }

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        if (ShouldSkip())
            return Task.FromResult(TweakResult.SkippedResult(Id, "Skipped: 16GB+ RAM — not recommended"));
        _originalStart = RegistryHelper.ReadDword(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Services\SysMain", "Start");
        RegistryHelper.WriteDword(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Services\SysMain", "Start", 4);
        ProcessHelper.Run("sc.exe", "stop", "SysMain");
        log?.Report("Disabled SysMain service");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        var start = _originalStart ?? 2;
        RegistryHelper.WriteDword(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Services\SysMain", "Start", start);
        ProcessHelper.Run("sc.exe", "start", "SysMain");
        return Task.FromResult(TweakResult.Ok(Id, "Reverted SysMain."));
    }
}

public sealed class HpetToggleTweak : TweakBase
{
    public override string Id => "hpet-toggle";
    public override bool RequiresReboot => true;
    private bool _wasEnabled = true;

    public override Task<TweakStatus> GetStatusAsync()
    {
        var (_, output) = ProcessHelper.Run("bcdedit", "/enum", "{current}");
        _wasEnabled = !output.Contains("useplatformclock", StringComparison.OrdinalIgnoreCase) ||
                      output.Contains("No", StringComparison.OrdinalIgnoreCase);
        return Task.FromResult(output.Contains("useplatformclock       Yes", StringComparison.OrdinalIgnoreCase)
            ? TweakStatus.Applied : TweakStatus.NotApplied);
    }

    public override Task<TweakPreview> PreviewAsync() =>
        Task.FromResult(BuildPreview(Id, new[]
        {
            "bcdedit /set useplatformclock true"
        }, new[] { "EXPERIMENTAL — benchmark before/after. Results vary by hardware." }));

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        var (_, before) = ProcessHelper.Run("bcdedit", "/enum", "{current}");
        _wasEnabled = before.Contains("useplatformclock       Yes", StringComparison.OrdinalIgnoreCase);
        ProcessHelper.Run("bcdedit", "/set", "useplatformclock", "true");
        log?.Report("Enabled platform clock (HPET)");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        ProcessHelper.Run("bcdedit", "/deletevalue", "useplatformclock");
        return Task.FromResult(TweakResult.Ok(Id, "Reverted HPET setting."));
    }
}

public sealed class HypervisorOffTweak : TweakBase
{
    private readonly SystemInfo _system;

    public HypervisorOffTweak(SystemInfo system) => _system = system;
    public override string Id => "hypervisor-off";
    public override bool RequiresReboot => true;

    private bool IsBlocked() => _system.WslInstalled || _system.DockerRunning || _system.HypervisorPresent;

    public override Task<TweakStatus> GetStatusAsync()
    {
        if (IsBlocked()) return Task.FromResult(TweakStatus.Blocked);
        var (_, output) = ProcessHelper.Run("bcdedit", "/enum", "{current}");
        return Task.FromResult(output.Contains("hypervisorlaunchtype       Off", StringComparison.OrdinalIgnoreCase)
            ? TweakStatus.Applied : TweakStatus.NotApplied);
    }

    public override Task<TweakPreview> PreviewAsync()
    {
        if (IsBlocked())
            return Task.FromResult(BuildPreview(Id, Array.Empty<string>(),
                new[] { "WSL2/Docker/Hyper-V detected — hard blocked." }, true,
                "Blocked: WSL/Hyper-V/Docker detected"));
        return Task.FromResult(BuildPreview(Id, new[]
        {
            "bcdedit /set hypervisorlaunchtype off"
        }, new[] { "Breaks WSL2, Docker, Android emulators. Requires reboot." }));
    }

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        if (IsBlocked())
            return Task.FromResult(TweakResult.SkippedResult(Id, "Blocked: WSL/Hyper-V/Docker detected"));
        ProcessHelper.Run("bcdedit", "/set", "hypervisorlaunchtype", "off");
        log?.Report("Disabled hypervisor launch type");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        ProcessHelper.Run("bcdedit", "/set", "hypervisorlaunchtype", "auto");
        return Task.FromResult(TweakResult.Ok(Id, "Reverted hypervisor to auto."));
    }
}

public sealed class FastStartupOffTweak : RegistryTweakBase
{
    public override string Id => "fast-startup-off";
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SYSTEM\CurrentControlSet\Control\Session Manager\Power";
    protected override string ValueName => "HiberbootEnabled";
    protected override int AppliedValue => 0;
    protected override int? DefaultNotAppliedValue => 1;
}

public sealed class DefenderGameExclusionGuideTweak : GuideTweakBase
{
    public override string Id => "defender-game-exclusion-info";
    protected override string GuideText =>
        "Add game folders to Windows Security exclusions (NOT global Defender disable):\n" +
        "Settings → Privacy & security → Windows Security → Virus & threat protection → " +
        "Manage settings → Exclusions → Add folder for your game install directories.";
}

public sealed class MsiModeGuideTweak : GuideTweakBase
{
    public override string Id => "msi-mode-info";
    protected override string GuideText =>
        "MSI Mode for GPU (use MSI Utility v3):\n" +
        "1. Download MSI Utility from GitHub\n" +
        "2. Find your GPU in PCI devices\n" +
        "3. Enable MSI mode if supported\n" +
        "4. Test stability — incorrect settings can cause crashes\n" +
        "Too risky to automate without per-hardware validation.";
}

public sealed class BiosChecklistGuideTweak : GuideTweakBase
{
    private readonly SystemInfo _system;

    public BiosChecklistGuideTweak(SystemInfo system) => _system = system;
    public override string Id => "bios-checklist";

    protected override string GuideText =>
        $"BIOS/UEFI checklist (detected GPU: {_system.GpuName}, RAM: {_system.TotalRamGb}GB):\n" +
        "□ Enable XMP/EXPO for RAM\n" +
        "□ Enable Resizable BAR / SAM (NVIDIA/AMD)\n" +
        "□ Enable PBO/X3D settings if applicable\n" +
        "□ Disable unnecessary onboard devices\n" +
        "□ Update BIOS to latest stable version\n" +
        "Cannot automate BIOS changes — verify in UEFI firmware settings.";
}
