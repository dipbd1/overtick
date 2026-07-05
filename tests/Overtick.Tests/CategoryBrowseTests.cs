using Overtick.Cli;
using Overtick.Core;
using Overtick.Models;
using Spectre.Console;
using Spectre.Console.Testing;

namespace Overtick.Tests;

/// <summary>
/// Simulates browsing each category (Power, Gaming, Network, Graphics, Privacy, Advanced)
/// the way <c>MainMenu.BrowseByCategoryAsync</c> + <c>BrowseTweakListAsync</c> do, and
/// asserts the per-category prompt construction succeeds. Aggregated across all categories
/// this exercises all 35 tweaks.
/// </summary>
public class CategoryBrowseTests
{
    private static TestConsole NewConsole()
    {
        var console = new TestConsole();
        console.Profile.Width = 120;
        return console;
    }

    private static (DefinitionsFile Defs, IReadOnlyList<ITweak> Tweaks) Load()
    {
        var defs = new DefinitionLoader().Load();
        var tweaks = TweakCatalog.CreateAll(TestData.FakeSystemInfo(), defs);
        return (defs, tweaks);
    }

    [Theory]
    [InlineData("Power")]
    [InlineData("Gaming")]
    [InlineData("Network")]
    [InlineData("Graphics")]
    [InlineData("Privacy")]
    [InlineData("Advanced")]
    public void BrowseCategory_BuildingTweakListPrompt_Succeeds(string category)
    {
        var (defs, tweaks) = Load();
        var items = tweaks.Where(t => defs.Tweaks.Any(d => d.Id == t.Id && d.Category == category)).ToList();
        Assert.NotEmpty(items);

        var console = NewConsole();
        var title = TweakChoiceLabels.CategoryTitle(category);
        Assert.Null(Record.Exception(() => console.Write(new Markup(title))));

        var choices = new List<string>();
        foreach (var t in items)
        {
            var def = defs.Tweaks.First(d => d.Id == t.Id);
            // MainMenu calls GetStatusAsync() per tweak; we substitute every status enum
            // value to be thorough while avoiding powercfg/bcdedit process spawns in tests.
            foreach (var status in Enum.GetValues<TweakStatus>())
            {
                var label = TweakChoiceLabels.TweakListChoice(def.Name, status);
                Assert.Null(Record.Exception(() => console.Write(new Markup(label))));
            }
            choices.Add(TweakChoiceLabels.TweakListChoice(def.Name, TweakStatus.NotApplied));
        }
        choices.Add("<< Back");

        // Constructing the prompt the way MainMenu does must not throw.
        var ex = Record.Exception(() =>
            new SelectionPrompt<string>().Title(title).PageSize(15).AddChoices(choices));
        Assert.Null(ex);
    }

    [Fact]
    public void BrowseAllCategories_CoversAll35Tweaks()
    {
        var (defs, tweaks) = Load();
        var categories = defs.Tweaks.Select(t => t.Category).Distinct().ToHashSet();

        Assert.Equal(35, tweaks.Count);
        foreach (var t in tweaks)
        {
            var def = defs.Tweaks.First(d => d.Id == t.Id);
            Assert.Contains(def.Category, categories);
        }
    }
}
