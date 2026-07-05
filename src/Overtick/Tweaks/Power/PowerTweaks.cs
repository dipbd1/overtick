using Overtick.Core;
using Overtick.Models;

namespace Overtick.Tweaks.Power;

public sealed class HighPerformancePowerTweak : TweakBase
{
    private const string HighPerfGuid = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
    private readonly SystemInfo _system;
    private string? _originalGuid;

    public HighPerformancePowerTweak(SystemInfo system) => _system = system;
    public override string Id => "power-high-perf";

    public override Task<TweakStatus> GetStatusAsync()
    {
        var active = PowerCfgHelper.GetActiveSchemeGuid();
        return Task.FromResult(active.Equals(HighPerfGuid, StringComparison.OrdinalIgnoreCase)
            ? TweakStatus.Applied : TweakStatus.NotApplied);
    }

    public override Task<TweakPreview> PreviewAsync()
    {
        var warnings = _system.IsLaptop && _system.OnBattery
            ? new[] { "Laptop on battery — may reduce battery life." }
            : Array.Empty<string>();
        return Task.FromResult(BuildPreview(Id, new[]
        {
            $"powercfg /setactive {HighPerfGuid}"
        }, warnings));
    }

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        _originalGuid = PowerCfgHelper.GetActiveSchemeGuid();
        PowerCfgHelper.SetActiveScheme(HighPerfGuid);
        log?.Report($"Activated High Performance plan ({HighPerfGuid})");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        if (!string.IsNullOrEmpty(_originalGuid))
            PowerCfgHelper.SetActiveScheme(_originalGuid);
        else
            PowerCfgHelper.SetActiveScheme("381b4222-f694-41f0-9685-ff5bb260df2e"); // Balanced
        return Task.FromResult(TweakResult.Ok(Id, "Reverted power plan."));
    }
}

public sealed class UltimatePerformanceTweak : TweakBase
{
    private readonly SystemInfo _system;
    private string? _originalGuid;

    public UltimatePerformanceTweak(SystemInfo system) => _system = system;
    public override string Id => "power-ultimate";

    public override Task<TweakStatus> GetStatusAsync()
    {
        var ultimate = PowerCfgHelper.EnsureUltimatePerformancePlan();
        var active = PowerCfgHelper.GetActiveSchemeGuid();
        return Task.FromResult(active.Equals(ultimate, StringComparison.OrdinalIgnoreCase)
            ? TweakStatus.Applied : TweakStatus.NotApplied);
    }

    public override Task<TweakPreview> PreviewAsync()
    {
        var warnings = new List<string>();
        if (_system.IsLaptop)
            warnings.Add("Ultimate Performance is best for desktops; may increase heat on laptops.");
        return Task.FromResult(BuildPreview(Id, new[]
        {
            "powercfg /duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61",
            "powercfg /setactive <ultimate-guid>"
        }, warnings));
    }

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        _originalGuid = PowerCfgHelper.GetActiveSchemeGuid();
        var guid = PowerCfgHelper.EnsureUltimatePerformancePlan();
        PowerCfgHelper.SetActiveScheme(guid);
        log?.Report($"Activated Ultimate Performance ({guid})");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        if (!string.IsNullOrEmpty(_originalGuid))
            PowerCfgHelper.SetActiveScheme(_originalGuid);
        return Task.FromResult(TweakResult.Ok(Id, "Reverted power plan."));
    }
}

public sealed class CpuMin100Tweak : TweakBase
{
    private const string SubProcessor = "54533251-82be-4824-96c1-47b60b740d00";
    private const string MinProcessor = "893dee8e-2bef-41e0-89c6-b55d0929964c";
    private readonly SystemInfo _system;
    private string? _schemeGuid;

    public CpuMin100Tweak(SystemInfo system) => _system = system;
    public override string Id => "power-cpu-min-100";

    public override Task<TweakStatus> GetStatusAsync()
    {
        _schemeGuid = PowerCfgHelper.GetActiveSchemeGuid();
        var output = PowerCfgHelper.Run("/query", _schemeGuid, SubProcessor, MinProcessor);
        return Task.FromResult(output.Contains("0x00000064") || output.Contains("100%")
            ? TweakStatus.Applied : TweakStatus.NotApplied);
    }

    public override Task<TweakPreview> PreviewAsync()
    {
        var warnings = _system.IsLaptop ? new[] { "Will prevent CPU downclocking — battery impact on laptops." } : Array.Empty<string>();
        return Task.FromResult(BuildPreview(Id, new[]
        {
            "powercfg: Set minimum processor state to 100% (AC/DC) on active plan"
        }, warnings));
    }

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        _schemeGuid = PowerCfgHelper.GetActiveSchemeGuid();
        PowerCfgHelper.SetAcDcSetting(_schemeGuid, SubProcessor, MinProcessor, 100);
        log?.Report("Set CPU minimum state to 100%");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        if (_schemeGuid != null)
            PowerCfgHelper.SetAcDcSetting(_schemeGuid, SubProcessor, MinProcessor, 5);
        return Task.FromResult(TweakResult.Ok(Id, "Reverted CPU min state to 5%."));
    }
}

public sealed class PcieAspmOffTweak : TweakBase
{
    private const string SubPci = "501a4d13-42af-4429-9fd1-a8218193e27d";
    private const string Aspm = "ee12f906-d277-404b-b6da-e5fa1f576df5";
    private string? _schemeGuid;

    public PcieAspmOffTweak(SystemInfo system) { }
    public override string Id => "power-pcie-aspm-off";

    public override Task<TweakStatus> GetStatusAsync()
    {
        _schemeGuid = PowerCfgHelper.GetActiveSchemeGuid();
        var output = PowerCfgHelper.Run("/query", _schemeGuid, SubPci, Aspm);
        return Task.FromResult(output.Contains("0x00000000") ? TweakStatus.Applied : TweakStatus.NotApplied);
    }

    public override Task<TweakPreview> PreviewAsync() =>
        Task.FromResult(BuildPreview(Id, new[] { "powercfg: Disable PCIe Link State Power Management" }));

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        _schemeGuid = PowerCfgHelper.GetActiveSchemeGuid();
        PowerCfgHelper.SetAcDcSetting(_schemeGuid, SubPci, Aspm, 0);
        log?.Report("Disabled PCIe ASPM");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        if (_schemeGuid != null)
            PowerCfgHelper.SetAcDcSetting(_schemeGuid, SubPci, Aspm, 1);
        return Task.FromResult(TweakResult.Ok(Id, "Reverted PCIe ASPM."));
    }
}

public sealed class UsbSuspendOffTweak : TweakBase
{
    private const string SubUsb = "2a737441-1930-4402-8d77-b2bebba308a3";
    private const string UsbSuspend = "48e6b7a6-50f5-4782-a5d4-53bb8f07e226";
    private string? _schemeGuid;

    public UsbSuspendOffTweak(SystemInfo system) { }
    public override string Id => "power-usb-suspend-off";

    public override Task<TweakStatus> GetStatusAsync()
    {
        _schemeGuid = PowerCfgHelper.GetActiveSchemeGuid();
        var output = PowerCfgHelper.Run("/query", _schemeGuid, SubUsb, UsbSuspend);
        return Task.FromResult(output.Contains("0x00000000") ? TweakStatus.Applied : TweakStatus.NotApplied);
    }

    public override Task<TweakPreview> PreviewAsync() =>
        Task.FromResult(BuildPreview(Id, new[] { "powercfg: Disable USB selective suspend" }));

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        _schemeGuid = PowerCfgHelper.GetActiveSchemeGuid();
        PowerCfgHelper.SetAcDcSetting(_schemeGuid, SubUsb, UsbSuspend, 0);
        log?.Report("Disabled USB selective suspend");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        if (_schemeGuid != null)
            PowerCfgHelper.SetAcDcSetting(_schemeGuid, SubUsb, UsbSuspend, 1);
        return Task.FromResult(TweakResult.Ok(Id, "Reverted USB suspend."));
    }
}
