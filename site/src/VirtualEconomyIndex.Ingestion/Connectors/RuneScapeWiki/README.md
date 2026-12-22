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
- `OldSchoolRuneScapeCatalogueImportJob` reads the item list once a day. `OldSchoolRuneScapeHistoryImportJob` reads the published daily series of one item per run and each item once, the most traded first: at most 288 requests a day, 1,000 items in about 3.5 days.
- Request rate promised to the source: at most one request per address every 5 minutes, except that each of the up to 1,000 series is read once, spread out as above.
- Switch everything off: `Connectors:RuneScapeWiki:Enabled` false.
- RuneScape 3 is served by the same host (`api/v1/rs/...`) and is not built.
