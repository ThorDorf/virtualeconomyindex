using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.PageCompression;

/// <summary><c>PageCompression</c>: how pages of the output cache are compressed before they are stored there.</summary>
public sealed class PageCompressionOptions
{
    public const string SectionName = "PageCompression";

    /// <summary>False: the web server compresses each answer by itself, as before.</summary>
    public bool Enabled { get; set; }

    /// <summary>0 is fast and large, 11 is slow and small. From 10 one page takes over ten times as long as at 5.</summary>
    [Range(0, 11)]
    public int BrotliQuality { get; set; } = 5;
}
