using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.Redirect;

public sealed class DeviceClassDetectorTests
{
    private const string WindowsChrome = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
    private const string AndroidPhone = "Mozilla/5.0 (Linux; Android 14; Pixel 8) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Mobile Safari/537.36";
    private const string AndroidTablet = "Mozilla/5.0 (Linux; Android 14; SM-X710) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
    private const string IPhone = "Mozilla/5.0 (iPhone; CPU iPhone OS 18_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Mobile/15E148 Safari/604.1";
    private const string IPad = "Mozilla/5.0 (iPad; CPU OS 18_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Mobile/15E148 Safari/604.1";

    [Theory]
    [InlineData(null, WindowsChrome, DeviceClass.Desktop)]
    [InlineData("?0", WindowsChrome, DeviceClass.Desktop)]
    [InlineData("?1", AndroidPhone, DeviceClass.Mobile)]
    [InlineData(null, AndroidPhone, DeviceClass.Mobile)]
    [InlineData(null, IPhone, DeviceClass.Mobile)]
    [InlineData("?0", AndroidTablet, DeviceClass.Tablet)]
    [InlineData(null, IPad, DeviceClass.Tablet)]
    [InlineData("?1", null, DeviceClass.Mobile)]
    [InlineData("?0", null, DeviceClass.Desktop)]
    [InlineData(null, null, DeviceClass.Unknown)]
    [InlineData("", "", DeviceClass.Unknown)]
    public void Derives_the_class_from_the_client_hint_and_the_user_agent(string? mobileHint, string? userAgent, DeviceClass expected)
    {
        Assert.Equal(expected, DeviceClassDetector.Detect(mobileHint, userAgent));
    }
}
