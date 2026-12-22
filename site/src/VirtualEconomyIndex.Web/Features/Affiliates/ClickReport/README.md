# Affiliate click report

```
dotnet run --project site/src/VirtualEconomyIndex.Web -- --report-affiliate-clicks --month 2027-01 [--marketplace white-market]
```

Reads `affiliate_clicks` for one month in Coordinated Universal Time and writes CSV to standard output: `marketplace,dimension,value,count`. The dimension `total` holds `clicks` and `estimated_visitors`; the others (`is_affiliate_link`, `placement`, `page_type`, `country_code`, `device_class`) split the same clicks. The last section lists the marketplaces above `Affiliates:ClickReport:OfferThreshold` (500). Exit codes: 0 success, 1 unknown marketplace, 2 wrong arguments.

- The host's console log also goes to standard output. For a clean file, set `Logging__Console__LogLevel__Default=None` when running the command.
- `estimated_visitors` counts distinct address hashes per day and adds the days up. The salt of the hash changes daily and when the application restarts, so the number is an estimate and usually too high.
- `AffiliateClickSummary.GetMonthlyClicksAsync` gives other features the clicks of one marketplace in a month.
