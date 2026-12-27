using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Data.Composition.Hosting;
using VirtualEconomyIndex.Data.Composition.Migration;
using VirtualEconomyIndex.Web.Features.PageCompression;
using VirtualEconomyIndex.Web.Hosting;

// The one Program.cs of the site (architecture section 2.3). Features register themselves through module discovery;
// nothing is added here for a feature.

// First: the start and background work must not follow the server's language (the host is Danish).
HostCulture.Use();

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);
builder.AddWebHostServices();
builder.AddVirtualEconomyIndexHostDefaults();

var app = builder.Build();
HostStartupLog.LogModuleCatalogue(app.Logger, app.Services.GetRequiredService<ModuleCatalogue>());

var commandExitCode = await HostCommandRunner.TryRunAsync(app, args);
if (commandExitCode is not null)
{
    return commandExitCode.Value;
}

await app.MigrateDatabaseAtStartAsync();

app.UsePrecompressedStaticFiles();
app.UseRouting();
app.UseRequestLocalization();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.UseOutputCache();
app.UsePageCompression();

app.MapRazorPages();
app.MapVirtualEconomyIndexEndpoints();
app.MapVirtualEconomyIndexHealthEndpoints();

await app.RunAsync();
return 0;

public partial class Program;
