# Steam Community Market games: source record (Rust, Dota 2, Team Fortress 2)

Task: EXP-002. Date of the record: 2026-12-18. Decisions applied: DATA-1, DATA-3, DATA-4, DATA-5, DATA-6, POS-5.

**Verdict.** Steam Community Market: permitted as a grey source (risk class 3) at one pass every 12 hours per game, own kill switch per game. Skinport: **no for now** for all three games, because its documentation does not list any `app_id` other than 730; it becomes "yes" only when a recorded response for the game proves support. DMarket: not yet connected. backpack.tf and prices.tf: not used.

## How this record was made

- WebFetch and WebSearch on 2026-12-18. The sandbox proxy blocks most websites; the fetch tool serves stored copies, whose dates are given below. Where a page could not be read the result says "not verified" with the reason. Nothing was guessed. No request was made to a marketplace endpoint.

## Sources read

| Source | URL | Read on | Result |
|---|---|---|---|
| Steam Subscriber Agreement | https://store.steampowered.com/subscriber_agreement/ | 2026-12-18 (stored copy of 2026-12-17) | Last updated 10 September 2026. Section 2.A: licence for "personal, non-commercial use". Section 2.G: no exploiting the Content and Services "for any commercial purpose". Section 4.C: no "scripts, bots, macros, or other non-human-controlled systems". Unchanged in substance from `docs/08` section 2.10. |
| Skinport documentation, `/v1/items` | https://docs.skinport.com/items | 2026-12-18 | `app_id` is "the game's app ID", default 730. No other value is listed. 8 requests per 5 minutes shared with `/v1/sales/history`, cached 5 minutes, `Accept-Encoding: br` required, no authorisation. Same as `docs/08` section 2.3. |

## Owner permission (step 2)

- `docs/tasks/done/OWN-012.md`: the owner wrote "We have gotten approval from all the sources to use their data for our site."
- `docs/expansion/owner-permissions.md`, row dated 2026-12-18: "Counter-Strike 2 launch marketplaces (OWN-012)", answer "Approved use of their data on the site". The row names the marketplaces by the launch list and states no limit to Counter-Strike 2; no other document records one.
- **Result: no marketplace limited its permission to Counter-Strike 2, as far as the records show.** Caveat: the row's title says "Counter-Strike 2 launch marketplaces", and the individual replies are not in the repository. Steam Community Market never replied in writing (it is grey and tolerated, not permitted in writing: `docs/08` section 2.10), so for Steam the owner's row is not a licence. The owner should confirm that Skinport's reply was not limited to Counter-Strike 2 before Skinport is enabled for any of these games.

## Per game and per source

| Game | Application | Source | Endpoint and game key | Supports the game | Risk class | Pass interval | Date |
|---|---|---|---|---|---|---|---|
| Rust | 252490 | Steam Community Market | `https://steamcommunity.com/market/search/render/?appid=252490&norender=1&start=<offset>&count=100&sort_column=name&sort_dir=asc&currency=1` | **Yes** (same endpoint, `appid` parameter, as in `SteamCommunityMarketConnector`). Response shape for this game: not verified, no request made; EXP-003 records the fixture. | 3 (grey) | One pass every 43200 seconds (12 hours), own kill switch `Connectors:SteamCommunityMarket:Games:Rust:Enabled` (name to be fixed by EXP-003/EXP-004), 1 request per 15 seconds shared | 2026-12-18 |
| Dota 2 | 570 | Steam Community Market | same, `appid=570` | **Yes** (same remarks) | 3 (grey) | 43200 seconds, own kill switch | 2026-12-18 |
| Team Fortress 2 | 440 | Steam Community Market | same, `appid=440` | **Yes** (same remarks) | 3 (grey) | 43200 seconds, own kill switch | 2026-12-18 |
| Rust | 252490 | Skinport | `https://api.skinport.com/v1/items?app_id=252490&currency=USD&tradable=false` | **No** (not verified: the documentation lists no value except 730) | 2 | Not enabled; if proven, the existing 5-minute interval of `docs/08` section 2.3 | 2026-12-18 |
| Dota 2 | 570 | Skinport | `...?app_id=570...` | **No** (same) | 2 | Not enabled | 2026-12-18 |
| Team Fortress 2 | 440 | Skinport | `...?app_id=440...` | **No** (same) | 2 | Not enabled | 2026-12-18 |
| all three | 252490, 570, 440 | DMarket | not yet connected (`connector:DMarket` is ING-012, phase 2) | not yet connected | not yet assessed | not yet assessed | 2026-12-18 |

The "No" for Skinport means "not usable until proven", not "Skinport refuses". A web search on 2026-12-18 found no Skinport page stating that these applications are supported (only third-party pages). To turn a "No" into "Yes", one recorded `/v1/items?app_id=<id>&currency=USD` response per game that returns items of that game is needed; the existing connector already sends the source game key as `app_id`, so only configuration is needed after that. A follow-up task or the owner's single approved call can do it.

## Verify cells of `docs/08` section 4 (first row) and section 2.10/2.3, as they apply here

| Item | Result |
|---|---|
| Same `search/render` crawler works with application identifiers 252490, 570, 440 | Endpoint shape accepts `appid`; confirmed in the code only. **not verified live**: no request to Steam was made (project rule, DATA-4: observation only, never probing). EXP-003 records fixtures. |
| Steam: permitted in writing | **No.** Subscriber Agreement forbids commercial use and bots (read 2026-12-18). Grey, tolerated; first source switched off on a complaint (DATA-4). Display must not be required by any page or index of these games. |
| Steam request ceiling | **not verified**: no published limit; not probed. We use 1 request per 15 seconds and a pass every 12 hours per game, so the three games add three passes per 12 hours. |
| Skinport `app_id` parameter supports Rust, Dota 2, Team Fortress 2 | **not verified**: documentation lists only the default 730. Treated as "No". |
| Skinport terms of use, buyer fee | **not verified**: see ING-006 completion note (terms page returned no text); unchanged. |
| DMarket game identifiers | **not verified**: connector not built (ING-012). |
| Skinport `/v1/sales/history` | Not needed for these games. |

## Excluded sources (step 4)

backpack.tf (key, restrictive toward competing sites) and prices.tf are **not used** for Team Fortress 2 or any game (`docs/08` section 4, "Team Fortress 2 pricing beyond Steam"; Steam Community Market and DMarket only). Key prices in metal are not offered unless the owner asks.

## Values for EXP-003 and EXP-004

| Key | Value |
|---|---|
| Steam pass interval per game | 43200 seconds |
| Steam request rate | 1 request per 15 seconds, shared with the price crawler's limiter |
| Steam kill switch | one per game, off by default (`Enabled`, `DisplayEnabled`) |
| Skinport for these games | every switch off and no source key until a recorded response proves support |
| DMarket | no source key until ING-012 exists |
| Index methodology | must not require Steam prices (`docs/08` section 2.10) |
