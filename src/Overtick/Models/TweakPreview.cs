namespace Overtick.Models;

public sealed class TweakPreview
{
    public required string TweakId { get; init; }
    public List<string> Actions { get; init; } = new();
    public List<string> Warnings { get; init; } = new();
    public bool WouldSkip { get; init; }
    public string? SkipReason { get; init; }
}
