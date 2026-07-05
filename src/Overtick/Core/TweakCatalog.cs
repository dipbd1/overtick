using Overtick.Models;
using Overtick.Tweaks.Advanced;
using Overtick.Tweaks.Gaming;
using Overtick.Tweaks.Graphics;
using Overtick.Tweaks.Network;
using Overtick.Tweaks.Power;
using Overtick.Tweaks.Privacy;

namespace Overtick.Core;

public static class TweakCatalog
{
    public static IReadOnlyList<ITweak> CreateAll(SystemInfo systemInfo, DefinitionsFile definitions)
    {
        var tweaks = new List<ITweak>
        {
            // Power - Tier 1
            new HighPerformancePowerTweak(systemInfo),
            new UltimatePerformanceTweak(systemInfo),
            new CpuMin100Tweak(systemInfo),
            new PcieAspmOffTweak(systemInfo),
            new UsbSuspendOffTweak(systemInfo),

            // Gaming - Tier 1
            new GameModeOnTweak(),
            new HagsOnTweak(),
            new GameDvrOffTweak(),
            new WindowedOptOnTweak(),
            new TimerResolutionTweak(),
            new MmcssGamePriorityTweak(),

            // Graphics - Tier 1
            new MouseAccelOffTweak(),
            new VisualFxPerformanceTweak(),
            new TransparencyOffTweak(),
            new MpoDisableTweak(systemInfo),

            // Privacy - Tier 1
            new BackgroundAppsOffTweak(),
            new XboxBgOffTweak(),

            // Guide-only Tier 1
            new FullscreenOptGuideTweak(),
            new GpuDriverGuideTweak(),

            // Network - Tier 2
            new NetworkThrottleOffTweak(),
            new NagleOffTweak(),

            // Gaming - Tier 2
            new HvciOffTweak(systemInfo),
            new VbsRegistryOffTweak(systemInfo),
            new GameBarOverlayOffTweak(),

            // Privacy - Tier 2
            new DeliveryOptimizationOffTweak(),
            new SearchIndexLimitedTweak(),
            new TelemetryReduceTweak(),
            new ActiveHoursSetTweak(),

            // Advanced - Tier 3
            new SysMainOffTweak(systemInfo),
            new HpetToggleTweak(),
            new HypervisorOffTweak(systemInfo),
            new FastStartupOffTweak(),

            // Guide-only Tier 3
            new DefenderGameExclusionGuideTweak(),
            new MsiModeGuideTweak(),
            new BiosChecklistGuideTweak(systemInfo)
        };

        return tweaks;
    }

    public static IReadOnlyList<string> GetProfileTweakIds(string profile) => profile.ToLowerInvariant() switch
    {
        "safe" or "safe-gamer" => new[]
        {
            "power-high-perf", "game-mode-on", "hags-on", "game-dvr-off", "windowed-opt-on",
            "mouse-accel-off", "visual-fx-performance", "transparency-off", "background-apps-off",
            "xbox-bg-off", "timer-resolution"
        },
        "competitive" or "competitive-online" => new[]
        {
            "power-high-perf", "game-mode-on", "hags-on", "game-dvr-off", "windowed-opt-on",
            "mouse-accel-off", "visual-fx-performance", "transparency-off", "background-apps-off",
            "xbox-bg-off", "timer-resolution", "mmcss-game-priority", "network-throttle-off", "nagle-off"
        },
        "max" or "max-performance" => new[]
        {
            "power-high-perf", "power-ultimate", "power-cpu-min-100", "power-pcie-aspm-off", "power-usb-suspend-off",
            "game-mode-on", "hags-on", "game-dvr-off", "windowed-opt-on", "mouse-accel-off",
            "visual-fx-performance", "transparency-off", "background-apps-off", "xbox-bg-off", "timer-resolution",
            "mmcss-game-priority", "network-throttle-off", "nagle-off", "mpo-disable", "game-bar-overlay-off",
            "delivery-optimization-off", "search-index-limited", "telemetry-reduce", "hvci-off", "vbs-registry-off"
        },
        _ => Array.Empty<string>()
    };

    public static ITweak? FindById(IEnumerable<ITweak> tweaks, string id) =>
        tweaks.FirstOrDefault(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
}
