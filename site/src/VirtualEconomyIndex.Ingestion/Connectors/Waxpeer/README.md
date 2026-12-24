# Waxpeer connector

- Documentation URL: https://docs.waxpeer.com/api/buy-items/prices (landing page https://docs.waxpeer.com/)
- Terms URL: https://waxpeer.com/terms (general terms of use; the documentation has no API terms)
- Date read: 2026-12-18 (documentation fetched as stored copies of 2026-12-17; the API host itself was not reachable from the development environment)
- Endpoint: `GET https://api.waxpeer.com/v1/prices?game=csgo`
- Authentication: none (the documentation page says this method needs no API key)
- Price unit: integers in thousandths of a dollar (1000 = 1 dollar); the divisor is `Connectors:Waxpeer:PriceDivisor` (1000)
- Price basis: `BuyerPays` (configured default; not stated by the documentation)

## "Verify" results

- (a) Path and `game` parameter: **verified in the documentation**. `GET /v1/prices`; `game` is optional and takes `csgo`, `tf2`, `rust` or `dota2`. The connector sends `game=csgo` (configuration key `Connectors:Waxpeer:GameParameter`).
- (b) Key required: **no**, per the documentation page ("does not require an API key"). Not tested live.
- (c) Field names: **verified in the documentation**: `success`, `items[]` with `name`, `count`, `min`, `img`, `steam_price`, `rarity_color`, `rarity`, `type`, `highest_offer`. The documentation lists no top-level `count`, no `max` and no `avg`; the connector reads only `success`, `name`, `min`, `count`.
- (d) Price unit: **documented as thousandths of a dollar** (the prices page: `min: 937999` is about $937.999). The front page example `min_price: 12.40` belongs to a different, "instant buy" response and is not this list. **Not compared with the public site** (not reachable). Pinned by the unit test `PriceIsPinnedToDollarsUsingTheSettledDivisor`. Confirm on the first live run.
- (e) Published rate limit: **none found**. Our interval is 600 seconds and the rate limiter allows 10 requests at once and then one per 30 seconds, for four games.
- (f) Terms: **no API or price-display clause found**, but the general terms (https://waxpeer.com/terms) bar "data mining, data harvesting, data extracting" of the website (section 10.3), commercial use of information published on the website (section 10.3) and public or commercial reuse of site content (section 2.2). They do not mention the documented public API. A reviewer should decide whether this is acceptable before the connector is switched on; the display permission email (DATA-6) is the safe route.

The documentation describes `min` as the "minimum buy order price"; it is treated as the lowest ask (data sources section 2.6).

## Several games (live, 2026-12-22)

`Connectors:Waxpeer:Games:<game slug>` adds a game: `SourceGameKey` is Waxpeer's name of it. Read live for `rust` (5,319 items), `dota2` (20,590) and `tf2` (2,910). The unit was compared with Skinport's lists: for Rust items above 3 dollars the median ratio is 0.85, so thousandths of a dollar is confirmed.

`WaxpeerItemClient` reads the same list as the catalogue of these games (`WaxpeerCatalogueImportJob`): `name`, `type` (the kind, missing for 1,531 Rust and 1,339 Team Fortress 2 items), `rarity` (for Rust the group `Weapon`, `Clothing`, `Armor` or `Misc`) and `img` (a Steam picture address without a size).

## Fields

| Source field | Observation field |
|---|---|
| `name` | `MarketHashName` |
| `min` / `PriceDivisor` | `LowestPrice` (null when `count` is 0) |
| `count` | `Quantity` |
| (none) | `CurrencyCode` is always `USD` |

`steam_price` is **never read or stored**: the row record has no member for it. Every other field is discarded. A response whose `success` is not `true` yields nothing and throws `HttpRequestException`, so the poll counts as failed. A malformed row is skipped and counted.

## Item pages

The addresses of the other games carry the game: `https://waxpeer.com/rust/tempered-bandana/item`, `https://waxpeer.com/dota2/inscribed-thundering-flail/item`, `https://waxpeer.com/tf2/crimson-cache-case/item` (Waxpeer's own pages as a search engine lists them, 2026-12-22), hence `GameListingUrlTemplates`.

The price list has no item address, so `Marketplaces:Waxpeer:ListingUrlTemplate` builds it: `https://waxpeer.com/{marketHashNameSlug}/item`. Checked against Waxpeer's own pages on 2026-12-22 for names with "™", "★", "&", an apostrophe, "♥", "ö" and Chinese characters; an unknown slug fails. Known exception: "Desert Eagle | Sunset Storm 壱" and "弐" share one slug, and that page shows 弐, so a link for 壱 lands on the wrong one of the two.

No referral code: decision POS-5.

## Fixture

`prices-documentation-example.json` is written from the documented response shape (50 items, `steam_price` 0, one item with `count` 0). It is **not a live response**.

## Kill switch

`Connectors:Waxpeer:Enabled` (false in the fragment).
