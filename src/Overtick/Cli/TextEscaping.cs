using Spectre.Console;

namespace Overtick.Cli;

/// <summary>
/// Centralizes Spectre.Console markup escaping for dynamic, user/tweak-supplied text.
/// Spectre interprets '[' and ']' as markup tags, so any literal brackets in tweak
/// names, descriptions, categories, statuses, messages, IDs, and file paths must be
/// escaped before being interpolated into a renderable (Markup, Panel, PanelHeader,
/// Table cells, SelectionPrompt titles/choices, etc.). Intentional markup tags added
/// in code (e.g. "[green]...[/]") must NOT be passed through <see cref="Escape"/>.
/// </summary>
public static class TextEscaping
{
    /// <summary>
    /// Escapes a dynamic string for safe inclusion in Spectre.Console markup by
    /// doubling '[' and ']'. Returns an empty string for null/empty so callers can
    /// interpolate without null checks.
    /// </summary>
    public static string Escape(string? value) =>
        string.IsNullOrEmpty(value) ? string.Empty : Markup.Escape(value);
}
