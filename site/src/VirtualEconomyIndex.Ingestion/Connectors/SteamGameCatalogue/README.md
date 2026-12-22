# Steam game catalogue

Builds the item list of Rust (252490), Dota 2 (570) and Team Fortress 2 (440) from the public listing `GET market/search/render/`. It reads no prices; `SteamCommunityMarket` does.

- Documentation: none published. Source record: `docs/expansion/sources/steam-community-market-games.md`. Risk class 3 (grey, DATA-4): off until the owner decides, first to be switched off on a complaint.
- Terms: https://store.steampowered.com/subscriber_agreement/ (see the source record; it forbids bots and commercial use).
- Kill switches: `Connectors:SteamGameCatalogue:Enabled` for all, `Connectors:SteamGameCatalogue:Games:<slug>:Enabled` per game. Both must be on. All ship off.
- HTTP client: the one of `SteamCommunityMarket`, so rate limit (1 request per 15 seconds), pause after HTTP 429 or 403, base address and "no cookies" are shared with the price crawler.
- A pass: read offset 0, then `NextOffset` until it is null. The calling job saves the offset in `job_state`. The next offset follows the rows received, not the page size asked for.

## Verify results

No request was sent to Steam (project rule), so nothing here is verified against a live response:

- The response shape is that of `docs/08-data-sources-and-compliance.md` section 2.10 plus `asset_description` (`type`, `icon_url`, `name_color`).
- `type` texts: Valve's documentation shows `Level 10 Shield` for Team Fortress 2 (https://partner.steamgames.com/doc/features/inventory/economy/GetAssetClassInfo, stored copy of 2026-10-17). The texts for Rust and Dota 2 are not verified.
- Class tags: no source shows tags in this listing, so none are read.
- Page size: a third-party tool (https://apify.com/fetch_cat/steam-community-market-scraper.md, read 2026-12-22) allows at most 10 rows per page. If Steam caps `count` at 10, a pass is ten times longer: a game of 10,000 items would take over 4 hours of continuous requests at 1 per 15 seconds, and several days in 45-second job steps. Check on the first live run.

The fixtures are built by hand to that shape and are **not live responses**.
