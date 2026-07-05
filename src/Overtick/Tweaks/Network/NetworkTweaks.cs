using Overtick.Core;
using Overtick.Models;
using Microsoft.Win32;

namespace Overtick.Tweaks.Network;

public sealed class NetworkThrottleOffTweak : RegistryTweakBase
{
    public override string Id => "network-throttle-off";
    protected override RegistryHive Hive => RegistryHive.LocalMachine;
    protected override string SubKey => @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
    protected override string ValueName => "NetworkThrottlingIndex";
    protected override int AppliedValue => unchecked((int)0xFFFFFFFF);
    protected override int? DefaultNotAppliedValue => 10;
}

public sealed class NagleOffTweak : TweakBase
{
    public override string Id => "nagle-off";
    private readonly List<(string SubKey, RegistrySnapshot? TcpNoDelay, RegistrySnapshot? TcpAck)> _backups = new();

    private static string? GetActiveNicGuid()
    {
        using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Default);
        using var interfaces = baseKey.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces");
        if (interfaces == null) return null;

        foreach (var subKeyName in interfaces.GetSubKeyNames())
        {
            using var nic = interfaces.OpenSubKey(subKeyName);
            if (nic == null) continue;
            var ip = nic.GetValue("DhcpIPAddress") ?? nic.GetValue("IPAddress");
            if (ip != null && ip.ToString() != "0.0.0.0" && !string.IsNullOrEmpty(ip.ToString()))
                return subKeyName;
        }

        var names = interfaces.GetSubKeyNames();
        return names.Length > 0 ? names[0] : null;
    }

    public override Task<TweakStatus> GetStatusAsync()
    {
        var guid = GetActiveNicGuid();
        if (guid == null) return Task.FromResult(TweakStatus.Unknown);
        var path = $@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{guid}";
        var nodelay = RegistryHelper.ReadDword(RegistryHive.LocalMachine, path, "TcpNoDelay");
        return Task.FromResult(nodelay == 1 ? TweakStatus.Applied : TweakStatus.NotApplied);
    }

    public override Task<TweakPreview> PreviewAsync()
    {
        var guid = GetActiveNicGuid() ?? "<active-nic-guid>";
        return Task.FromResult(BuildPreview(Id, new[]
        {
            $"HKLM\\...\\Interfaces\\{guid}\\TcpNoDelay = 1",
            $"HKLM\\...\\Interfaces\\{guid}\\TcpAckFrequency = 1"
        }, new[] { "Applied to active NIC only. Affects TCP latency, not UDP games." }));
    }

    public override Task<TweakResult> ApplyAsync(IProgress<string>? log = null)
    {
        var guid = GetActiveNicGuid();
        if (guid == null)
            return Task.FromResult(TweakResult.Fail(Id, "No active network interface found."));
        var path = $@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{guid}";
        var tcpNoDelay = RegistryHelper.CaptureValue(RegistryHive.LocalMachine, path, "TcpNoDelay");
        var tcpAck = RegistryHelper.CaptureValue(RegistryHive.LocalMachine, path, "TcpAckFrequency");
        _backups.Add((path, tcpNoDelay, tcpAck));
        RegistryHelper.WriteDword(RegistryHive.LocalMachine, path, "TcpNoDelay", 1);
        RegistryHelper.WriteDword(RegistryHive.LocalMachine, path, "TcpAckFrequency", 1);
        log?.Report($"Disabled Nagle's algorithm on NIC {guid}");
        return Task.FromResult(TweakResult.Ok(Id));
    }

    public override Task<TweakResult> RevertAsync()
    {
        foreach (var (path, tcpNoDelay, tcpAck) in _backups)
        {
            if (tcpNoDelay != null) RegistryHelper.RestoreSnapshot(tcpNoDelay);
            else RegistryHelper.DeleteValue(RegistryHive.LocalMachine, path, "TcpNoDelay");
            if (tcpAck != null) RegistryHelper.RestoreSnapshot(tcpAck);
            else RegistryHelper.DeleteValue(RegistryHive.LocalMachine, path, "TcpAckFrequency");
        }
        return Task.FromResult(TweakResult.Ok(Id, "Reverted Nagle settings."));
    }
}
