# Game-currency board: source verification record (WoW Token, EVE PLEX, RuneScape bonds and gold)

Task: EXP-013. Date of the record: 2026-12-18. Decisions applied: DATA-1, DATA-4, POS-5 (see `docs/08-data-sources-and-compliance.md` sections 3 and 4, rows WoW Token, EVE Online and RuneScape).

## Verdict per source

| Currency | In-game price source | Real-money source | Terms URL | Date read | Status |
|---|---|---|---|---|---|
| WoW Token (gold per token, per region) | Blizzard Game Data API `/data/wow/token/index` | Blizzard's own published store price for the token, per region, entered in configuration with source URL and date | `https://www.blizzard.com/en-us/legal/a2989b50-5f16-43b1-abec-2ae17cc09a1f/blizzard-developer-api-terms-of-use` (not readable, see point 1) | 2026-12-18 | **blocked until terms are read** (see point 1) |
| EVE PLEX (ISK per PLEX) | EVE Swagger Interface `/markets/{region_id}/orders/` and `/markets/{region_id}/history/`, region 19000001 (Global PLEX Market), type 44992 | CCP's own published store price for a PLEX pack, in configuration with source URL and date | `https://developers.eveonline.com/license-agreement` | 2026-12-18 | **permitted with conditions** (point 2) |
| RuneScape 3 bond (coins per bond) | RuneScape wiki real-time prices, `/api/v2/rs`, from EXP-009 | Jagex's own published store price for a bond, in configuration with source URL and date | `docs/expansion/sources/runescape-wiki.md` (EXP-008) | 2026-12-18 | **permitted** (owner approval, point 3) |
| Old School RuneScape bond (coins per bond) | RuneScape wiki real-time prices, `/api/v2/osrs`, from EXP-009 | Jagex's own published store price for a bond, in configuration with source URL and date | `docs/expansion/sources/runescape-wiki.md` (EXP-008) | 2026-12-18 | **permitted** (owner approval, point 3) |
| RuneScape gold, both games (real money per coin) | none of its own: implied rate = bond store price divided by bond price in coins | same bond store price | as the bond rows | 2026-12-18 | **permitted** as a derived value (point 4) |
| WoW gold and EVE ISK in real money | none of its own: implied rate = store price divided by in-game price | the token or PLEX pack store price | as the rows above | 2026-12-18 | **permitted** as a derived value only when its in-game source is permitted; WoW is therefore **blocked** with its source |

Gold-selling sites are never a source for any row (DATA-4; `docs/08` section 3 forbids skin-betting and similar; POS-5).

## How this record was made

- Tools: web search and the web-fetch tool, which return stored copies and summaries, not live responses. Text in quotation marks is exact wording a tool returned.
- The sandbox cannot read `develop.battle.net` (blocked by that site's robots rules) or the Blizzard legal page (server error on two tries).

## Point 1. Blizzard Game Data API (WoW Token)

- **Developer terms: not verified: the terms page could not be read** (server error from `https://www.blizzard.com/en-us/legal/a2989b50-5f16-43b1-abec-2ae17cc09a1f/blizzard-developer-api-terms-of-use`, twice).
- **Advertising-supported display: not verified.** No primary text was read. Forum threads (not primary, no staff answer) quote only section headings: "Applications May Not Charge Premiums To Use The APIs" (section 2(b)), "You May Not Data Mine Blizzard Products Or Services", "You May Not Integrate The Data Into A Physical Product". Nothing read says whether advertising is allowed.
- **Selling access to data: not verified at the source.** A 2020 forum post (`https://us.forums.blizzard.com/en/blizzard/t/api-data-licensing/11244`, user BeardFace-21801, 9 August 2020) quotes the then terms 2.I: "You are not allowed to sell, license or otherwise transfer the Data to any third party." The current wording was not read. This agrees with the belief in `docs/08` that selling access is restricted. The site sells no access to this data, and a paid feature must not use it until the terms are read (rule E3).
- **`/data/wow/token/index` per region: not verified against the documentation** (`develop.battle.net` blocked). A third-party script (`https://www.powershellgallery.com/packages/BlizzWoWRetailGameData/3.5/Content/Get-WoWTokenIndex.ps1`) calls `data/wow/token/index?namespace=dynamic-{region}&locale={locale}`, with the region in the namespace, and its description says the response holds the current token price and status. Field names, and the claim that the price is in copper, were not read; EXP-014 must confirm both against a real response and the documentation.
- Client credentials do not exist yet (OWN-032), so no live call was possible.
- **Status: blocked** for display until a person reads the current terms and EXP-014 records the result. The owner's answers (`docs/expansion/owner-permissions.md`) say the Blizzard developer client is "not yet covered".

## Point 2. EVE Swagger Interface (PLEX)

Source: `https://developers.eveonline.com/license-agreement` (the page shows no revision date; the agreement renews yearly).

| Item | Result |
|---|---|
| Advertising | §4.4(c): the developer may earn revenue from "general advertisements that do not interfere with a Player's access to, or use of, the Application"; CCP guidelines also apply |
| Charging real money | §4.1: rights are "intended for non-commercial and non-profit use solely to improve the enjoyment of EVE"; no fee for access to the application and no other monetisation; §4.2 no charge for premium unlocks except in ISK; §4.4(b) voluntary donations only for hosting costs; §4.3 no selling products based on EVE without a separate written agreement (paraphrased) |
| General request limit | §2.5: use at "technologically and commercially reasonable levels, as determined by CCP" |
| Error limit | `https://developers.eveonline.com/docs/services/esi/rate-limiting/`: routes without the new rate limiting keep the older limit of at most 100 non-2xx/3xx responses per minute; above it every ESI route returns 420. Headers `X-ESI-Error-Limit-Remain` and `X-ESI-Error-Limit-Reset` (`https://developers.eveonline.com/blog/error-rate-limiting-imminent`) |
| Rate-limit scheme | Same page: floating window; cost 2 tokens for 2xx, 1 for 3xx, 5 for 4xx except 429, 0 for 5xx; exhausted bucket returns 429 with `Retry-After`; headers `X-Ratelimit-Group`, `X-Ratelimit-Limit` (for example "150/15m"), `X-Ratelimit-Remaining`, `X-Ratelimit-Used` |
| Market-orders limit from 24 February 2026 | `https://developers.eveonline.com/blog/market-orders-rate-limit-rolls-out-on-february-24-2026` (published 19 February 2026): route `/markets/{region_id}/orders`, group size **12,000 tokens**, cost assumed 2 tokens per request, responses cached 5 minutes (do not poll faster). **The window length is not stated on that page** and the per-route value was not read from the OpenAPI document: not verified. EXP-015 reads `X-Ratelimit-Limit` from the first real response and records it |
| PLEX type | **44992** (PLEX) per third-party databases (`https://everef.net/types/44992`); not a primary source, EXP-015 confirms it with `/universe/types/44992/` |
| Region to quote | **19000001, the Global PLEX Market**, per `https://developers.eveonline.com/blog/global-plex-market-and-sde-updates` (change of 7 July 2025: existing market routes accept this region identifier for PLEX orders and history). That page does not give the type identifier |

Conditions: the site is ad-funded and the licence allows only non-interfering general advertisements. No paid feature, subscription or affiliate-priced access may use ESI data (§4.1, §4.2), and rule E3 applies. Display of PLEX prices with general advertising is **permitted**; a paid tier on this data is **blocked**. Poll at most once per 5 minutes per the cache time.

## Point 3. RuneScape bonds

- In-game bond price (coins per bond): from the wiki real-time prices pipeline in EXP-009; terms and conditions are in `docs/expansion/sources/runescape-wiki.md` (EXP-008). The owner recorded on 2026-12-18 that the wiki's use is approved (`docs/expansion/owner-permissions.md`). Bond item identifiers are read by EXP-009 from `/mapping`, not fixed here.

## Point 4. Real-money side

- The only permitted input is each publisher's own published store price for a token, PLEX pack or bond: Blizzard (WoW Token, per region and currency), CCP (PLEX pack), Jagex (bond, per game). Each is entered in configuration with its source URL and date, never in code.
- **Not verified:** no store price was read in this task (the publisher stores are not in scope and are mostly script-rendered); EXP-016 enters the values and their URLs and dates.
- "Gold in real money" is the implied rate: store price divided by in-game price. Gold-selling sites and third-party currency exchanges are never a source (DATA-4).
- Whether a publisher's terms allow showing its store price and a derived rate is not verified for Blizzard and CCP; the store price is a public fact the site cites with its source URL and date, and no store artwork is used.

## Open items

1. Read the Blizzard Developer API Terms of Use (advertising, selling data) and record the answer; EXP-014 depends on it.
2. EXP-015 records the market-orders window length, the PLEX type confirmation and the real `X-Ratelimit-Limit`.
3. EXP-016 enters the store prices with URLs and dates.
