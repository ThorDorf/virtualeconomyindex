# European Central Bank euro reference rates

- Documentation URL: https://www.ecb.europa.eu/stats/policy_and_exchange_rates/euro_reference_exchange_rates/html/index.en.html
- Terms URL: https://www.ecb.europa.eu/home/disclaimer/html/index.en.html ("Disclaimer & Copyright")
- Date read: 2026-12-18 (the disclaimer page was read from a stored copy dated 2026-11-23).
- Endpoints: `eurofxref-daily.xml` (latest), `eurofxref-hist-90d.xml` (last 90 days) and, since ING-065, `eurofxref-hist.xml` (every date since 1999, read once by `ExchangeRateHistoryImportJob`), under `https://www.ecb.europa.eu/stats/eurofxref/`.
- Price unit: units of the currency per one euro (for example `USD` 1.0711 means 1.0711 US dollars per euro). The client does not convert; the job divides by the dollar rate (ING-022).
- Price basis: not applicable (exchange rates, not marketplace prices).

## Verify results

- (a) Both URLs answer with the documented shape: `gesmes:Envelope` root, `Cube time` per date, `Cube currency`/`rate` per currency, no document type declaration. The daily file had 29 currency entries plus the euro row the client adds, and USD was present. The 90-day file has 64 dates, from 2026-09-21 to 2026-12-17. **Confirmed, with one difference**: the daily file's time attribute is written with single quotes; the parser accepts either quote style.
- (b) The disclaimer allows free use of the information when the ECB is cited as the source (quoted: "When such information is distributed or reproduced, it must appear accurately and the ECB must be cited as the source."). The attribution text in the fragment names the source. **Confirmed.** Modified data must be stated as modified (not applicable: the client stores the published values).

## Fixtures

The sandbox could not reach the bank's host for a download, so `Fixtures/eurofxref-daily-documentation-example.xml` and `Fixtures/eurofxref-hist-90d-documentation-example.xml` are hand-built from the documented shape, not live responses. Only the USD rate 1.0711 for 2026-12-17 was read from the live feed (through a page reader); the other rates in the fixtures are illustrative test values.

`Fixtures/eurofxref-hist-documentation-example.xml` (ING-065) is hand-built too: 4 dates (1999-01-04, 2020-03-16, 2020-03-17, 2026-12-17) with illustrative rates; the full history file could not be downloaded.

The connector ships enabled (`Enabled` true since ING-065; owner approved all data sources on 2026-12-18).
