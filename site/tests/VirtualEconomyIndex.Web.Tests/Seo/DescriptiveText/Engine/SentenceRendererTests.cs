using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.Engine;

public sealed class SentenceRendererTests
{
    [Fact]
    public void ReplacesEveryToken()
    {
        var values = new Dictionary<string, string> { ["item"] = "AK-47 | Redline", ["price"] = "$12.34" };

        var sentence = SentenceRenderer.Render("The {item} costs {price}; {item} again.", values);

        Assert.Equal("The AK-47 | Redline costs $12.34; AK-47 | Redline again.", sentence);
    }

    [Fact]
    public void MissingValueDropsTheSentence()
    {
        var values = new Dictionary<string, string> { ["item"] = "AK-47 | Redline" };

        Assert.Null(SentenceRenderer.Render("The {item} costs {price}.", values));
    }

    [Fact]
    public void EmptyValueDropsTheSentence()
    {
        var values = new Dictionary<string, string> { ["item"] = "AK-47 | Redline", ["price"] = string.Empty };

        Assert.Null(SentenceRenderer.Render("The {item} costs {price}.", values));
    }

    [Fact]
    public void TextWithoutTokensIsKept()
    {
        Assert.Equal("No tokens { here }.", SentenceRenderer.Render("No tokens { here }.", new Dictionary<string, string>()));
    }
}
