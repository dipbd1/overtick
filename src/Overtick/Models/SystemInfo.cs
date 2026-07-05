namespace Overtick.Models;

public sealed class SystemInfo
{
    public string OsVersion { get; init; } = string.Empty;
    public int OsBuild { get; init; }
    public bool IsWindows11 { get; init; }
    public long TotalRamGb { get; init; }
    public bool IsLaptop { get; init; }
    public bool OnBattery { get; init; }
    public string GpuName { get; init; } = "Unknown";
    public string GpuVendor { get; init; } = "Unknown";
    public bool VbsEnabled { get; init; }
    public bool HvciEnabled { get; init; }
    public bool HypervisorPresent { get; init; }
    public bool WslInstalled { get; init; }
    public bool DockerRunning { get; init; }
    public bool IsHddSystemDrive { get; init; }
    public string ActivePowerPlan { get; init; } = string.Empty;
    public bool GameModeEnabled { get; init; }
    public bool HagsEnabled { get; init; }
}
