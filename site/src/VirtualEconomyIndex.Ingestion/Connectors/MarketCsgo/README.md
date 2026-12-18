# Market.CSGO connector

- Documentation URL: https://market.csgo.com/en/api (the page needs JavaScript; its text could not be read)
- Terms URL: https://market.csgo.com/en/static/terms (fetched, but the page text carried only navigation and footer, no terms)
- Date read: 2026-12-18
- Endpoint: `GET https://market.csgo.com/api/v2/prices/USD.json`. The second file (`prices/class_instance/USD.json`) is not used.
- Authentication: none (the file was fetched without a key and answered)
- Price unit: US dollars, major units, sent as a decimal string with three decimals (for example `"9.639"`)
- Price basis: `BuyerPays` (configured default; not documented where it could be read)
- Affiliate: **No affiliate agreement or payment until the owner has checked European Union sanctions exposure (data sources section 2.8).** `AffiliateEnabled` is false and `AffiliateUrlTemplate` is empty in the fragment.

## "Verify" results

- (a) Path: **verified** on 2026-12-18. `https://market.csgo.com/api/v2/prices/USD.json` answered with `success`, `time`, `currency` and `items`.
- (b) No key needed: **verified**. The request carried no key and no cookie and returned the file.
- (c) Field names and types: **verified** from the live response. Top level: `success` (true), `time` (Unix seconds), `currency` ("USD"), `items`. Each item: `market_hash_name`, `volume` (a JSON integer), `price` (a decimal string). The parser also accepts `price` as a number and `volume` as a string.
- (d) Meaning of `volume`: **not verified**. The documentation could not be read without JavaScript. It is mapped to `Quantity` (units listed) as data sources section 2.8 says; `SalesCountLast24Hours` stays null. If the documentation later shows that it counts sales, move it (task ING-010 unit pitfalls).
- (e) Price unit: **partly verified**. Values such as `"9.639"` for a common item are consistent with dollars in major units; no document states it. The unit test `PriceIsInDollarsAsStatedInTheFixture` pins the reading.
- (f) Rate limit: **not verified**. The documentation could not be read. The fragment allows one request per 300 seconds and the interval is 600 seconds.
- (g) No display prohibition: **not verified**. The terms page returned no text to the tool used. Display must not be switched on in production until the terms are read by a person; the owner's permission email (OWN-012) still goes out.

## Fields

| Source field | Observation field |
|---|---|
| `market_hash_name` | `MarketHashName` (kept exactly) |
| `price` | `LowestPrice` |
| `volume` | `Quantity` |
| top-level `currency` | `CurrencyCode` (passed through; `USD` when absent) |
| `time` | not stored (the observation time is when the response was received) |

Every other field is null or discarded. A row without a usable `market_hash_name`, or with a price or volume that is neither a number nor a numeric string, is skipped and counted. When several rows share a name, one observation is emitted with the lowest non-null price and the summed non-null volumes. `success` false (or missing) fails the poll with `HttpRequestException`.

## Fixture

`Fixtures/prices-usd-documentation-example.json` is **not a live response**: the live file could only be read through a summarising tool, so the first three items (names, volumes and prices) are copied from what that tool reported, and the rest, with the edge cases, is hand-written to the observed shape.

## Kill switch

`Connectors:MarketCsgo:Enabled` (false in the fragment). The connector sends no request while it is false. `DisplayEnabled` is the display switch.
