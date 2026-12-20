using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.FreshnessBadge;

namespace VirtualEconomyIndex.Web.Tests.Components.FreshnessBadge;

public sealed class FreshnessBadgeViewComponentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 14, 5, 0, TimeSpan.Zero);

    private static FreshnessBadgeViewComponent Create() =>
        new(
            new DisplayFormatter(new KeyLocalizer<DisplayFormatter>(), Options.Create(new FreshnessOptions())),
            new FixedClock(Now),
            new KeyLocalizer<FreshnessBadgeViewComponent>());

    private static FreshnessBadgeViewModel Model(IViewComponentResult result) =>
        Assert.IsType<FreshnessBadgeViewModel>(Assert.IsType<ViewViewComponentResult>(result).ViewData!.Model);

    [Theory]
    [InlineData(4, "fresh", "Fresh", false)]
    [InlineData(15, "ageing", "Ageing", false)]
    [InlineData(360, "stale", "Stale", true)]
    public void The_level_is_read_from_the_clock_and_the_default_thresholds(int ageInMinutes, string levelClass, string label, bool isStale)
    {
        var model = Model(Create().Invoke(Now.AddMinutes(-ageInMinutes)));

        Assert.Equal(levelClass, model.LevelClass);
        Assert.Equal(label, model.Label);
        Assert.Equal(isStale, model.IsStale);
        Assert.True(model.ShowTime);
    }

    [Fact]
    public void Show_time_false_is_passed_through()
    {
        var model = Model(Create().Invoke(Now.AddMinutes(-4), showTime: false));

        Assert.False(model.ShowTime);
        Assert.Equal(Now.AddMinutes(-4), model.ObservedAt);
    }

    [Fact]
    public void Rejects_a_missing_formatter_and_clock()
    {
        var localizer = new KeyLocalizer<FreshnessBadgeViewComponent>();
        var formatter = new DisplayFormatter(new KeyLocalizer<DisplayFormatter>(), Options.Create(new FreshnessOptions()));

        Assert.Throws<ArgumentNullException>(() => new FreshnessBadgeViewComponent(null!, new FixedClock(Now), localizer));
        Assert.Throws<ArgumentNullException>(() => new FreshnessBadgeViewComponent(formatter, null!, localizer));
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : IDisplayClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);

        public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(System.Globalization.CultureInfo.InvariantCulture, name, arguments));

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
