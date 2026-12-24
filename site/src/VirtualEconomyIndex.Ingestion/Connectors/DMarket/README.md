# DMarket connector

- Endpoint: `POST https://api.dmarket.com/marketplace-api/v1/aggregated-prices`, up to 100 titles per request, signed.
- Documentation: https://docs.dmarket.com/v1/swagger.html (headers and signature). The endpoint's fields were read on 2026-12-22 in a third-party copy of DMarket's OpenAPI file: https://artifacts.apis.io/dmarket/openapi/dmarket-buy-items-api-openapi.yml.
- Affiliate terms: https://dmarket.com/terms-of-use/affiliate-program, read on 2026-12-21.
- Price unit: whole cents as text (`PriceDivisor` 100). Price basis: `BuyerPays`, not verified.

## Verify results

No key exists yet, so no request was sent. The fixtures are built by hand (`*-documentation-example.json`); they are not live responses.

- (a) Path and method: the OpenAPI copy and DMarket's post https://dmarket.com/blog/dmarket-public-api-updates/ name `/marketplace-api/v1/aggregated-prices`. The post of 2025-06-27 named `market-depth`, which the copy does not list. Largest batch: not documented; the example uses 100.
- (b) Fields: `aggregatedPrices[]` with `title`, `offerBestPrice`, `offerCount`, `orderBestPrice`, `orderCount`; amounts are `{ "Currency", "Amount" }`.
- (c) Game identifier `a8db`: used for Counter-Strike 2 in the example of the copy.
- (d) Unit: cents for dollars. Supported by three facts of 22 December 2026, not by a direct comparison of a stored price: dmarket.com showed the AK-47 | Redline at $115.00 (Minimal Wear), $243.40 (StatTrak Minimal Wear) and from $30.69 (Field-Tested) while the reference prices were $114.87, $258.99 and $23.55; of the first 2,489 prices only 138 were rejected as more than a factor of 10 from the reference price. `RequiresReferencePrice` hides every price without a reference price from two marketplaces near it, so a wrong unit shows no price instead of a wrong one. Compare one displayed price with the public site after the first publish; then the setting may be false.
- (e) Rate limit: not published in the documentation. This connector sends at most one request per second.
- (f) Read-only keys: not documented. Use an account without balance and items.
- (g) Fee on top for the buyer: not verified.
- (h) Terms on display: not read.
- Listing address with `?title=`: not opened, because the site's robots rules exclude it for automated readers. Open one link by hand after the first publish.

## Behaviour

- `ConnectorPollingJob` asks for every variant; the connector sends the titles in name order, one batch per request. A pass of about 31,000 titles is about 310 requests, at most 25 per step (`MaximumBatchesPerStep`), so that the step has time to write them: about 13 steps, or 65 minutes at one step per call.
- Cursor: `<titles completed>|<pass start, ISO 8601>`, then `done|<pass start>`. While the pass start is younger than `PollingIntervalSeconds`, nothing is sent. The job's interval is 240 seconds, so that it is due at every 5-minute call.
- The last price of a batch carries the cursor. A batch without prices yields one observation without a name for it, which the polling job counts as invalid and drops.
- A title without offers has a null price and quantity 0. A title that DMarket leaves out keeps its stored price until that expires.

## Switching on

1. The owner sets the secrets `CONNECTORS__DMARKET__APIKEY` (public key) and `CONNECTORS__DMARKET__APISECRET` (OWN-010). They are never written to a file here.
2. Set `CONNECTORS__DMARKET__ENABLED` to true on the server, beside the keys. `DisplayEnabled` is true in the fragment; while it is false, the site does not count or link DMarket.
3. After the first pass, compare the price of one item with the public site, open one outbound link, and check that signing works on the host (NSec loads the native `libsodium` library).
