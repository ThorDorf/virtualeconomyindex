# Skinport connector

- Documentation URL: https://docs.skinport.com/items
- Terms URL (in the configuration fragment): https://docs.skinport.com/items. The site terms page `https://skinport.com/terms` was fetched on 2026-12-17 but returned page metadata only, with no terms text.
- Date read: 2026-12-17
- Fixture: `site/tests/VirtualEconomyIndex.Ingestion.Tests/Connectors/Skinport/Fixtures/items-documentation-example.json`. It is not a live response. It was built by hand from the documented example response (the first two elements), with `currency` set to `USD` to match the request, plus two extra elements that cover the duplicate-name merge. No marketplace was called.

## Verify results

| Item | Result |
|---|---|
| (a) Skinport adds no buyer fee on top of `min_price` | Not verified. The documentation page does not mention buyer fees. The connector uses price basis `BuyerPays` as the task states. Confirm on the Skinport site before the price is displayed as the buyer's total. |
| (b) the site terms of use contain no bar on display | Not verified. The site terms page fetched on 2026-12-17 returned no text. A search did not find the clauses. Read the terms before display, and send the permission email (data sources section 7.1). |
| (c) `updated_at` unit | Not stated by the documentation ("Unix timestamp" only). The example value 1793785214 reads as a date in early November 2026 in seconds and far in the future in milliseconds, so seconds is consistent. The connector does not read `updated_at`. |
| (d) the request without `tradable=false` and with it return the same set | The documentation says `tradable` is optional, with a default of false, and that true returns only tradable items. So `tradable=false` equals omitting the parameter. Not tested against the live endpoint. |

## Other facts from the documentation

- Endpoint: `GET https://api.skinport.com/v1/items?app_id=730&currency=USD&tradable=false`. No authentication.
- `Accept-Encoding: br` is required; without it the API answers HTTP 406. The request sends it, and the shared handler decompresses Brotli.
- Limit: 8 requests per 5 minutes, shared with `/v1/sales/history`. Responses are cached for 5 minutes. The connector's fragment allows 4 requests at once (one per game) and then 1 per 100 seconds, so with the sales history at most 8 in 5 minutes. Counter-Strike 2 is polled every 300 seconds, Rust, Dota 2 and Team Fortress 2 every 1800 (`Connectors:Skinport:Games`; read live 2026-12-22: 5,692, 27,738 and 81,412 names, no key).
- Price unit: the documentation does not state whether prices are major units or cents. The example values (for example `min_price` 22 and `suggested_price` 26.01 for EUR) look like major units. The connector treats them as dollars and never divides. This is not confirmed by the documentation.
- `/v1/sales/history` is not implemented (out of scope for ING-006).

## Price unit and price basis

- Price unit: decimal major units of the requested currency (US dollars), taken as given (see the note above).
- Price basis: `BuyerPays` (configuration `PriceBasis`), pending Verify item (a).
