using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;

namespace VirtualEconomyIndex.Web.Tests.Hosting;

/// <summary>The site starts on a server with a decimal comma, such as the Danish production host.</summary>
public sealed class HostCultureTests
{
    [Fact]
    public void Every_configured_limit_can_be_read_with_a_decimal_comma()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("da-DK");
        var folder = Path.GetDirectoryName(typeof(Program).Assembly.Location)!;
        var limits = Directory.GetFiles(folder, "VirtualEconomyIndex.*.dll")
            .Where(path => !Path.GetFileName(path).Contains(".Tests", StringComparison.Ordinal))
            .SelectMany(path => Assembly.Load(AssemblyName.GetAssemblyName(path)).GetTypes())
            .SelectMany(type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .SelectMany(property => property.GetCustomAttributes<RangeAttribute>())
            .Where(limit => limit.OperandType == typeof(decimal))
            .ToList();

        Assert.NotEmpty(limits);
        Assert.All(limits, limit => limit.IsValid(1m));
    }
}
