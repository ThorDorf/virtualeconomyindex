using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Composition.Commands;

namespace VirtualEconomyIndex.Data.Tests.Composition.Commands;

public sealed class HostCommandRunnerTests
{
    [Fact]
    public async Task No_arguments_return_null()
    {
        var command = new RecordingHostCommand("probe", 0);
        using var host = BuildHost(command);

        Assert.Null(await HostCommandRunner.TryRunAsync(host, []));
        Assert.Null(command.ReceivedArguments);
    }

    [Theory]
    [InlineData("probe")]
    [InlineData("-probe")]
    [InlineData("/probe")]
    public async Task A_first_argument_without_the_double_dash_returns_null(string firstArgument)
    {
        var command = new RecordingHostCommand("probe", 0);
        using var host = BuildHost(command);

        Assert.Null(await HostCommandRunner.TryRunAsync(host, [firstArgument]));
        Assert.Null(command.ReceivedArguments);
    }

    [Theory]
    [InlineData("--unknown")]
    [InlineData("--Probe")]
    [InlineData("--urls")]
    public async Task An_unregistered_name_returns_null(string firstArgument)
    {
        var command = new RecordingHostCommand("probe", 0);
        using var host = BuildHost(command);

        Assert.Null(await HostCommandRunner.TryRunAsync(host, [firstArgument, "http://localhost:5080"]));
        Assert.Null(command.ReceivedArguments);
    }

    [Fact]
    public async Task A_registered_name_runs_the_command_with_the_remaining_arguments_and_returns_its_exit_code()
    {
        var command = new RecordingHostCommand("probe", 7);
        var other = new RecordingHostCommand("other", 0);
        using var host = BuildHost(command, other);

        var exitCode = await HostCommandRunner.TryRunAsync(host, ["--probe", "first", "--second"]);

        Assert.Equal(7, exitCode);
        Assert.Equal(["first", "--second"], command.ReceivedArguments);
        Assert.Null(other.ReceivedArguments);
    }

    [Fact]
    public async Task A_command_without_further_arguments_gets_an_empty_list()
    {
        var command = new RecordingHostCommand("probe", 0);
        using var host = BuildHost(command);

        Assert.Equal(0, await HostCommandRunner.TryRunAsync(host, ["--probe"]));
        Assert.NotNull(command.ReceivedArguments);
        Assert.Empty(command.ReceivedArguments);
    }

    [Fact]
    public async Task Duplicate_names_throw()
    {
        using var host = BuildHost(new RecordingHostCommand("probe", 0), new RecordingHostCommand("probe", 1));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => HostCommandRunner.TryRunAsync(host, ["--probe"]));

        Assert.Contains("'probe'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_migrate_command_is_registered_as_a_scoped_host_command_by_its_module()
    {
        var services = new ServiceCollection();

        new MigrateHostCommandModule().Register(services, new ConfigurationBuilder().Build(), new HostApplicationBuilder().Environment);

        var descriptor = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IHostCommand));
        Assert.Equal(typeof(MigrateHostCommand), descriptor.ImplementationType);
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
        Assert.Equal("migrate", MigrateHostCommand.CommandName);
    }

    [Fact]
    public void The_migrate_command_module_is_found_by_discovery()
    {
        var catalogue = ModuleCatalogue.Load([typeof(MigrateHostCommandModule).Assembly]);

        Assert.Contains(typeof(MigrateHostCommandModule), catalogue.ModuleTypes);
    }

    private static IHost BuildHost(params IHostCommand[] commands)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        foreach (var command in commands)
        {
            builder.Services.AddScoped(_ => command);
        }

        return builder.Build();
    }
}
