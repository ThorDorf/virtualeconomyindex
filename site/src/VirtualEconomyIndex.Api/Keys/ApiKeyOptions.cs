using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Api.Keys;

/// <summary>The <c>Api:FreeKey</c> configuration section: the free plan for developers and businesses.</summary>
public sealed class ApiKeyOptions
{
    public const string SectionName = "Api:FreeKey";

    /// <summary>The name of the plan in <c>api_keys.tier_name</c>.</summary>
    public const string TierName = "Free";

    /// <summary>The requests of one key per day of Coordinated Universal Time.</summary>
    [Range(1, int.MaxValue)]
    public int RequestsPerDay { get; set; }

    [Range(1, int.MaxValue)]
    public int RequestsPerMinute { get; set; }

    /// <summary>How long before a limit becomes smaller the owners of keys are told. The page and the terms promise it.</summary>
    [Range(1, 365)]
    public int NoticeDays { get; set; }

    /// <summary>How long a key that was changed by another process can still work.</summary>
    [Range(5, 3600)]
    public int KeyListSeconds { get; set; }

    /// <summary>How often the counts go to the database.</summary>
    [Range(5, 3600)]
    public int UsageFlushSeconds { get; set; }

    /// <summary>How long the account page can show a new key again.</summary>
    [Range(1, 60)]
    public int NewKeyVisibleMinutes { get; set; }

    /// <summary>A key with more requests than this on a day is a busy one: it would feel a smaller free plan.</summary>
    [Range(1, int.MaxValue)]
    public int BusyRequestsPerDay { get; set; }

    /// <summary>On how many of the last <see cref="BusyWindowDays"/> days a key must be busy to count.</summary>
    [Range(1, 365)]
    public int BusyDays { get; set; }

    [Range(1, 365)]
    public int BusyWindowDays { get; set; }

    /// <summary>With this many busy keys it is time to offer a paid plan.</summary>
    [Range(1, int.MaxValue)]
    public int PaidPlanBusyKeys { get; set; }

    /// <summary>How many keys the owner page lists, the busiest first.</summary>
    [Range(1, 1000)]
    public int OwnerListRows { get; set; }
}
