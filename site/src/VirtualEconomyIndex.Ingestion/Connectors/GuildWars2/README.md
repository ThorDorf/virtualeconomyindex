# Guild Wars 2 connector

- Prices: `https://api.guildwars2.com/v2/commerce/prices`, no key, 200 items per request, every hour. The limit is 300 requests per minute; we send 1 per second.
- Item list, sales and daily history: `https://api.datawars2.ie`, a community project, no key, 1 request every 2 seconds.
- Source record: `docs/expansion/sources/guild-wars-2.md`.

## Behaviour

- `LowestPrice` is the lowest sell offer, `HighestBuyOrderPrice` the highest buy order.
- Prices are stored in copper (`GWCOPPER`), exactly as the source sends them. In gold a price of 36 copper would be 0.0036 and the reference price, which has two decimals, would be zero. The pages show coins: 19s 98c.
- `GuildWars2CatalogueImportJob` lists the 1,500 items with the most gold spent on them in a week. An item once listed stays.
- `GuildWars2HistoryImportJob` reads a year of daily prices and sales, 10 items per request, the most traded first, and afterwards the new days.
- Switch everything off: `Connectors:GuildWars2:Enabled` false.

## Fixtures

The build environment cannot reach the hosts. The fixtures were written from answers read on 2026-12-22, with fewer items.
