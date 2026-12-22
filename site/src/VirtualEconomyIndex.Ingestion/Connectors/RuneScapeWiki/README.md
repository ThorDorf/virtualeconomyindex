# RuneScape Wiki connector (Old School RuneScape)

- Host: `https://prices.runescape.wiki/`, no key. Documentation: https://oldschool.runescape.wiki/w/RuneScape:Real-time_Prices
- Source record: `docs/expansion/sources/runescape-wiki.md`. Attribution: "Prices from the RuneScape Wiki real-time prices".
- User-Agent: names the site and its contact address, from the shared ingestion configuration.

## Not seen live

The host cannot be reached from the build environment. The fixtures (`*-constructed.json`) are written by hand from the documentation; they are not recorded responses.

- The addresses are those of version 1 (`api/v1/osrs/...`). A manual check on 2026-12-20 read `mapping`, `24h` and `timeseries` there. The documentation now describes version 2 and says version 1 may be removed. The addresses are configuration.
- `latest` was not called by anybody yet, and the names of the volume fields (`highPriceVolume`, `lowPriceVolume`) come from the documentation only.
- Check after the first deployment, before the game is released: the first poll matches several thousand items, one item has the price and volume the wiki shows, and one imported history has about 365 days.

## Behaviour

- One poll is two requests: the latest trades of all items, and the volumes of the last 24 hours. A missing volume answer does not stop the prices.
- The latest instant-buy price is `LowestPrice`, the latest instant-sell price is `HighestBuyOrderPrice`. A trade older than `MaximumPriceAgeHours` (72) gives no price.
- Prices are in game coins (`OSRSCOINS`) and are never converted (decision URL-3).
- `OldSchoolRuneScapeCatalogueImportJob` reads the item list once a day. `OldSchoolRuneScapeHistoryImportJob` reads the published daily series, each item once and the most traded first: 10 items per run, 2 seconds apart, so 150 items in about 75 minutes and 1,000 in about 9 hours. Both numbers are configuration (`HistoryImport:OldSchoolRuneScape`).
- Request rate: the source sets no limit and asks not to be loaded with several large requests per second. The prices are read every 5 minutes with two requests.
- Switch everything off: `Connectors:RuneScapeWiki:Enabled` false.
- RuneScape 3 is served by the same host (`api/v1/rs/...`) and is not built.
