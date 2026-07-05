using Overtick.Models;

namespace Overtick.Cli;

/// <summary>
/// Builds the exact choice/title strings that <see cref="MainMenu"/> feeds into
/// Spectre.Console prompts, with all dynamic text routed through <see cref="TextEscaping"/>.
/// Centralizing the format here keeps prompt construction consistent between the app
/// and the tests that reproduce the browse-category crash path.
/// </summary>
public static class TweakChoiceLabels
{
    /// <summary>
    /// Label used in the per-category tweak list, e.g. "Enable Game Mode [NotApplied]".
    /// The status brackets are intentional *literal* display characters, so they are
    /// doubled to prevent Spectre from parsing them as a markup tag (the original crash).
    /// </summary>
    public static string TweakListChoice(string name, TweakStatus status) =>
        $"{TextEscaping.Escape(name)} [[{TextEscaping.Escape(status.ToString())}]]";

    /// <summary>Escaped category name used as a selection-prompt choice.</summary>
    public static string CategoryChoice(string category) => TextEscaping.Escape(category);

    /// <summary>Title shown above the per-category tweak list.</summary>
    public static string CategoryTitle(string category) => $"Category: {TextEscaping.Escape(category)}";

    /// <summary>Label used in the custom multi-selection list, e.g. "Enable Game Mode (Safe)".</summary>
    public static string CustomSelectionChoice(string name, RiskLevel risk) =>
        $"{TextEscaping.Escape(name)} ({risk})";
}
