namespace Overtick.Models;

public sealed class TweakResult
{
    public required string TweakId { get; init; }
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public bool Skipped { get; init; }
    public string? SkipReason { get; init; }

    public static TweakResult Ok(string tweakId, string message = "Applied successfully.") =>
        new() { TweakId = tweakId, Success = true, Message = message };

    public static TweakResult Fail(string tweakId, string message) =>
        new() { TweakId = tweakId, Success = false, Message = message };

    public static TweakResult SkippedResult(string tweakId, string reason) =>
        new() { TweakId = tweakId, Success = true, Skipped = true, SkipReason = reason, Message = reason };
}
