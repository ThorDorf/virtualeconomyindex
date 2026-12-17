namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>Where item images come from (<c>Images:Mode</c>); <see cref="Placeholder"/> is the kill switch.</summary>
public enum ItemImageMode
{
    SteamHotLink,
    SelfHosted,
    Placeholder,
}
