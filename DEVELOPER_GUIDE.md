# Overtick Developer Guide

Overtick is a Windows 11 gaming optimizer delivered as a .NET 8 console application. It applies evidence-based system tweaks (registry, power plans, services, `bcdedit`, and similar) with a safety pipeline: UAC elevation, restore points, JSON session backups, dry-run previews, and per-tweak revert.

This guide explains how the codebase is organized, how data flows at runtime, and where to look when you want to change something specific.

---

## Repository layout

```
gamer_script/
├── Overtick.sln                 # Solution file — open this in Visual Studio or Rider
├── README.md                    # User-facing overview, build commands, CLI usage
├── DEVELOPER_GUIDE.md           # This file
├── publish.ps1                  # Builds a self-contained single-file Overtick.exe
├── tweaks/
│   └── definitions.json         # Metadata for every tweak (name, risk, description, profiles)
├── src/Overtick/                # Main application
│   ├── Program.cs               # Entry point — elevation, headless CLI, interactive menu
│   ├── Overtick.csproj          # Project config, NuGet deps, embeds definitions.json
│   ├── app.manifest             # Requests administrator elevation on launch
│   ├── Models/                  # Shared types (ITweak, TweakDefinition, SystemInfo, …)
│   ├── Core/                    # Engine, catalog, helpers, safety managers
│   ├── Tweaks/                  # One class per tweak, grouped by category
│   └── Cli/                     # Spectre.Console UI (menus, panels, reports)
└── tests/Overtick.Tests/        # xUnit tests
```

Ignore `bin/`, `obj/`, and `publish/` — those are build outputs.

---

## How the app starts

```
Program.Main
    │
    ├─ Not admin? → ElevationHelper relaunches elevated (UAC)
    │
    ├─ DefinitionLoader.Load()        → tweaks/definitions.json (disk or embedded)
    ├─ TweakEngine + SystemScanner    → hardware/OS snapshot
    ├─ TweakCatalog.CreateAll()       → instantiate every ITweak implementation
    │
    ├─ CLI args present? → RunHeadlessAsync (status, --scan, --dry-run, --apply-profile)
    └─ No args           → MainMenu.RunAsync (interactive Spectre.Console menu)
```

**Start here:** `src/Overtick/Program.cs`

---

## Core concepts

### Two layers: metadata vs behavior

Every tweak exists in two places that must stay in sync:

| Layer | Location | Purpose |
|-------|----------|---------|
| **Metadata** | `tweaks/definitions.json` | Display name, category, risk level, description, cautions, profile tags, `guideOnly` flag |
| **Behavior** | `src/Overtick/Tweaks/**/*.cs` | Read status, preview actions, apply, revert |

The JSON file drives what users see in browse menus, detail panels, and the status dashboard. The C# classes drive what actually happens on the system.

`DefinitionLoader` resolves `definitions.json` from (in order): next to the executable, the working directory, parent directories up to six levels, or an embedded resource baked into the assembly.

### The `ITweak` contract

All tweaks implement `ITweak` (`src/Overtick/Models/ITweak.cs`):

- `Id` — stable string key (e.g. `game-mode-on`), must match `definitions.json`
- `GetStatusAsync()` — `Applied`, `NotApplied`, `Partial`, `Unknown`, `Blocked`, or `GuideOnly`
- `PreviewAsync()` — human-readable list of actions; can set `WouldSkip` + `SkipReason`
- `ApplyAsync()` — perform the change
- `RevertAsync()` — undo the change
- `RequiresReboot` — surfaced in UI and apply reports

### Base classes (pick the right one)

Defined in `src/Overtick/Tweaks/TweakBase.cs`:

| Base class | Use when |
|------------|----------|
| `RegistryTweakBase` | Single DWORD registry value with a known default |
| `GuideTweakBase` | Information-only — no system changes |
| `TweakBase` | Everything else (multiple registry keys, `powercfg`, `bcdedit`, services, WMI) |

**Examples:**
- Simple registry tweak → `GamingTweaks.cs` → `GameModeOnTweak`
- Multi-key registry tweak → `GameDvrOffTweak` in the same file
- Power plan via `powercfg` → `PowerTweaks.cs` → `HighPerformancePowerTweak`
- Hardware guard / skip logic → `AdvancedTweaks.cs` → `HypervisorOffTweak`, `SysMainOffTweak`

### Catalog and profiles

`TweakCatalog.cs` is the registry of all tweak instances:

1. **`CreateAll(systemInfo, definitions)`** — constructs every tweak class (the single place new tweaks must be registered).
2. **`GetProfileTweakIds(profile)`** — maps `safe`, `competitive`, or `max` to a list of tweak IDs.

Profile membership is defined in code, not in JSON. JSON `profileTags` are documentation for humans; the authoritative profile lists live in `GetProfileTweakIds`.

### Engine and safety pipeline

`TweakEngine.cs` orchestrates apply and revert:

**Apply flow (non–dry-run):**
1. Preview every tweak in the batch
2. Optionally create a Windows System Restore point (`RestorePointManager`)
3. Create a JSON session backup (`BackupManager` → `%ProgramData%\Overtick\backups\`)
4. Apply each tweak; skip those with `Preview.WouldSkip`
5. Record applied tweak IDs in the session backup
6. Return `ApplySessionResult` (results, reboot-required list, backup path)

**Revert:** `RevertTweaksAsync` calls each tweak's `RevertAsync` in reverse order.

Individual tweaks are responsible for capturing state before apply (e.g. `RegistryHelper.CaptureValue`) so revert can restore originals.

### System awareness

`SystemScanner.cs` builds a `SystemInfo` snapshot used for:

- Warnings in the scan report (laptop on battery, low RAM, HDD system drive)
- **Hardware guards** in tweak preview/apply — e.g. skip SysMain disable on 16 GB+ RAM, block hypervisor-off when WSL/Docker/Hyper-V is present

Tweaks that need this take `SystemInfo` in their constructor and check it in `PreviewAsync` / `ApplyAsync`.

### Helpers

| Helper | File | Role |
|--------|------|------|
| `RegistryHelper` | `Core/RegistryHelper.cs` | Read/write DWORD, capture/restore snapshots |
| `PowerCfgHelper` | `Core/PowerCfgHelper.cs` | Active power scheme, set scheme |
| `ProcessHelper` | `Core/PowerCfgHelper.cs` (bottom) | Run external commands (`bcdedit`, etc.) |
| `ElevationHelper` | `Core/ElevationHelper.cs` | Admin check, UAC relaunch |
| `BackupManager` | `Core/BackupManager.cs` | Session JSON backups |
| `RestorePointManager` | `Core/RestorePointManager.cs` | System Restore point creation |

---

## UI layer (`Cli/`)

Built with [Spectre.Console](https://spectreconsole.net/) — terminal menus, tables, panels, colored markup.

| File | Responsibility |
|------|----------------|
| `MainMenu.cs` | Top-level interactive loop (scan, browse, profiles, custom apply, dry-run, undo, status, help) |
| `DetailPanel.cs` | Tweak detail panel; also `ScanReport`, `ApplyReport`, `StatusDashboard`, `HelpPanel` |
| `TweakChoiceLabels.cs` | Formats menu labels (centralized so tests match production strings) |
| `TextEscaping.cs` | Escapes user/dynamic text for Spectre markup (prevents parse crashes on `[` `]` in names) |

**Headless CLI** lives in `Program.RunHeadlessAsync` — same engine and catalog, no menu.

---

## Where to go for common tasks

### "I want to understand the full user journey"

1. `Program.cs` — entry and routing
2. `Cli/MainMenu.cs` — each menu action
3. `Core/TweakEngine.cs` — what happens when tweaks are applied

### "I want to add a new tweak"

1. Add an entry to `tweaks/definitions.json` (`id`, `name`, `category`, `risk`, descriptions, etc.)
2. Implement the tweak class under the right `Tweaks/<Category>/` file (or new file in that folder)
3. Register it in `TweakCatalog.CreateAll()`
4. If it belongs in a profile, add its `id` to `GetProfileTweakIds` for the relevant profile(s)
5. Run `dotnet test` and manually dry-run: `dotnet run --project src/Overtick/Overtick.csproj -- --dry-run --profile safe`

### "I want to change what a profile includes"

Edit `TweakCatalog.GetProfileTweakIds()` in `Core/TweakCatalog.cs`.

### "I want to change tweak descriptions or risk labels in the UI"

Edit `tweaks/definitions.json`. No C# change needed unless behavior also changes.

### "I want to add a hardware skip rule"

Implement in the tweak's `PreviewAsync()` (set `wouldSkip: true`) and `ApplyAsync()` (return `TweakResult.SkippedResult`). See `HypervisorOffTweak` or `SysMainOffTweak` in `Tweaks/Advanced/AdvancedTweaks.cs`.

Document the condition in `definitions.json` → `skipIf` for display in `DetailPanel`.

### "I want to change the interactive menu or add a screen"

`Cli/MainMenu.cs` for flow; add rendering helpers alongside existing reports in `DetailPanel.cs` or a new file under `Cli/`.

### "I want to add a headless command"

Add a case in `Program.RunHeadlessAsync` and update `PrintHelp()`.

### "I want to change backup or restore-point behavior"

`Core/BackupManager.cs` and `Core/RestorePointManager.cs`.

### "I want to see what the app detects about the machine"

`Core/SystemScanner.cs` and the scan table in `Cli/DetailPanel.cs` → `ScanReport`.

### "I want to fix a Spectre.Console markup crash in menus"

Dynamic strings must go through `TextEscaping.Escape`. Choice label formats belong in `TweakChoiceLabels.cs`. Tests under `tests/Overtick.Tests/` cover several of these paths.

---

## Tweak categories (source files)

| Category | File |
|----------|------|
| Power | `Tweaks/Power/PowerTweaks.cs` |
| Gaming | `Tweaks/Gaming/GamingTweaks.cs` |
| Graphics | `Tweaks/Graphics/GraphicsTweaks.cs` |
| Network | `Tweaks/Network/NetworkTweaks.cs` |
| Privacy | `Tweaks/Privacy/PrivacyTweaks.cs` |
| Advanced | `Tweaks/Advanced/AdvancedTweaks.cs` |

Each file contains multiple tweak classes. IDs use kebab-case and should match `definitions.json`.

---

## Models reference

| Type | File | Notes |
|------|------|-------|
| `TweakDefinition` / `DefinitionsFile` | `Models/TweakDefinition.cs` | JSON schema |
| `SystemInfo` | `Models/SystemInfo.cs` | Scanner output |
| `RiskLevel` | `Models/RiskLevel.cs` | Safe → Experimental |
| `TweakStatus` | `Models/TweakStatus.cs` | Per-tweak state |
| `TweakPreview` | `Models/TweakPreview.cs` | Dry-run actions + skip flags |
| `TweakResult` | `Models/TweakResult.cs` | Apply/revert outcome |

---

## Build, run, and test

```powershell
# From repo root
dotnet build
dotnet test

# Interactive (requires admin — manifest triggers UAC)
dotnet run --project src\Overtick\Overtick.csproj

# Headless examples
dotnet run --project src\Overtick\Overtick.csproj -- status
dotnet run --project src\Overtick\Overtick.csproj -- --scan
dotnet run --project src\Overtick\Overtick.csproj -- --dry-run --profile competitive

# Single-file publish
.\publish.ps1
# Output: publish\Overtick.exe (+ publish\tweaks\definitions.json)
```

**Requirements:** Windows 11 (build 22000+), .NET 8 SDK, administrator privileges at runtime.

**Dependencies** (`Overtick.csproj`):
- `Spectre.Console` — terminal UI
- `Microsoft.Win32.Registry` — registry access
- `System.Management` — WMI (RAM, laptop detection, GPU, etc.)

---

## Tests

`tests/Overtick.Tests/` uses xUnit and `Spectre.Console.Testing`.

| Test file | Focus |
|-----------|-------|
| `OvertickTests.cs` | `RegistryHelper`, definition loading, catalog/profile wiring |
| `CategoryBrowseTests.cs` / `BrowseCategoryRegressionTests.cs` | Browse-by-category menu paths |
| `TweakCatalogPromptTests.cs` | Prompt choice strings |
| `DetailPanelTests.cs` | Detail panel rendering |
| `TextEscaping/MarkupEscapeTests.cs` | Markup escaping edge cases |
| `TestData.cs` | Shared fixtures |

Most tests avoid mutating real system state; registry tests use unique keys under `HKCU\Software\OvertickTest\` and clean up in `finally` blocks.

---

## Architecture diagram

```
┌─────────────────────────────────────────────────────────────┐
│  Program.cs                                                  │
│  (elevation, CLI routing)                                    │
└────────────┬───────────────────────────────┬────────────────┘
             │                               │
             ▼                               ▼
┌────────────────────────┐      ┌────────────────────────────┐
│  Cli/MainMenu.cs       │      │  Headless commands         │
│  DetailPanel, reports  │      │  (status, scan, profiles)  │
└────────────┬───────────┘      └─────────────┬──────────────┘
             │                                │
             └────────────────┬───────────────┘
                              ▼
                 ┌────────────────────────┐
                 │  TweakEngine           │
                 │  BackupManager         │
                 │  RestorePointManager   │
                 └────────────┬───────────┘
                              │
          ┌───────────────────┼───────────────────┐
          ▼                   ▼                   ▼
┌─────────────────┐ ┌─────────────────┐ ┌──────────────────┐
│  TweakCatalog   │ │  SystemScanner  │ │  DefinitionLoader│
│  (all ITweak)   │ │  → SystemInfo   │ │  → definitions   │
└────────┬────────┘ └─────────────────┘ └──────────────────┘
         │
         ▼
┌────────────────────────────────────────────────────────────┐
│  Tweaks/*  (ITweak implementations)                         │
│  RegistryHelper · PowerCfgHelper · ProcessHelper            │
└────────────────────────────────────────────────────────────┘
```

---

## Conventions and pitfalls

1. **ID consistency** — The same `id` must appear in `definitions.json`, the tweak class's `Id` property, and `TweakCatalog.CreateAll()`.
2. **Register new tweaks** — Forgetting `CreateAll()` means the tweak never appears in the app.
3. **Profile lists are in code** — Updating `profileTags` in JSON alone does not change profile behavior.
4. **Spectre markup** — Brackets in dynamic text break prompts unless escaped. Use `TextEscaping` and `TweakChoiceLabels`.
5. **Admin required** — Many tweaks touch HKLM, services, or `bcdedit`. The app manifest and `ElevationHelper` enforce elevation.
6. **Revert correctness** — Capture original values in `ApplyAsync` (or use `RegistryTweakBase`). Session backups track *which* tweaks ran, not full registry dumps per key.
7. **Guide-only tweaks** — Set `"guideOnly": true` in JSON and extend `GuideTweakBase`. They show in browse but are excluded from custom multi-select apply.

---

## Related reading

- `README.md` — end-user features, myth list, revert instructions
- `tweaks/definitions.json` — full catalog of tweak metadata and risk annotations
