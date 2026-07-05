using Overtick.Cli;
using Spectre.Console;
using Spectre.Console.Testing;

namespace Overtick.Tests;

/// <summary>
/// Tests for the <see cref="Overtick.Cli.TextEscaping"/> helper that routes dynamic
/// strings safely through Spectre.Console markup. These are the "MarkupEscape" tests
/// required by the bug fix: every bracket-containing tweak string must render via
/// escaping without throwing, intentional color tags must keep working, and round-tripping
/// must hold. (Lives in the TextEscaping/ folder but uses the Overtick.Tests namespace
/// so the <c>TextEscaping</c> class name isn't shadowed by a sub-namespace.)
/// </summary>
public class MarkupEscapeTests
{
    private static TestConsole NewConsole()
    {
        var console = new TestConsole();
        console.Profile.Width = 120;
        return console;
    }

    [Fact]
    public void Escape_Null_ReturnsEmpty()
    {
        Assert.Equal(string.Empty, TextEscaping.Escape(null));
    }

    [Fact]
    public void Escape_Empty_ReturnsEmpty()
    {
        Assert.Equal(string.Empty, TextEscaping.Escape(string.Empty));
    }

    [Fact]
    public void Escape_WithoutBrackets_ReturnsOriginal()
    {
        // Percent signs and apostrophes are NOT markup metacharacters in Spectre.Console;
        // only '[' and ']' need escaping. 1% lows must pass through unchanged.
        Assert.Equal("Lower 1% lows on loaded systems", TextEscaping.Escape("Lower 1% lows on loaded systems"));
    }

    [Theory]
    [InlineData("[NIC]", "[[NIC]]")]
    [InlineData("[Moderate]", "[[Moderate]]")]
    [InlineData("Disable [Nagle] on [NIC]", "Disable [[Nagle]] on [[NIC]]")]
    [InlineData(" brackets [a][b] ", " brackets [[a]][[b]] ")]
    [InlineData("edge[]case", "edge[[]]case")]
    public void Escape_DoublesBrackets(string input, string expected)
    {
        Assert.Equal(expected, TextEscaping.Escape(input));
    }

    [Theory]
    [InlineData("[NIC]")]
    [InlineData("[Moderate]")]
    [InlineData("Disable Nagle's [NIC] for 1% lows")]
    [InlineData("Tricky [NIC] Tweak [Moderate]")]
    [InlineData("Do NOT apply if [WSL2] or [Docker] active.")]
    public void EscapedBracketStrings_RenderWithoutThrowing(string value)
    {
        var console = NewConsole();
        var ex = Record.Exception(() => console.Write(new Markup(TextEscaping.Escape(value))));
        Assert.Null(ex);
    }

    [Theory]
    [InlineData("[NotApplied]")]
    [InlineData("[Applied]")]
    [InlineData("Enable Game Mode [NotApplied]")]
    [InlineData("Disable [NIC] thing")]
    public void UnescapedBrackets_ThrowInvalidOperationException(string value)
    {
        var console = NewConsole();
        Assert.Throws<InvalidOperationException>(() => console.Write(new Markup(value)));
    }

    [Fact]
    public void IntentionalColorTag_RendersWithoutThrowing()
    {
        // Color tags added intentionally in code must NOT be escaped and must keep working.
        var console = NewConsole();
        var ex = Record.Exception(() => console.Write(new Markup("[green]ok[/]")));
        Assert.Null(ex);
    }

    [Fact]
    public void IntentionalColorTagAroundEscapedValue_RendersWithoutThrowing()
    {
        var console = NewConsole();
        var markup = $"[green]{TextEscaping.Escape("[NIC] ok")}[/]";
        var ex = Record.Exception(() => console.Write(new Markup(markup)));
        Assert.Null(ex);
    }

    [Fact]
    public void Escape_RoundTripsAsLiteralBrackets()
    {
        // Escape doubles the brackets; the doubled form is valid markup that renders back
        // to the original literal bracket text (round-trip). ANSI is stripped by TestConsole,
        // so Output is plain text and we can assert the literal substring cleanly.
        var escaped = TextEscaping.Escape("[NIC]");
        Assert.Equal("[[NIC]]", escaped);

        var console = NewConsole();
        console.Write(new Markup(escaped));
        Assert.Contains("[NIC]", console.Output);
    }
}
