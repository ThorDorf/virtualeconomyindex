namespace VirtualEconomyIndex.Web.Tests.Components.CurrencySelector;

public sealed class CurrencySelectorStyleTests
{
    [Fact]
    public void The_block_is_hidden_until_the_script_marks_it_ready_and_keeps_its_space()
    {
        var css = File.ReadAllText(FindFile("Styles/components/currency-selector.css"));

        Assert.Contains(".currency-selector:not([data-ready])", css, StringComparison.Ordinal);
        Assert.Contains("visibility: hidden;", css, StringComparison.Ordinal);
    }

    [Fact]
    public void A_converted_amount_is_an_inline_block_so_that_its_minimum_width_applies()
    {
        var css = File.ReadAllText(FindFile("Styles/components/currency-selector.css"));

        Assert.Contains("[data-currency-converted] {\n  display: inline-block;", css.Replace("\r\n", "\n", StringComparison.Ordinal), StringComparison.Ordinal);
    }

    private static string FindFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "site", "src", "VirtualEconomyIndex.Web", relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }
}
