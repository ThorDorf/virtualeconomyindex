namespace VirtualEconomyIndex.Web.Tests.Features.Content.Documents;

public sealed class ContentBodyViewTests
{
    [Fact]
    public void The_content_body_partial_writes_no_raw_html_of_its_own()
    {
        var text = File.ReadAllText(FindWebFile("Pages/EditorialSupport/_ContentBody.cshtml"));

        Assert.DoesNotContain("Html.Raw", text, StringComparison.Ordinal);
        Assert.DoesNotContain("HtmlString", text, StringComparison.Ordinal);
        Assert.Contains("@htmlSegment.Html", text, StringComparison.Ordinal);
        Assert.Contains("AdvertisingSlotName.InContent", text, StringComparison.Ordinal);
    }

    private static string FindWebFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "VirtualEconomyIndex.Web", relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }
}
