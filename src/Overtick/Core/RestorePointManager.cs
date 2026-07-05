namespace Overtick.Core;

public sealed class RestorePointManager
{
    public (bool Success, string Message) CreateRestorePoint(string description = "Overtick optimization")
    {
        var script = $@"
            $ErrorActionPreference = 'Stop'
            try {{
                Enable-ComputerRestore -Drive 'C:\' -ErrorAction SilentlyContinue
                Checkpoint-Computer -Description '{description.Replace("'", "''")}' -RestorePointType 'MODIFY_SETTINGS'
                'OK'
            }} catch {{
                $_.Exception.Message
            }}
        ";
        var (exitCode, output) = ProcessHelper.RunPowerShell(script);
        if (output.Contains("OK", StringComparison.OrdinalIgnoreCase))
            return (true, "System Restore point created.");
        if (output.Contains("disabled", StringComparison.OrdinalIgnoreCase) ||
            output.Contains("not supported", StringComparison.OrdinalIgnoreCase))
            return (false, "System Restore is disabled or unavailable. Proceeding without restore point.");
        return exitCode == 0
            ? (true, "System Restore point may have been created.")
            : (false, $"Restore point failed: {output}");
    }
}
