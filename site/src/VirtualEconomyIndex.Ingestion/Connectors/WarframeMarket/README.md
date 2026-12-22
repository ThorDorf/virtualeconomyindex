# Warframe connector

- Prices, item list and sets: `https://api.warframe.market`, no key. One item per request, so a poll asks for 24 items every 5 minutes and the next poll goes on from there. About 1,200 prices take 4 to 5 hours, inside the 6 hours a price counts as current. We send at most 2 requests per second; client libraries report a limit of 3 and a pause of 10 to 15 minutes for going over it.
- Daily history and trades: `https://relics.run`, a community project that keeps the daily figures of warframe.market since 2021. No key, one file of about 3 MB per day with every item.
- Source record: `docs/expansion/sources/warframe-market.md`.

## Behaviour

- `LowestPrice` is the lowest sell order among the best orders of players who are online, `HighestBuyOrderPrice` the highest buy order. The names of the players are never read out of a response.
- A mod or an arcane has two prices: unranked and at its highest rank. The identifier of a rank is `arcane_energize:5`.
- `WarframeCatalogueImportJob` fills the catalogue to 1,000 items: those with the most platinum spent on them on the last published day, and the parts of their sets. An item stays once it is in, and others join only while there is room, because more prices than about 1,700 could not be read within 6 hours. Items with several versions (relics, fish), stars or charges are left out.
- `WarframeSetPartsImportJob` asks once for the parts of each set. The item page compares the set with the sum of its parts.
- `WarframeHistoryImportJob` reads a year of days, one request each, and afterwards the new days. When items have joined, it reads the year again. A day or an item without a readable answer is skipped and logged.
- Switch everything off: `Connectors:WarframeMarket:Enabled` false.

## Fixtures

The build environment cannot reach the hosts. The fixtures were written from answers read on 2026-12-21 and 2026-12-22, with fewer items and without the names of players. Those with `constructed` in the name are made up.
