namespace Overtick.Models;

public interface ITweak
{
    string Id { get; }
    bool RequiresReboot { get; }
    Task<TweakStatus> GetStatusAsync();
    Task<TweakPreview> PreviewAsync();
    Task<TweakResult> ApplyAsync(IProgress<string>? log = null);
    Task<TweakResult> RevertAsync();
}
