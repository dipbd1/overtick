using System.Management;
using Overtick.Models;
using Microsoft.Win32;

namespace Overtick.Core;

public sealed class SystemScanner
{
    public SystemInfo Scan()
    {
        var os = Environment.OSVersion.Version;
        var build = Environment.OSVersion.Version.Build;
        var info = new SystemInfo
        {
            OsVersion = os.ToString(),
            OsBuild = build,
            IsWindows11 = build >= 22000,
            TotalRamGb = GetTotalRamGb(),
            IsLaptop = DetectLaptop(),
            OnBattery = DetectOnBattery(),
            GpuName = GetGpuName(),
            GpuVendor = GetGpuVendor(),
            VbsEnabled = DetectVbs(),
            HvciEnabled = DetectHvci(),
            HypervisorPresent = DetectHypervisor(),
            WslInstalled = DetectWsl(),
            DockerRunning = DetectDocker(),
            IsHddSystemDrive = DetectHddSystemDrive(),
            ActivePowerPlan = PowerCfgHelper.GetActiveSchemeGuid(),
            GameModeEnabled = RegistryHelper.ReadDword(RegistryHive.CurrentUser,
                @"Software\Microsoft\GameBar", "AutoGameModeEnabled") == 1,
            HagsEnabled = RegistryHelper.ReadDword(RegistryHive.LocalMachine,
                @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode") == 2
        };
        return info;
    }

    private static long GetTotalRamGb()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize FROM Win32_OperatingSystem");
            foreach (var obj in searcher.Get())
            {
                var kb = Convert.ToInt64(obj["TotalVisibleMemorySize"]);
                return kb / (1024 * 1024);
            }
        }
        catch { /* WMI unavailable */ }
        return 0;
    }

    private static bool DetectLaptop()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT ChassisTypes FROM Win32_SystemEnclosure");
            foreach (var obj in searcher.Get())
            {
                if (obj["ChassisTypes"] is ushort[] types)
                {
                    foreach (var t in types)
                    {
                        if (t is 8 or 9 or 10 or 11 or 12 or 14 or 18 or 21)
                            return true;
                    }
                }
            }
        }
        catch { /* ignore */ }
        return false;
    }

    private static bool DetectOnBattery()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT BatteryStatus FROM Win32_Battery");
            foreach (var obj in searcher.Get())
            {
                var status = Convert.ToInt32(obj["BatteryStatus"]);
                return status is 1 or 2 or 3;
            }
        }
        catch { /* no battery */ }
        return false;
    }

    private static string GetGpuName()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController WHERE PNPDeviceID LIKE 'PCI%'");
            foreach (var obj in searcher.Get())
                return obj["Name"]?.ToString() ?? "Unknown";
        }
        catch { /* ignore */ }
        return "Unknown";
    }

    private static string GetGpuVendor()
    {
        var name = GetGpuName().ToUpperInvariant();
        if (name.Contains("NVIDIA")) return "NVIDIA";
        if (name.Contains("AMD") || name.Contains("RADEON")) return "AMD";
        if (name.Contains("INTEL")) return "Intel";
        return "Unknown";
    }

    private static bool DetectVbs()
    {
        var enabled = RegistryHelper.ReadDword(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity");
        return enabled == 1;
    }

    private static bool DetectHvci()
    {
        var enabled = RegistryHelper.ReadDword(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled");
        return enabled == 1;
    }

    private static bool DetectHypervisor()
    {
        var (_, output) = ProcessHelper.Run("bcdedit", "/enum", "{current}");
        return output.Contains("hypervisorlaunchtype", StringComparison.OrdinalIgnoreCase)
            && output.Contains("Auto", StringComparison.OrdinalIgnoreCase);
    }

    private static bool DetectWsl()
    {
        if (RegistryHelper.KeyExists(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Lxss"))
            return true;
        var (_, output) = ProcessHelper.Run("wsl.exe", "--status");
        return output.Contains("WSL", StringComparison.OrdinalIgnoreCase) && !output.Contains("not installed", StringComparison.OrdinalIgnoreCase);
    }

    private static bool DetectDocker()
    {
        var (_, output) = ProcessHelper.Run("docker.exe", "info");
        return output.Contains("Server Version", StringComparison.OrdinalIgnoreCase);
    }

    private static bool DetectHddSystemDrive()
    {
        try
        {
            var systemDrive = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
            using var searcher = new ManagementObjectSearcher(
                $"SELECT MediaType FROM MSFT_PhysicalDisk");
            foreach (var obj in searcher.Get())
            {
                var mediaType = Convert.ToInt32(obj["MediaType"]);
                if (mediaType == 3) return true; // HDD
            }
        }
        catch
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Model FROM Win32_DiskDrive WHERE Index=0");
                foreach (var obj in searcher.Get())
                {
                    var model = obj["Model"]?.ToString() ?? "";
                    return model.Contains("HDD", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch { /* ignore */ }
        }
        return false;
    }
}
