# CSFloat connector

- Endpoint: `GET https://csfloat.com/api/v1/listings/price-list`, the public list behind CSFloat's own website. It is not in the documentation at https://docs.csfloat.com/, which describes only the listings search.
- Terms URL: https://csfloat.com/legal/terms-of-service
- Date read: 2026-12-22 (endpoint called, terms read in a browser)
- Authentication: none. No key is sent or needed.
- Price unit: whole United States cents; the divisor is `Connectors:CsFloat:PriceDivisor` (100)
- Price basis: `BuyerPays` (terms: buyers pay no transaction fee)

## Why not the listings search

Task ING-013 describes one request per item to `/api/v1/listings`. That endpoint answers "you need to be logged in to search listings" without a key, and 2,000 items would take about 11 hours. The price list holds every item for sale (28,663 on 2026-12-22, 2.7 megabytes) in one answer, with the number of listings.

## "Verify" results

- (a) Base address and path: **verified**, see above.
- (b) Anonymous calls: **work** for the price list, not for the listings search.
- (c) Rate-limit headers: `x-ratelimit-limit` (50000), `x-ratelimit-remaining`, `x-ratelimit-reset`. One request every 15 minutes is far below that, so they are not read; HTTP 429 pauses the connector as for every source.
- (d) Number of listings: field `quantity`.
- (e) Price in cents: **verified**. Recoil Case is `18`, and it cost $0.17 on CSFloat on 2026-12-16.
- (f) Price basis: buyer pays the listed price.
- (g) Terms: they forbid "any automated process to extract, harvest, or otherwise scrape" and bind use of the API to the agreement. The connector runs on the owner's statement of 2026-12-18 that the site may use the data of all its sources, and on decision DATA-4. On a complaint, switch it off the same day (DATA-6).

The list says neither how it treats auctions nor when it was made. The `last-modified` header was up to 15 minutes old, so asking more often than every 15 minutes brings nothing.

## Fields

| Source field | Observation field |
|---|---|
| `market_hash_name` | `MarketHashName` |
| `min_price` / `PriceDivisor` | `LowestPrice` (null when `quantity` is 0) |
| `quantity` | `Quantity` |
| (none) | `CurrencyCode` is always `USD` |

All phases of a Doppler knife share one row. A malformed row is skipped and counted; a response that is not a JSON array fails the poll.

## Link to an item

`Marketplaces:CsFloat:ListingUrlTemplate` opens CSFloat's search by market hash name, cheapest first. Checked in a browser on 2026-12-22: CSFloat turned the names of weapons, StatTrak and Souvenir versions, knives, stickers, charms, music kits, agents, cases and a name with Chinese characters into the right filters. A visitor who is not signed in to CSFloat sees the item in the filter and a request to sign in.

## Fixture

`price-list-2026-12-22.json` is cut from a live answer (50 items, no personal data).

## Kill switch

`Connectors:CsFloat:Enabled`. `Connectors:CsFloat:DisplayEnabled` hides the prices without stopping the requests.
