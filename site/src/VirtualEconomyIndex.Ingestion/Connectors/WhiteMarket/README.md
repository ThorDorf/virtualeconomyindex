# White.market connector

- Documentation URL: https://api.white.market/docs_partner/rest/prices.html
- Terms URL: https://api.white.market/docs_partner/rest/prices.html (the page is the only terms and documentation source found; it states no display prohibition)
- Date read: 2026-12-17 (fetched from the stored copy of the documentation page; the page shows no date of its own)
- Endpoint: `GET https://api.white.market/export/v1/prices/730.json` (730 is the application identifier of Counter-Strike 2; the connector takes it from the source game key)
- Authentication: none
- Price unit: US dollars, major units (assumed; see "Verify" item (a) below)
- Price basis: `BuyerPays` (configured default; the documentation does not say whether a buyer fee applies)

## "Verify" results

- (a) Price type and unit: **not verified**. The documentation says "price value in USD" and does not state whether `price` is a JSON string or number, nor whether it is in major units or cents. The parser accepts both a string and a number. Major units are assumed from data sources section 2.0; the unit test `PriceIsInDollarsAsStatedInTheFixture` pins that assumption on a hand-written fixture. Confirm against the public site on the first live run.
- (b) Top-level shape: **not verified**. The documentation does not say whether the top level is an array or an object wrapping a list. The parser expects a JSON array of item objects.
- (c) Update frequency: **not verified**. The documentation does not state one. The interval of 900 seconds is our own choice (data sources section 2.9).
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

`Marketplaces:WhiteMarket:ListingUrlTemplate` builds the documented item address, `https://white.market/item?appId=730&nameHash=<name>` (https://api.white.market/docs_partner/1-referral-program.html), and replaces `market_product_link`. Checked in a browser on 2026-12-22 for names with "★", "&", an apostrophe, "♥" and Chinese characters; an unknown name answers 404. The real values of `market_product_link` could not be read from the development environment, and on the live site `/go/white-market/` led to the front page for the three variants tried. The referral parameter is `&ref=<code>`; it stays off until White.market has confirmed a code.

## Fixture

`Fixtures/prices-730-documentation-example.json` is written from the documented response shape. It is **not a live response**: no request was sent to the marketplace while developing.

## Kill switch

`Connectors:WhiteMarket:Enabled` (false in the fragment). The connector sends no request while it is false. The polling job (ING-019) also honours it.

## Rate limit

`RateLimit:TokenLimit` is 4: one request and its three retries. With 1 token a retry waited 300 seconds for the next one, ran into the 30-second attempt timeout and hid the real answer of the first request (52 failures in a row until 2026-12-22).
