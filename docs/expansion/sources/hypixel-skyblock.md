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
| History | None. Older prices exist at sky.coflnet.com, whose page asks commercial products to subscribe to its paid plan (read 2026-12-22). Not used |
| Names | https://api.hypixel.net/v2/resources/skyblock/items has them for materials. Enchantments, shards and essence have identifiers only; their names are derived from those and corrected by hand |

Conditions: one request per poll, every 15 minutes; everything on these pages stays free; no pictures of the game; the notice in the footer stays. If the server objects, `Connectors:HypixelSkyBlock:Enabled` and `DisplayEnabled` go to false the same day (DATA-6).
