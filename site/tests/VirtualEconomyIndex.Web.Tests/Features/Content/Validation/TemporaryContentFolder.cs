namespace VirtualEconomyIndex.Web.Tests.Features.Content.Validation;

/// <summary>A new empty folder under the system temporary folder, deleted when disposed. Test fixtures are written into it.</summary>
internal sealed class TemporaryContentFolder : IDisposable
{
    public TemporaryContentFolder()
    {
        FolderPath = Path.Combine(Path.GetTempPath(), "vei-content-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(FolderPath);
    }

    public string FolderPath { get; }

    /// <summary>Writes <paramref name="text"/> to <paramref name="relativePath"/> (forward slashes), creating the folders.</summary>
    public void AddFile(string relativePath, string text)
    {
        var fullPath = Path.Combine(FolderPath, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, text);
    }

    /// <summary>Copies every file of <paramref name="sourceFolderPath"/>, keeping its folders.</summary>
    public void CopyFrom(string sourceFolderPath)
    {
        foreach (var sourcePath in Directory.EnumerateFiles(sourceFolderPath, "*", SearchOption.AllDirectories))
        {
            var destinationPath = Path.Combine(FolderPath, Path.GetRelativePath(sourceFolderPath, sourcePath));
            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            File.Copy(sourcePath, destinationPath, overwrite: true);
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(FolderPath))
        {
            Directory.Delete(FolderPath, recursive: true);
        }
    }
}
