namespace VirtualEconomyIndex.Web.Features.Content.FrontMatter;

/// <summary>A content file cannot be split or its front matter cannot be read; <see cref="Key"/> names the front matter key at fault.</summary>
public sealed class ContentFormatException : Exception
{
    public ContentFormatException()
        : this(string.Empty, "The content file is malformed.")
    {
    }

    public ContentFormatException(string message)
        : this(string.Empty, message)
    {
    }

    public ContentFormatException(string message, Exception innerException)
        : base(message, innerException)
    {
        Key = string.Empty;
    }

    public ContentFormatException(string key, string message)
        : base(string.IsNullOrEmpty(key) ? message : $"Front matter key '{key}': {message}")
    {
        Key = key;
    }

    /// <summary>The front matter key at fault, or an empty string when the whole block is at fault.</summary>
    public string Key { get; }
}
