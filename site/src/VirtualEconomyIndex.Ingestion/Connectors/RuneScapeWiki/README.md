# RuneScape Wiki connector (Old School RuneScape and RuneScape 3)

- Host: `https://prices.runescape.wiki/`, no key. Documentation: https://oldschool.runescape.wiki/w/RuneScape:Real-time_Prices
- Source record: `docs/expansion/sources/runescape-wiki.md`. Attribution: "Prices from the RuneScape Wiki real-time prices".
- User-Agent: names the site and its contact address, from the shared ingestion configuration.

## Checked live on 2026-12-22

Every address of both games was called once and has the shape of the fixtures. The fixtures named constructed are written by hand; the recorded ones are parts of real responses.

- RuneScape 3 exists in version 2 only (`api/v2/rs/...`); its history starts on 2026-07-23. Version 2 says the step of its series, and anything but days is refused.

- Old School RuneScape uses version 1 (`api/v1/osrs/...`). The documentation says version 1 may be removed; `api/v2/osrs/...` answers the same way. The addresses are configuration.
- Check after the first deployment, before the game is released: the first poll matches several thousand items, one item has the price and volume the wiki shows, and one imported history has about 365 days.

## Behaviour

- One poll is two requests: the latest trades of all items, and the volumes of the last 24 hours. A missing volume answer does not stop the prices.
- The latest instant-buy price is `LowestPrice`, the latest instant-sell price is `HighestBuyOrderPrice`. A trade older than `MaximumPriceAgeHours` (72) gives no price.
- Prices are in the coins of the game (`OSRSCOINS`, `RSCOINS`) and are never converted (decision URL-3).
- Each game has its own connector and its own jobs from the same classes; the names below start with `RuneScape3` for the other game. `OldSchoolRuneScapeCatalogueImportJob` reads the item list once a day. `OldSchoolRuneScapeHistoryImportJob` reads the published daily series, each item once and the most traded first: 10 items per run, 2 seconds apart, so 150 items in about 75 minutes and 1,000 in about 9 hours. Both numbers are configuration (`HistoryImport:OldSchoolRuneScape`).
- Request rate: the source sets no limit and asks not to be loaded with several large requests per second. The prices are read every 5 minutes with two requests.
- Switch everything off: `Connectors:RuneScapeWiki:Enabled` and `Connectors:RuneScape3Wiki:Enabled` false.
