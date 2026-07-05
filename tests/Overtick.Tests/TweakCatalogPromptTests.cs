using Overtick.Cli;
using Overtick.Core;
using Overtick.Models;
using Spectre.Console;
using Spectre.Console.Testing;

namespace Overtick.Tests;

/// <summary>
/// Builds the exact Spectre.Console SelectionPrompt choice/title strings that
/// <c>MainMenu</c> builds, for every tweak and every category in the catalog, and
/// asserts they render as valid markup (no InvalidOperationException). This is the
/// "TweakCatalogTests" prompt-construction suite required by the bug fix.
/// </summary>
public class TweakCatalogPromptTests
{
    private static DefinitionsFile LoadDefinitions() => new DefinitionLoader().Load();

    private static IReadOnlyList<ITweak> CreateCatalog() =>
        TweakCatalog.CreateAll(TestData.FakeSystemInfo(), LoadDefinitions());

    private static TestConsole NewConsole()
    {
        var console = new TestConsole();
        console.Profile.Width = 120;
        return console;
    }

    [Fact]
    public void Catalog_HasAll35TweaksAndEveryDefinitionResolves()
    {
        var tweaks = CreateCatalog();
        var defs = LoadDefinitions();

        Assert.Equal(35, tweaks.Count);
        foreach (var t in tweaks)
            Assert.Contains(defs.Tweaks, d => d.Id == t.Id);
    }

    [Fact]
    public void EveryTweakListChoiceLabel_RendersForAllStatuses()
    {
        var tweaks = CreateCatalog();
        var defs = LoadDefinitions();
        var statuses = Enum.GetValues<TweakStatus>();
        var console = NewConsole();

        foreach (var t in tweaks)
        {
            var def = defs.Tweaks.First(d => d.Id == t.Id);
            foreach (var status in statuses)
            {
                var label = TweakChoiceLabels.TweakListChoice(def.Name, status);
                var ex = Record.Exception(() => console.Write(new Markup(label)));
                Assert.Null(ex);
            }
        }
    }

    [Fact]
    public void EveryCategoryTitleAndChoice_Renders()
    {
        var defs = LoadDefinitions();
        var categories = defs.Tweaks.Select(t => t.Category).Distinct().OrderBy(c => c).ToList();
        var console = NewConsole();

        Assert.NotEmpty(categories);
        foreach (var category in categories)
        {
            var choice = TweakChoiceLabels.CategoryChoice(category);
            var title = TweakChoiceLabels.CategoryTitle(category);
            Assert.Null(Record.Exception(() => console.Write(new Markup(choice))));
            Assert.Null(Record.Exception(() => console.Write(new Markup(title))));
        }
    }

    [Fact]
    public void EveryCustomSelectionLabel_RendersForAllRiskLevels()
    {
        var tweaks = CreateCatalog();
        var defs = LoadDefinitions();
        var risks = Enum.GetValues<RiskLevel>();
        var console = NewConsole();

        foreach (var t in tweaks)
        {
            var def = defs.Tweaks.First(d => d.Id == t.Id);
            foreach (var risk in risks)
            {
                var label = TweakChoiceLabels.CustomSelectionChoice(def.Name, risk);
                Assert.Null(Record.Exception(() => console.Write(new Markup(label))));
            }
        }
    }

    [Fact]
    public void BuildingFullSelectionPrompt_ForAllTweaks_DoesNotThrow()
    {
        var tweaks = CreateCatalog();
        var defs = LoadDefinitions();
        var console = NewConsole();

        var choices = tweaks.Select(t =>
        {
            var def = defs.Tweaks.First(d => d.Id == t.Id);
            return TweakChoiceLabels.TweakListChoice(def.Name, TweakStatus.NotApplied);
        }).ToList();

        // Construct the prompt exactly the way MainMenu.BrowseTweakListAsync does (line 105).
        var buildEx = Record.Exception(() =>
            new SelectionPrompt<string>()
                .Title(TweakChoiceLabels.CategoryTitle("Advanced"))
                .PageSize(15)
                .AddChoices(choices));
        Assert.Null(buildEx);

        // The prompt stores choices as markup; render each one through the parser to prove
        // the exact strings Spectre would tokenize are valid (the path that crashed).
        foreach (var c in choices)
            Assert.Null(Record.Exception(() => console.Write(new Markup(c))));
    }
}
