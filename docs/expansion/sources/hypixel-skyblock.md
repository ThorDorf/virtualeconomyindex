# Hypixel SkyBlock Bazaar terms record

Task: EXP-051. Date of the record: 2026-12-22. Decisions applied: DATA-1, DATA-3, DATA-5, DATA-6, URL-3, POS-6.

**Verdict: permitted with conditions.** The server publishes the Bazaar without a key. Its API policy allows advertising. The owner chose the game on 2026-12-22.

| Item | Result |
|---|---|
| Endpoint | `GET https://api.hypixel.net/v2/skyblock/bazaar`: all products in one answer, 0.5 MB compressed, checked with requests on 2026-12-22 |
| Key | None for this endpoint. Production applications are needed only for endpoints with a key |
| Policy | https://developer.hypixel.net/policies, read on 2026-12-22 with the web-fetch tool, which summarises |
| Advertising | "You must provide a free tier of access for all users, this tier may include advertising." |
| Paid access | "Any content provided from the API must be transformative if it is behind any sort of access or paywall." |
| Gambling | "Your project cannot feature any instances of betting or gambling functionality." (also POS-5) |
| Affiliation | "Your product must be clear that it is not affiliated or endorsed by Hypixel." The footer of every page of this game says so |
| Rate limit | No number for endpoints without a key. The answer carries `max-age=60` |
| Content | Per product: up to 30 best offers (`buy_summary`) and buy orders (`sell_summary`), and the amounts traded in seven days (`buyMovingWeek`, `sellMovingWeek`) |
| History | None. Older days come from SkyCofl, with its permission, see below |
| Names | https://api.hypixel.net/v2/resources/skyblock/items has them for materials. Enchantments, shards and essence have identifiers only; their names are derived from those and corrected by hand |

Conditions: one request per poll, every 15 minutes; everything on these pages stays free; no pictures of the game; the notice in the footer stays. If the server objects, `Connectors:HypixelSkyBlock:Enabled` and `DisplayEnabled` go to false the same day (DATA-6).

## Older prices: SkyCofl

**Verdict: permitted in writing, on our own pages, with a link.** SkyCofl answered the owner on 2026-12-23.

We asked: "May we show daily Bazaar prices from your history (one price per item per day, last 12 months) as graphs on our item pages, with a link to SkyCofl on each page?", saying that the site is a free price index with ads, and whether that needs the Premium+ plan.

The answer, word for word: "reference graphs for information purpose only do not require prem+, so that sounds fine with the link".

| Item | Result |
|---|---|
| Endpoint | `GET https://sky.coflnet.com/api/bazaar/{identifier}/history?start=&end=`: one row per day for a year. We store `buy`, the price of buying at once |
| Left out | A single day more than 1.5 times above or below the middle price of its five days (about 2% of all days): one odd offer, not the price. Also 271 thinly offered items whose price moved more than 50% on ten or more of the last 90 days, or more than tenfold in one |
| Rate limit | 30 requests in 10 seconds and 100 a minute (read 2026-12-23). Collected once, one request at a time |
| Link | Under each graph of this game that shows older days, and at the foot of every page |
| Not allowed | Handing the prices on. The answer covers graphs for information only, so the days stay out of the free data interface, the chart data, frames for other sites, share pictures, downloads and anything paid. `ImportedHistory:OwnPagesOnly` does this |
| Files | Never in this repository, which is public (DATA-5) |

If SkyCofl withdraws the permission, take `SkyCofl` out of `HistoryBackcast:SourcePriority` and delete its days the same day (DATA-6).
