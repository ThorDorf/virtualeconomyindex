using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.ShortCodes;

public sealed class MissingValueSentencesTests
{
    [Theory]
    [InlineData("One. Two {0}. Three.", "One. Three.")]
    [InlineData("One.\nTwo wraps\nto {0}.\nThree.", "One. Three.")]
    [InlineData("**Bold one.** Two {0} costs $1.50 more. *Three.*", "**Bold one.** *Three.*")]
    [InlineData("Has {1}. Lacks {0}.", "Has {1}.")]
    [InlineData("- One {0}\n- Two\n- Three {0}. Four.", "- Two\n- Four.")]
    [InlineData("Before.\n\nOnly {0}.\n\nAfter.", "Before.\n\n\nAfter.")]
    [InlineData("## Heading {0}\n| Cell | {0} |\n```\ncode {0}\n```", "## Heading {0}\n| Cell | {0} |\n```\ncode {0}\n```")]
    [InlineData("## Figures\n\n- One {0}\n- Two {0}\n\n## Method\n\nText.", "## Method\n\nText.")]
    [InlineData("Text.\n\n## Figures\n\n- One {0}", "Text.\n")]
    [InlineData("## Figures\n\n- One {0}\n- Two\n", "## Figures\n\n- Two\n")]
    [InlineData("## Figures\n\nOne {0}\n\n### Part\n\nText.", "## Figures\n\n\n### Part\n\nText.")]
    public void A_sentence_that_misses_a_value_is_left_out(string markdown, string expected) =>
        Assert.Equal(WithTokens(expected), MissingValueSentences.Remove(WithTokens(markdown), index => index == 0));

    private static string WithTokens(string text) =>
        text.Replace("{0}", ShortCodeScanner.Token(0), StringComparison.Ordinal).Replace("{1}", ShortCodeScanner.Token(1), StringComparison.Ordinal);
}
