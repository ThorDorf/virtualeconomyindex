using System.Text.Json;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared.ItemSuggestions;

internal static class SuggestionJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}
