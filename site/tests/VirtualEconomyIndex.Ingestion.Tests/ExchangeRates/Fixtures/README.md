Both files are hand-built from the documented shape of the ECB feed (`gesmes:Envelope`, `Cube time`, `Cube currency`, `Cube rate`), not live responses: the sandbox proxy refused the bank's host. The USD rate of 1.0711 for 2026-12-17 in the daily file was read from the live feed through a page reader on 2026-12-18; the other rates are illustrative values for tests.

`eurofxref-hist-documentation-example.xml` is hand-built from the documented shape (the sandbox could not download the full history file); its rates, including the 2020-03-16 row, are illustrative test values, not live data.
