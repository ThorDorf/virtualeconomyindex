# CSFloat public history graph client

- Documentation URL: https://docs.csfloat.com/ (lists no history endpoint; checked 2026-12-20; the documented endpoints are the listings endpoints only)
- Endpoint used: `GET https://csfloat.com/api/v1/history/{market_hash_name}/graph` (no key, no cookie; the client sends no credentials, and a test checks this)
- Terms URL (in the fragment): https://csfloat.com/terms. Not verified: the page read on 2026-12-20 returned only the site shell, so no clause was read. `TermsReviewedOnDate` is empty for this reason.
- Date read: 2026-12-20
- Fixture: `site/tests/VirtualEconomyIndex.Ingestion.Tests/History/CsFloatHistory/Fixtures/graph-documentation-example.json`. It is not a live response: the first element is the verbatim element returned by the endpoint on 2026-12-20; the other rows are invented to test the parser's branches. The sandbox cannot reach csfloat.com, so no further live response was recorded.

## Verify results

| Item | Result |
|---|---|
| Path | Confirmed by a read of the live endpoint on 2026-12-20 for `AK-47 \| Redline (Field-Tested)`. Not in CSFloat's documentation; undocumented but public (DATA-4). |
| Element fields | `day` (ISO 8601 at midnight UTC), `count` (integer), `avg_price` (decimal). Confirmed from the live response. |
| Unit of `avg_price` | Not stated by any document read. The task states United States cents. The value read for AK-47 Redline (Field-Tested) on 2026-12-20 was 5721.717391304348, which is 57.22 dollars when read as cents and 5 721.72 dollars when read as dollars; the cents reading is the plausible one. Treated as cents, divided by 100. Not confirmed by a primary statement. |
| Key required | No. The endpoint answered a read without a key (the read was made by a fetch tool, not by the client). |
| Rate limit | 500 requests, seen in the headers `x-ratelimit-limit` and `x-ratelimit-reset` on 23 December 2026; the reset lies up to 24 hours ahead. At 1 request per second the source answered 403 after about 790 requests in 14 minutes. The fragment therefore allows 1 request per 175 seconds, 493 a day. A 429 or 403 pauses the source for as long as it asks, or 15 minutes, doubled each time. The Steam Community Market carries most of the history. |
| Terms | Not verified: the terms page did not return its text. |

## Mapping

Each element with a readable day, a non-negative `avg_price` and a day not seen earlier in the same response becomes one daily point: date from `day` in UTC, price kind `AverageSale`, price `avg_price / 100` in `USD`, volume `count`. Other rows are skipped and counted. The graph has no window statistics, so `GetWindowStatisticsAsync` returns an empty list and sends no request.
