using Microsoft.Extensions.Configuration;

namespace VirtualEconomyIndex.Data.Queries;

/// <summary>Loads the two configuration fragments as the build copied them next to the test assembly.</summary>
internal static class QueryConfigurationFiles
{
    public static IConfigurationRoot Build()
    {
        return new ConfigurationBuilder()
            .AddJsonFile(Locate("Data.Queries.json"), optional: false)
            .AddJsonFile(Locate("Data.Plans.json"), optional: false)
            .Build();
    }

    private static string Locate(string fileName)
    {
        var found = Directory.EnumerateFiles(AppContext.BaseDirectory, fileName, SearchOption.AllDirectories).FirstOrDefault();
        return found ?? throw new FileNotFoundException($"{fileName} was not copied to the test output folder.");
    }
}
