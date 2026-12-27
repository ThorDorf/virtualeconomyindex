# White.market connector

- Documentation and terms URL: https://api.white.market/docs_partner/5-skins-buy/prices.html (it states no display prohibition)
- Date read: 2026-12-22, live
- Endpoint: `GET https://export.white.market/v1/prices/730.json` (730 is the application identifier of Counter-Strike 2; the connector takes it from the source game key). Until 2026-12-22 the connector used `https://api.white.market/export/v1/prices/730.json`, which redirects to a server that does not answer, so no price ever arrived.
- Authentication: none
- Price unit: US dollars, major units
- Price basis: `BuyerPays` (configured default; the documentation does not say whether a buyer fee applies)

## "Verify" results

- (a) Price type and unit: a JSON string in dollars, for example `"23.960"` for AK-47 | Redline (Field-Tested) on 2026-12-22, when Skinport asked $22.17.
- (b) Top-level shape: a JSON array of item objects, 22,934 rows for 21,422 names. A name has one row per `paint_index`, so Doppler phases share a name.
- (c) Update frequency: not stated. `730.json.meta.json` gives the age; the file was 5 minutes old when read.
- (d) Display prohibition: **no prohibition found** on the documentation page. The page has an affiliate section and no display restriction. The display permission email still goes out (DATA-6, OWN-012).

## Fields

| Source field | Observation field |
|---|---|
| `market_hash_name` | `MarketHashName` (kept exactly, including non-ASCII characters) |
| `price` | `LowestPrice` (string or number) |
| `market_product_count` | `Quantity` |
| `market_product_link` | `ListingUrl` |
| (none) | `CurrencyCode` is always `USD` |

Every other field is discarded by the parser. Null fields stay null. A row without a usable `market_hash_name`, or with a price or count that is neither a number nor a numeric string, is skipped and counted. When several rows share a name, one observation is emitted with the lowest non-null price, the summed non-null quantities, and the listing link of the lowest-priced row.

## Item pages

`Marketplaces:WhiteMarket:ListingUrlTemplate` builds the documented item address, `https://white.market/item?appId=730&nameHash=<name>` (https://api.white.market/docs_partner/1-referral-program.html), and replaces `market_product_link`. Checked in a browser on 2026-12-22 for names with "★", "&", an apostrophe, "♥" and Chinese characters; an unknown name answers 404. `market_product_link` holds the same address. On the live site `/go/white-market/` led to the front page for the three variants tried. The referral parameter is `&ref=<code>`. Checked in a browser on 2026-12-24: White.market keeps the code on the item page and on the front page. `WebsiteUrl` has a query string because the affiliate template appends to it.

## Fixtures

`Fixtures/prices-730-recorded-2026-12-22.json` holds rows of the real file of that day. `Fixtures/prices-730-documentation-example.json` is written by hand from the documentation, for the rare cases.

## Kill switch

`Connectors:WhiteMarket:Enabled` (false in the fragment). The connector sends no request while it is false. The polling job (ING-019) also honours it.

## Rate limit

`RateLimit:TokenLimit` is 4: one request and its three retries. With 1 token a retry waited 300 seconds for the next one, ran into the 30-second attempt timeout and hid the real answer of the first request (52 failures in a row until 2026-12-22).
