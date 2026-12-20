using System.Net;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.Redirect;

public sealed class DailySaltedAddressHasherTests
{
    private static readonly IPAddress Address = IPAddress.Parse("203.0.113.7");

    [Fact]
    public void Hashes_are_stable_within_a_day_and_differ_between_addresses()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2027, 3, 10, 0, 0, 0, TimeSpan.Zero));
        var hasher = new DailySaltedAddressHasher(time);

        var first = hasher.Hash(Address);
        time.Advance(TimeSpan.FromHours(23) + TimeSpan.FromMinutes(59));
        var sameDay = hasher.Hash(Address);
        var other = hasher.Hash(IPAddress.Parse("203.0.113.8"));

        Assert.Equal(first, sameDay);
        Assert.NotEqual(first, other);
        Assert.Matches("^[0-9a-f]{64}$", first);
        // The raw address never appears; "203" alone would match random hex digits in about 1.5 % of runs.
        Assert.DoesNotContain(Address.ToString(), first, StringComparison.Ordinal);
    }

    [Fact]
    public void The_salt_is_replaced_at_midnight_coordinated_universal_time()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2027, 3, 10, 23, 59, 59, TimeSpan.Zero));
        var hasher = new DailySaltedAddressHasher(time);

        var before = hasher.Hash(Address);
        time.Advance(TimeSpan.FromSeconds(1));
        var after = hasher.Hash(Address);

        Assert.NotEqual(before, after);
    }

    [Fact]
    public void Two_hashers_use_different_random_salts()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2027, 3, 10, 12, 0, 0, TimeSpan.Zero));

        Assert.NotEqual(new DailySaltedAddressHasher(time).Hash(Address), new DailySaltedAddressHasher(time).Hash(Address));
    }

    [Fact]
    public void An_address_mapped_to_version_6_hashes_like_the_version_4_address()
    {
        var hasher = new DailySaltedAddressHasher(new FakeTimeProvider(new DateTimeOffset(2027, 3, 10, 12, 0, 0, TimeSpan.Zero)));

        Assert.Equal(hasher.Hash(Address), hasher.Hash(Address.MapToIPv6()));
        Assert.Matches("^[0-9a-f]{64}$", hasher.Hash(null));
    }
}
