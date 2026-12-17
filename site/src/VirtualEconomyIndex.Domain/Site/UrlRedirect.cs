namespace VirtualEconomyIndex.Domain.Site;

public sealed class UrlRedirect
{
    public int Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string FromPath { get; set; } = string.Empty;
    public string? ToPath { get; set; }
    public short StatusCode { get; set; }
    public string Reason { get; set; } = string.Empty;
}
