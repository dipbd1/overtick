namespace Overtick.Models;

public sealed class TweakDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Category { get; init; }
    public RiskLevel Risk { get; init; }
    public string Description { get; init; } = string.Empty;
    public string ExpectedImpact { get; init; } = string.Empty;
    public string Caution { get; init; } = string.Empty;
    public bool Reversible { get; init; } = true;
    public bool RequiresReboot { get; init; }
    public string? SkipIf { get; init; }
    public bool GuideOnly { get; init; }
    public List<string> ProfileTags { get; init; } = new();
}

public sealed class DefinitionsFile
{
    public List<TweakDefinition> Tweaks { get; init; } = new();
}
