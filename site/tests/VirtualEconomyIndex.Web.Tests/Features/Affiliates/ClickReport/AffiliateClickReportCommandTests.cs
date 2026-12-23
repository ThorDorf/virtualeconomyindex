using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Web.Features.Affiliates.ClickReport;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.ClickReport;

/// <summary>Arguments and options, in the host without a database.</summary>
public sealed class AffiliateClickReportCommandTests
{
    [Fact]
    public async Task Wrong_arguments_print_the_usage_to_standard_error_and_nothing_to_standard_output()
    {
        using var factory = new HostingWebApplicationFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var command = scope.ServiceProvider.GetServices<IHostCommand>().Single(candidate => candidate.Name == "report-affiliate-clicks");
        string[][] wrongArguments =
        [
            [],
            ["--month"],
            ["--month", "2027-13"],
            ["--month", "January"],
            ["--marketplace", "alpha"],
            ["--month", "2027-01", "--marketplace"],
            ["--month", "2027-01", "--month", "2027-02"],
            ["--month", "2027-01", "--unknown", "value"],
        ];

        foreach (var arguments in wrongArguments)
        {
            using var output = new StringWriter();
            using var error = new StringWriter();
            var exitCode = await ((AffiliateClickReportCommand)command).RunAsync(arguments, output, error, CancellationToken.None);

            Assert.Equal(AffiliateClickReportCommand.WrongArgumentsExitCode, exitCode);
            Assert.Empty(output.ToString());
            Assert.StartsWith("Usage:", error.ToString(), StringComparison.Ordinal);
        }

        Assert.Equal(500, factory.Services.GetRequiredService<IOptions<AffiliateClickReportOptions>>().Value.OfferThreshold);
    }
}
