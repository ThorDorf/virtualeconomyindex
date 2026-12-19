using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Web.Components.CurrencySelector;

namespace VirtualEconomyIndex.Web.Tests.Components.CurrencySelector;

public sealed class CurrencySelectorOptionsTests
{
    private static List<ValidationResult> Validate(params string[] codes)
    {
        var options = new CurrencySelectorOptions { CurrencyCodes = [.. codes] };
        return [.. options.Validate(new ValidationContext(options))];
    }

    [Fact]
    public void The_configuration_fragment_lists_the_thirteen_currencies_with_us_dollars_first_and_is_valid()
    {
        var path = FindFile("Configuration/Web.CurrencySelector.json");
        var configuration = new ConfigurationBuilder().AddJsonFile(path).Build();

        var options = configuration.GetSection(CurrencySelectorOptions.SectionName).Get<CurrencySelectorOptions>()!;

        Assert.Equal(
            ["USD", "EUR", "GBP", "PLN", "DKK", "SEK", "NOK", "CHF", "CAD", "AUD", "BRL", "TRY", "CNY"],
            options.CurrencyCodes);
        Assert.Empty(Validate([.. options.CurrencyCodes]));
    }

    [Fact]
    public void An_empty_list_is_invalid()
    {
        Assert.NotEmpty(Validate());
    }

    [Fact]
    public void A_list_that_does_not_start_with_us_dollars_is_invalid()
    {
        var results = Validate("EUR", "USD");

        Assert.Contains(results, result => result.ErrorMessage!.Contains("must start with USD", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("usd")]
    [InlineData("EURO")]
    [InlineData("E1R")]
    [InlineData("")]
    public void A_code_that_is_not_three_capital_letters_is_invalid(string code)
    {
        var results = Validate("USD", code);

        Assert.Contains(results, result => result.ErrorMessage!.Contains("not three capital letters", StringComparison.Ordinal));
    }

    [Fact]
    public void A_repeated_code_is_invalid()
    {
        var results = Validate("USD", "EUR", "EUR");

        Assert.Contains(results, result => result.ErrorMessage!.Contains("more than once", StringComparison.Ordinal));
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
