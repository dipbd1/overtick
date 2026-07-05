# Overtick CLI

Evidence-based Windows 11 gaming optimizer built with .NET 8 and Spectre.Console.

## Features

- **40+ tweaks** across Power, Gaming, Network, Graphics, Privacy, and Advanced categories
- **Risk levels**: Safe, Moderate, Advanced, Experimental
- **Hardware-aware guards**: auto-skip SysMain on 16GB+ RAM, block hypervisor-off with WSL/Docker
- **Safety pipeline**: UAC elevation, System Restore point, JSON backups to `%ProgramData%\Overtick\backups\`
- **Profiles**: Safe Gamer, Competitive Online, Max Performance
- **Dry-run preview** before applying changes
- **Individual revert** for every automated tweak
- **Headless mode** for power users

## Requirements

- Windows 11 (build 22000+)
- .NET 8 SDK (to build) or published self-contained exe
- Administrator privileges

## Build

```powershell
cd C:\Users\Dip\Desktop\gamer_script
dotnet build
dotnet test
```

## Publish (single-file exe)

```powershell
.\publish.ps1
```

Output: `publish\Overtick.exe`

## Run

### Interactive menu

```powershell
dotnet run --project src\Overtick\Overtick.csproj
# or after publish:
.\publish\Overtick.exe
```

### Headless commands

```powershell
Overtick.exe status
Overtick.exe --scan
Overtick.exe --dry-run --profile safe
Overtick.exe --apply-profile --profile competitive
Overtick.exe --help
```

## Profiles

| Profile | Description |
|---------|-------------|
| `safe` | Tier 1 safe tweaks only |
| `competitive` | Safe + network + MMCSS game priority |
| `max` | Tier 1 + Tier 2 (skips blocked items) |

## Reverting Changes

1. Use **Undo** from the interactive menu
2. Revert individual tweaks from the browse view
3. Restore from System Restore point created before apply
4. Backups stored at `%ProgramData%\Overtick\backups\`

## Myths — Do NOT Use

- Random TikTok registry packs
- Disabling Windows Audio or Windows Search entirely
- Global Windows Defender disable
- Pagefile removal
- Bulk service slaughter scripts

## License

MIT — use at your own risk. Always create restore points before applying system tweaks.
