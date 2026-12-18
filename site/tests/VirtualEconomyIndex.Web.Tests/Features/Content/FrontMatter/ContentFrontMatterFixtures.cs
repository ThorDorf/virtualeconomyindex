using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.FrontMatter;

internal static class ContentFrontMatterFixtures
{
    public const string ValidDescription =
        "A description that is long enough for the search result snippet, written as two plain sentences. It stays inside the limits.";

    public static ContentFileParser Parser { get; } = new();

    public static ContentFrontMatterValidator CreateValidator(ContentFrontMatterOptions? options = null) =>
        new(Options.Create(options ?? new ContentFrontMatterOptions()));

    public static string TemplateDirectory
    {
        get
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null)
            {
                var candidate = Path.Combine(directory.FullName, "content", "_templates");
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }

                directory = directory.Parent;
            }

            throw new DirectoryNotFoundException("content/_templates was not found above the test output folder.");
        }
    }

    public static string ReadTemplate(string typeName) =>
        File.ReadAllText(Path.Combine(TemplateDirectory, typeName + ".md.template"));

    /// <summary>Fills the placeholders of a template that the validator would reject (the description length).</summary>
    public static string FillTemplate(string typeName) =>
        ReadTemplate(typeName).Replace(
            "description: \"One or two full sentences of 120 to 155 characters with no figure that changes daily.\"",
            $"description: \"{ValidDescription}\"",
            StringComparison.Ordinal);

    public static ContentFile ParseFilledTemplate(string typeName) => Parser.Parse(FillTemplate(typeName));

    public static string Document(string frontMatterLines, string body = "Body text.\n") =>
        $"---\n{frontMatterLines}\n---\n{body}";
}
