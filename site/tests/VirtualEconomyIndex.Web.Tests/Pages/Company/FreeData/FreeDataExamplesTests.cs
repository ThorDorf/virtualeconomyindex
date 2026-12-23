using System.Text.Json;
using System.Text.Json.Serialization;
using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Api.Endpoints.Indexes;
using VirtualEconomyIndex.Api.Endpoints.Items;
using VirtualEconomyIndex.Web.Pages.Company.FreeData;

namespace VirtualEconomyIndex.Web.Tests.Pages.Company.FreeData;

/// <summary>The examples on the documentation page name exactly the members of the real answers.</summary>
public sealed class FreeDataExamplesTests
{
    private static readonly JsonSerializerOptions Strict = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
    };

    [Fact]
    public void Every_example_reads_as_the_real_answer()
    {
        Assert.NotEmpty(JsonSerializer.Deserialize<ApiResponse<ItemAnswer>>(FreeDataExamples.Item, Strict)!.Data.Variants);
        Assert.NotEmpty(JsonSerializer.Deserialize<ApiResponse<ItemHistoryAnswer>>(FreeDataExamples.ItemHistory, Strict)!.Data.Closes);
        Assert.NotEmpty(JsonSerializer.Deserialize<ApiResponse<IndexValuesAnswer>>(FreeDataExamples.IndexValues, Strict)!.Data.Closes);
    }
}
