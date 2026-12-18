namespace VirtualEconomyIndex.Web.Tests.Components.ThemeSwitch;

public sealed class ThemeSwitchStyleTests
{
    [Fact]
    public void The_block_is_hidden_until_the_script_marks_it_ready_and_keeps_its_space()
    {
        var css = File.ReadAllText(FindFile("Styles/components/theme-switch.css"));

        Assert.Contains(".theme-switch:not([data-ready])", css, StringComparison.Ordinal);
        Assert.Contains("visibility: hidden;", css, StringComparison.Ordinal);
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
