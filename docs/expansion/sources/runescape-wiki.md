# RuneScape wiki real-time prices: source record (Old School RuneScape and RuneScape 3)

Task: EXP-008. Date of the record: 2026-12-18. Decisions applied: POS-6, DATA-1, DATA-4, DATA-5, rule E3 of `docs/tasks/EXP-expansion.md`.

## Result

**Permitted with conditions.** Reply date: **2026-12-18**.

- The owner recorded on 2026-12-18 in `docs/expansion/owner-permissions.md` that the wiki maintainers "approved use of their data on the site". That is the only reply there is. The file records no conditions with the approval, and no wording of the maintainers' message exists in the repository.
- The published pages (below) add conditions of their own: a descriptive User-Agent, bulk endpoints only, and no copying of wiki text or images.
- Questions of template 7.2 that the approval line does not answer (attribution wording, preferred interval, advertising and paid tier in writing) are treated as unanswered: the conditions below are the strictest reading, and the owner may add the maintainers' exact wording to `docs/expansion/owner-permissions.md`.

## How this record was made

- Pages read on 2026-12-18 with the web-fetch tool: `https://oldschool.runescape.wiki/w/RuneScape:Real-time_Prices` and `https://runescape.wiki/w/RuneScape:Real-time_Prices`. The tool served stored copies (retrieved 2026-12-17) and summarises pages, so text in quotation marks is the tool's quotation and everything else is paraphrase.
- The sandbox cannot call `prices.runescape.wiki`, so no live response was seen and no response field beyond those the page names was verified. EXP-009 must record real responses as fixtures and correct this record if a path or field differs.
- The page `https://runescape.wiki/w/Application_programming_interface` covers only Jagex's Grand Exchange database and is not the prices page.

## Request rules (Verify, step 2)

| Item | Result |
|---|---|
| API page | `https://oldschool.runescape.wiki/w/RuneScape:Real-time_Prices` (Old School) and `https://runescape.wiki/w/RuneScape:Real-time_Prices` (RuneScape 3), read 2026-12-18 |
| Key | None |
| User-Agent | Required: set one "that describes what you're using it for", with optional contact. The page blocks default library agents (python-requests, Python-urllib, Apache-HttpClient, RestSharp, Java, curl). Use `VirtualEconomyIndexBot/1.0` with a contact address, as template 7.2 states |
| Rate limit | "We do not explicitly ratelimit any of the endpoints"; responses are cached at several levels; access may be limited if usage threatens stability (for prices, sustained multiple large queries per second). Use the template 7.2 value: at most one request per endpoint every 5 minutes |
| Bulk use | Use all-items `/latest`, not a loop over `id` (the page warns against thousands of requests) |
| Discord | The page asks developers planning a real-time pipeline to join the #api-discussion channel |

## Endpoints (Verify, step 2)

Base for Old School RuneScape: `https://prices.runescape.wiki/api/v2/osrs`. Base for RuneScape 3: `https://prices.runescape.wiki/api/v2/rs`.

| Path | Old School | RuneScape 3 | Notes from the page |
|---|---|---|---|
| `/latest` | verified (listed) | verified (listed) | High and low price per item; optional `id` |
| `/mapping` | verified (listed) | verified (listed) | Old School fields: `id`, `name`, `examine`, `members`, `lowalch`, `highalch`, `limit`, `value`, `icon` |
| `/5m` | verified (listed) | verified (listed) | Average high and low price and volume; optional `timestamp` (start of the block); `avgLowPrice` and `avgHighPrice` may have two decimals |
| `/1h` | verified (listed) | verified (listed) | As `/5m`, hourly |
| `/timeseries` | verified (listed) | verified (listed) | Parameters `id` and `lookback` (`6h`, `24h`, `7d`, `30d`, `6m`, `1y`) as the tool reported them; the page says the timestep is not guaranteed and must not be hard-coded. Task text and `docs/08` write `?id=&lookback=`, which matches |

Also listed, not used: `/api/v2/osrs-hc` (Hardcore Worlds) and the v1 API ("may be removed in the future"). The RuneScape 3 page was read as a summary: the mapping field list for RuneScape 3 is not verified (not verified: only the Old School list was reported).

**Addition of 2026-12-22 (EXP-009).** The connector uses version 1, `https://prices.runescape.wiki/api/v1/osrs`: `latest`, `24h`, `mapping` and `timeseries?timestep=24h&id=`. The last three answered a manual check on 2026-12-20; no response was kept. Version 2 was not called. The addresses are configuration.

**Live check of 2026-12-22 (RuneScape 3).** Version 1 has no RuneScape 3: `api/v1/rs/*` answers 404. Version 2 answers with the same shapes as version 1 of Old School RuneScape: `api/v2/rs/latest`, `24h`, `mapping` and `timeseries?lookback=1y&id=`. The mapping has the fields of the table above and 7,402 items; 5,882 of them had a trade in the last 72 hours. A series also carries `timestep`, 86400 for a year, and the connector refuses any other. **The RuneScape 3 history starts on 2026-07-23**, so a year of it exists only from July 2027. Old School RuneScape answers on both versions.

**Live check of 2026-12-23 (guide price, RuneScape 3).** `https://api.weirdgloop.org/exchange/history/rs/all?id={id}`, of the same maintainers, holds the guide price of the Grand Exchange for each day since 21 May 2008: `{"561":[{"id":"561","price":345,"volume":7821891,"timestamp":1797975882000}]}`, the time in milliseconds, the volume null in the early years. No key. The guide price is worked out by the game from the trades. Compared with the daily averages above for 53 items over 90 days, the median ratio was within 5 percent for 48 items and within 10 percent for 50. For rare items it stands still for months while the trades move (blue party hat, Christmas wreath). So the import uses it only for the days before 2026-07-23, and only when it follows the trades (`HistoryImport:RuneScape3`, `GuidePriceHistory`). One request per item, together with the series above. The same address with `osrs` was not checked.

## Conditions (step 3)

- **Attribution.** The API page requests none. We use this wording until the maintainers give another: `Prices from the RuneScape Wiki real-time prices`, with a link to the wiki's page for the item (template 7.2 offers credit and an item link). Not answered by the maintainers.
- **Request rate.** Section above: one request per endpoint every 5 minutes, bulk endpoints only.
- **Advertising and derived paid features.** The pages are silent on both. The owner's approval of 2026-12-18 is the only answer. Until the maintainers say otherwise in writing, rule E3 applies: item pages stay free and paid features on this data are limited to our own alerts and our own computed history (decision DATA-5).
- **Content licence.** Wiki content is under CC BY-NC-SA 3.0 "additional terms apply". The price data's licence is not stated separately. No wiki text, images or icons are copied; `/mapping` `icon` file names are not used to fetch images (point 4 of `docs/08` section 4 is "not answered", so no game icons).
- **Trademarks.** RuneScape and Old School RuneScape are Jagex trademarks used with permission by the wiki; we use the names only as plain words (`docs/08` section 5.1).

## Time series history (step 4)

Importing `/timeseries` once for history: **permitted**, under the owner's approval, because it is the official source's own history served by its public API, and one call per item at 1 year lookback is a bounded one-time load. Conditions: spread the calls (no burst; rate of the table above), run only once per item, and mark imported points as the source's history, not our observations. The pages say nothing explicit on bulk import, so this rests on the approval. Whether these points count toward the 30-day history rule is a design question for EXP-009.

## Results for the section 4 "Verify" items (Old School RuneScape row and `docs/08` list)

| Point | Result |
|---|---|
| 1. Request rules and accepted interval | Verified: descriptive User-Agent with contact, bulk endpoints, no per-item loops. No published interval; 5 minutes used |
| 2. Licence for the price data | Not stated apart from the wiki's CC BY-NC-SA 3.0; the owner's approval covers use. Not answered in writing by the maintainers |
| 3. `/timeseries` history toward the 30-day rule | The endpoint exists and may be imported once (above); counting it toward the rule is for EXP-009 |
| 4. Jagex rules for item names and icons | Not answered: no rule on the pages. No icons are used; item names as plain words |
| 5. Prices in in-game coins | Prices are coins as the wiki publishes them. A real-money value is derived only from the official bond price, never from gold-selling sites (`docs/08` section 4, playbook 1.2) |
| RuneScape 3 row: same wiki API at `/api/v2/rs` | Verified (listed on the RuneScape 3 page). Jagex's own catalogue endpoints not read and not needed |
| Row remarks: no key, User-Agent required, default agents blocked, all items in one call | Verified |
| Row remark: page silent on commercial use | Verified: still silent; the owner's approval is the answer |
