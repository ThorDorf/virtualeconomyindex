# Pokémon card prices: source record

Task: EXP-038. Date of the record: 2026-12-22. Pages were read through a fetch tool that serves stored copies; no page or file of a price source could be opened from the build environment.

## Result

**TCGCSV is built and switched on**; the owner chose it on 2026-12-22 knowing TCGplayer's terms, see below (`https://tcgcsv.com/`): the TCGplayer market prices of every product, once a day, without a key, with a daily archive since 2024-02-08.

| Source | Status on 2026-12-22 | Decision |
|---|---|---|
| Pokémon TCG API (`pokemontcg.io`), named in the task | Moving to its paid successor Scrydex | Not used |
| TCGdex | Free, no key, shows TCGplayer and Cardmarket prices, no history | Not used; the way back if TCGCSV stops |
| TCGplayer's own API | No new access for the public | Not used |
| Cardmarket | Written permission needed | Not used, and no Cardmarket figure is read |
| TCGCSV | Free, no key, daily, with an archive | Built, switched on |

## Permission, stated plainly

- TCGCSV answers the question how to get permission with "You don't. Permission is implicit." It likes a link, and asks for care where somebody seeks profit.
- `docs/expansion/owner-permissions.md` does **not** name TCGCSV or TCGplayer. Use rests on the owner's direction that data without a licence agreement may be used.
- TCGplayer's API terms (https://help.tcgplayer.com/hc/en-us/articles/360061115874-TCGplayer-API-Terms-Conditions) forbid giving its content to end users for commercial purposes, combining its prices with others, and taking its prices from third parties that collected them. A site that earns money with a copy of the prices breaks them. The owner decided on 2026-12-22 to use it all the same. If TCGplayer objects, set `Connectors:TcgCsv:Enabled` and `DisplayEnabled` to false: prices stop and disappear without a new build.
- Those terms ask for this notice, and the hub and every card page show its wording: "This page uses TCGplayer data but is not endorsed or certified by TCGplayer." TCGplayer is named and linked beside every price, and TCGCSV is named on the hub and the card pages.
- **Pictures:** none. Nobody gave permission for card art. Set and card names are used as plain words.

## Rules of the source

- Read `last-updated.txt` first and fetch only when it changed. The data changes once a day.
- Fewer than 10,000 requests a day, about 100 milliseconds apart, with a User-Agent that names the application.
- The archive was closed for some weeks in autumn 2026 because of server costs (every day answered 403) and came back. The daily prices kept working.
- A day of the archive never changes and must not be downloaded twice.

## What we do

- One reading of a new build: the list of sets and two requests per set, about 400 requests, at most 4 a second. Between builds: one request an hour.
- History: one file a day of the past year, up to 10 files per call of the job runner, each once. The import keeps its place in the database.

## Addresses

| Purpose | Address |
|---|---|
| Time of the newest build | `last-updated.txt` |
| Sets of the game | `tcgplayer/3/groups` |
| Cards and prices of a set | `tcgplayer/3/<set>/products`, `tcgplayer/3/<set>/prices` |
| Archive of a day | `archive/tcgplayer/prices-<yyyy-MM-dd>.ppmd.7z`, inside `<date>/3/<set>/prices` |

## Verified on 2026-12-22 against the real source

- 222 sets; a full reading is 2 requests per set, about 110 seconds at 4 requests a second, spread over job steps. The catalogue chooses about 4,280 cards, and 1,881 sealed products from 5 dollars.
- A sealed product has no number and no rarity, type or HP. Most stand in the group of their set; tins and gift boxes stand in `Miscellaneous Cards & Products`, whose date is the day of its last change. The group `Prize Pack Series Cards` holds nine series under one date, so its products are shown without a set.
- The Base Set Charizard is named `Charizard` with the number `004/102` and had a market price of $1,019.67.
- Card names repeat the number in several forms (`- 199/165`, `- 6/12` for 006/012, `(H29)`, `(134 Full Art)`), and series codes stand before set names (`SWSH07: `, `SM - `). Both are removed. Other text before a colon is part of the name: there are two sets called Shiny Vault.
- 14 undated sets, such as the POP Series, carry the day of the build as their release date. They never pass `DaysAfterRelease`, so they are not followed.
- The archive answers for 2025-12-23 to 2026-12-21, about 4 MB a day. Its PPMd settings take seven bytes instead of the usual five, which SharpCompress 1.0.0 does not read, so `TcgCsvArchiveClient` unpacks the block itself. A day takes about 2 seconds and 16 MB for the model.
- Prices of rare cards rest on few sales and can jump by thousands of percent from one sale. The hub leaves out rises over `GameHub:RisingItemMaximumChangePercent`.

Not checked: the prices against the pages of TCGplayer itself, and the memory on the shared host.
