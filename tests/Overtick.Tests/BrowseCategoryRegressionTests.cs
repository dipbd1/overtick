using Overtick.Cli;
using Overtick.Core;
using Overtick.Models;
using Spectre.Console;
using Spectre.Console.Testing;

namespace Overtick.Tests;

/// <summary>
/// Regression tests that reproduce the originally reported crash:
///   Browse Tweaks by Category -> any category -> InvalidOperationException
///   "Encountered malformed markup tag" at MainMenu.BrowseTweakListAsync (line 105).
/// The root cause was the unescaped literal "[{status}]" in the choice string being
/// parsed as a (malformed) Spectre markup tag.
/// </summary>
public class BrowseCategoryRegressionTests
{
    private static TestConsole NewConsole()
    {
        var console = new TestConsole();
        console.Profile.Width = 120;
        return console;
    }

    [Fact]
    public void ReproducesOriginalCrash_OldUnescapedChoice_ThrowsInvalidOperation()
    {
        // This is the EXACT string format MainMenu used to build before the fix:
        //   choices.Add($"{def?.Name ?? t.Id} [{status}]");
        // The literal "[NotApplied]" is parsed as a markup tag and is not a valid
        // style, so Spectre throws InvalidOperationException (the reported crash).
        var broken = $"Enable Game Mode [{TweakStatus.NotApplied}]";
        var console = NewConsole();
        Assert.Throws<InvalidOperationException>(() => console.Write(new Markup(broken)));
    }

    [Fact]
    public void Fix_EscapedChoice_RendersWithoutThrowing()
    {
        // After the fix, MainMenu builds the label via TweakChoiceLabels.TweakListChoice,
        // which escapes the name and doubles the status brackets so they render as literal.
        var fixedChoice = TweakChoiceLabels.TweakListChoice("Enable Game Mode", TweakStatus.NotApplied);
        var console = NewConsole();
        Assert.Null(Record.Exception(() => console.Write(new Markup(fixedChoice))));
        // The user-visible label still shows the literal [NotApplied] bracket decoration.
        Assert.Contains("[NotApplied]", console.Output);
    }

    [Fact]
    public void Regression_BrowseCategoryThenListTweaks_DoesNotThrow()
    {
        // Reproduces the full reported path BrowseByCategoryAsync -> BrowseTweakListAsync
        // without driving the interactive Prompt (which would block in CI). We build the
        // exact title + choice strings MainMenu now builds, for every category and every
        // tweak in that category, and render each through the Spectre markup parser on a
        // non-interactive TestConsole. Before the fix this path threw for every category.
        var defs = new DefinitionLoader().Load();
        var tweaks = TweakCatalog.CreateAll(TestData.FakeSystemInfo(), defs);
        var console = NewConsole();

        var categories = defs.Tweaks.Select(t => t.Category).Distinct().OrderBy(c => c).ToList();
        var totalTweaksExercised = 0;

        foreach (var category in categories)
        {
            var title = TweakChoiceLabels.CategoryTitle(category);
            Assert.Null(Record.Exception(() => console.Write(new Markup(title))));

            var items = tweaks.Where(t => defs.Tweaks.Any(d => d.Id == t.Id && d.Category == category)).ToList();
            var choices = new List<string>();
            foreach (var t in items)
            {
                var def = defs.Tweaks.First(d => d.Id == t.Id);
                // MainMenu calls GetStatusAsync(); a fixed representative status is used
                // here to avoid spawning powercfg/bcdedit. The crash is in markup parsing,
                // not in status resolution, so this faithfully reproduces the crash path.
                var label = TweakChoiceLabels.TweakListChoice(def.Name, TweakStatus.NotApplied);
                Assert.Null(Record.Exception(() => console.Write(new Markup(label))));
                choices.Add(label);
                totalTweaksExercised++;
            }
            choices.Add("<< Back");

            // Construct the prompt the way MainMenu.BrowseTweakListAsync does (line 105).
            Assert.Null(Record.Exception(() =>
                new SelectionPrompt<string>().Title(title).PageSize(15).AddChoices(choices)));
        }

        // Every tweak in the catalog must be exercised across the browsable categories.
        Assert.Equal(35, totalTweaksExercised);
    }
}
