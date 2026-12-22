# Steam Community Market listing-page history client

- Source: `GET https://steamcommunity.com/market/listings/730/{market hash name}` (public page, no login, no cookie).
- Documentation: none (an undocumented public page, allowed by decision DATA-4). Terms: https://store.steampowered.com/subscriber_agreement/ (not read; see below).
- Date written: 2026-12-20.
- Fixture: `site/tests/VirtualEconomyIndex.Ingestion.Tests/History/SteamListingHistory/Fixtures/listing-page-2026-12-22.html`, cut from a live page of 2026-12-22.

## Verify results

| Item | Result |
|---|---|
| Shape of the page | verified on 20 live pages on 2026-12-22. The data is JSON inside a JSON string: `"queryData":"{\"mutations\":[],\"queries\":[...]}"`. A price history is the query with the key `["market","pricehistory",730,"<market hash name>"]` and the data `{ecurrency, prices:[{time, price_median, purchases}]}`. |
| Series on a page | verified: every wear, StatTrak and Souvenir version of the finish, 10 to 15 series. |
| `ecurrency` and the Steam currency list | US dollars verified live. The other currencies in `SteamCurrencies.cs` are from memory of the public Steam currency table. |
| Unit of `time` | verified: Unix seconds. |
| Terms of use | not verified: not read. `TermsReviewedOnDate` is left empty in the fragment. |

## Behaviour

- Currency: the `ecurrency` value of the query, mapped by `SteamCurrencies` (1 USD, 3 EUR, 2 GBP, 4 CHF, 5 RUB, 6 PLN, 7 BRL, 8 JPY, 9 NOK, 10 IDR, 11 MYR, 12 PHP, 13 SGD, 14 THB, 15 VND, 16 KRW, 17 TRY, 18 UAH, 19 MXN, 20 CAD, 21 AUD, 22 NZD, 23 CNY, 24 INR, 25 CLP, 26 PEN, 27 COP, 28 ZAR, 29 HKD, 30 TWD, 31 SAR, 32 AED, 34 ARS, 35 ILS, 37 KZT, 38 KWD, 39 QAR, 40 CRC, 41 UYU). The price is passed through unconverted; the import converts euro at its own day's rate (DATA-7). A query with a missing or unknown currency yields no points.
- Aggregation: points are grouped by Coordinated Universal Time day. Price of a day = volume-weighted median of `price_median` (lowest price at which cumulative purchases reach half of the day's purchases; plain median when the day has no purchases); volume = sum of `purchases`. Price kind `MedianSale`.
- `GetDailySeriesWithRelatedAsync` returns every series of the page, `GetDailySeriesAsync` only the requested one.
- An item without a price history on the page returns an empty list. A page without the query data throws, so a changed page counts as a failure of the source. A malformed point is skipped and counted.
- No cookie: the client sets no `Cookie` header and its primary handler has `UseCookies` false (the shared pipeline's handler keeps a cookie container, replaced in the registration).
- `GetWindowStatisticsAsync` returns an empty list (the page has no whole-game statistics). The game argument is the application identifier placed in the address (`730`), as for Skinport.
- HTTP 429 or 403 pauses the source (ING-003, `Backoff:InitialPauseSeconds` 600).
