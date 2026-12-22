using VirtualEconomyIndex.Web.Seo.LaunchChecklist;

namespace VirtualEconomyIndex.Web.Tests.Seo.LaunchChecklist;

public sealed class LaunchCheckHostCommandTests
{
    [Theory]
    [InlineData(LaunchCheckOutcome.Pass, 0, "PASS first: detail")]
    [InlineData(LaunchCheckOutcome.Manual, 0, "MANUAL first: detail")]
    [InlineData(LaunchCheckOutcome.Fail, 1, "FAIL first: detail")]
    public async Task The_exit_code_is_1_when_a_check_failed_and_manual_lines_are_printed(LaunchCheckOutcome outcome, int exitCode, string line)
    {
        var (code, output) = await RunAsync(new FixedCheck(_ => new LaunchCheckResult("first", outcome, "detail")), "https://virtualeconomyindex.com");

        Assert.Equal(exitCode, code);
        Assert.Contains(line, output, StringComparison.Ordinal);
        Assert.Contains("MANUAL SearchConsole:", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_request_that_fails_is_a_failed_check_and_the_other_checks_still_run()
    {
        var (code, output) = await RunAsync(new FixedCheck(_ => throw new HttpRequestException("no route")), "https://virtualeconomyindex.com");

        Assert.Equal(1, code);
        Assert.Contains("FAIL first: no route", output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData]
    [InlineData("not-an-address")]
    [InlineData("https://virtualeconomyindex.com/cs2/")]
    [InlineData("https://virtualeconomyindex.com", "--unknown")]
    public async Task Wrong_arguments_print_the_usage_and_exit_2(params string[] arguments)
    {
        var (code, output) = await RunAsync(new FixedCheck(_ => throw new InvalidOperationException("must not run")), arguments);

        Assert.Equal(2, code);
        Assert.StartsWith("Usage:", output, StringComparison.Ordinal);
    }

    private static async Task<(int ExitCode, string Output)> RunAsync(ILaunchCheck check, params string[] arguments)
    {
        var command = new LaunchCheckHostCommand([check], new UnusedHttpClientFactory(), new LaunchCheckRunSettings());
        using var output = new StringWriter();
        var exitCode = await command.RunAsync(arguments, output, CancellationToken.None);
        return (exitCode, output.ToString());
    }

    private sealed class FixedCheck(Func<Uri, LaunchCheckResult> run) : ILaunchCheck
    {
        public string Name => "first";

        public Task<LaunchCheckResult> RunAsync(HttpClient client, Uri origin, CancellationToken cancellationToken) => Task.FromResult(run(origin));
    }

    private sealed class UnusedHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new StubOriginHandler(_ => null));
    }
}
