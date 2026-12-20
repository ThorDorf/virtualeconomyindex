# Skinport sales history client

- Documentation URL: https://docs.skinport.com/sales/history
- Terms URL (in the fragment): https://docs.skinport.com/sales/history (the page states no licence or display terms, only the limit, the cache and the Brotli header)
- Date read: 2026-12-20
- Fixture: `site/tests/VirtualEconomyIndex.Ingestion.Tests/History/SkinportSalesHistory/Fixtures/sales-history-documentation-example.json`. It is not a live response: built by hand from the documented shape (the sandbox has no access to the host).

## Verify results

| Item | Result |
|---|---|
| Path and shape | Confirmed on the documentation page: `GET /v1/sales/history`, optional `market_hash_name`, `app_id` (default 730), `currency` (default EUR); array of objects with `market_hash_name`, `version`, `currency`, `item_page`, `market_page`, and `last_24_hours`, `last_7_days`, `last_30_days`, `last_90_days`, each with `min`, `max`, `avg`, `median` (nullable) and `volume`. |
| Limit | 8 requests per 5 minutes, shared with `/v1/items`; responses cached 5 minutes. The fragment allows 1 request per 300 seconds. |
| Unit | Documentation does not state major units or cents; treated as dollars of the requested currency, never divided (as for ING-005). |

## Mapping

`last_24_hours`, `last_7_days`, `last_30_days`, `last_90_days` become windows 1, 7, 30, 90. A window with volume 0 is skipped. Rows that share a market hash name (variants) keep, per window, the row with the larger volume. The currency is passed through from the row.
