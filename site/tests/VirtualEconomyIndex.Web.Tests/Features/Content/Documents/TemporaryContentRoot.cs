namespace VirtualEconomyIndex.Web.Tests.Features.Content.Documents;

/// <summary>A temporary application folder holding a <c>content/</c> folder, deleted on dispose.</summary>
internal sealed class TemporaryContentRoot : IDisposable
{
    public TemporaryContentRoot()
    {
        ApplicationDirectory = Path.Combine(Path.GetTempPath(), "content-documents-" + Guid.NewGuid().ToString("N"));
        ContentDirectory = Path.Combine(ApplicationDirectory, "content");
        Directory.CreateDirectory(ContentDirectory);
    }

    public string ApplicationDirectory { get; }

    public string ContentDirectory { get; }

    public void Write(string relativePath, string text)
    {
        var path = Path.Combine(ContentDirectory, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    public void Dispose()
    {
        if (Directory.Exists(ApplicationDirectory))
        {
            Directory.Delete(ApplicationDirectory, recursive: true);
        }
    }
}
