using System.Diagnostics;
using System.Text;

namespace Overtick.Core;

public static class PowerCfgHelper
{
    public static string Run(params string[] args)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "powercfg.exe",
            Arguments = string.Join(" ", args),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start powercfg.");
        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        return string.IsNullOrWhiteSpace(output) ? error.Trim() : output.Trim();
    }

    public static string GetActiveSchemeGuid()
    {
        var output = Run("/getactivescheme");
        var match = System.Text.RegularExpressions.Regex.Match(output, @"([0-9a-fA-F\-]{36})");
        return match.Success ? match.Groups[1].Value : string.Empty;
    }

    public static void SetActiveScheme(string guid) => Run("/setactive", guid);

    public static string EnsureUltimatePerformancePlan()
    {
        const string ultimateGuid = "e9a42b02-d5df-448d-aa00-03f14749eb61";
        var list = Run("/list");
        if (!list.Contains(ultimateGuid, StringComparison.OrdinalIgnoreCase))
            Run("/duplicatescheme", ultimateGuid);
        return ultimateGuid;
    }

    public static void SetAcDcSetting(string schemeGuid, string subGroup, string setting, int value)
    {
        Run("/setacvalueindex", schemeGuid, subGroup, setting, value.ToString());
        Run("/setdcvalueindex", schemeGuid, subGroup, setting, value.ToString());
        Run("/setactive", schemeGuid);
    }
}

public static class ProcessHelper
{
    public static (int ExitCode, string Output) Run(string fileName, params string[] args)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = string.Join(" ", args),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        using var process = Process.Start(psi) ?? throw new InvalidOperationException($"Failed to start {fileName}.");
        var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output.Trim());
    }

    public static (int ExitCode, string Output) RunPowerShell(string script)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"{script.Replace("\"", "\\\"")}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start PowerShell.");
        var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output.Trim());
    }
}
