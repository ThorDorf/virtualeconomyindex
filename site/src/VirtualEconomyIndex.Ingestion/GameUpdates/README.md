# Steam news feed (SteamNewsFeed)

- Documentation URL: https://partner.steamgames.com/doc/webapi/isteamnews
- Terms URL: https://steamcommunity.com/dev/apiterms
- Date read: 2026-12-18
- Endpoint: `GET https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid=730&count=20&maxlength=1&format=json`
- Price unit and price basis: not applicable. This source returns news posts (title, link, publication time), never prices.

## Verify results

- (a) Endpoint documented, no key needed: confirmed on the documentation page. Documented parameters are `appid`, `count` (default 20), `maxlength`, `enddate` and `feeds`. The page lists no `format` parameter; the value `format=json` is kept as the task specifies and is not confirmed.
- (b) Response fields `appnews.newsitems[]` (`gid`, `title`, `url`, `date`, `feedname`, `feedlabel`): not verified. The documentation page does not describe the response.
- (c) Official `feedname` value (believed `steam_community_announcements`): not verified. The documentation page names no feeds.
- (d) Terms of use on automated polling: the Steam Web API Terms of Use page (last updated July 2010 as shown on the page) allows 100,000 calls per day and a personal licence for the application. It says Steam Data is retrieved "as requested by the end user" and forbids degrading Steam's performance. It does not name automated polling of a public news feed. Owner to read the terms before enabling.

Access note: the agent sandbox could not reach `api.steampowered.com` (proxy refused the connection), so no live response was recorded. The fixture `getnewsforapp-documentation-example.json` was written by hand from the documented parameters and the believed field names. It is not a live response.

## Configuration

- `Connectors:SteamNewsFeed` in `Configuration/Ingestion.SteamNewsFeed.json`: `Enabled` false. No key, cookie or `Authorization` header is ever sent. The primary handler stores no cookies (`UseCookies` false).
- `GameUpdates:Sources:<gameSlug>` gives `NewsFeedUrl` (relative to `BaseAddress`) and `OfficialFeedNames`.
