# Albion Online source verification record (Albion Online Data Project)

Task: EXP-053. Date of the record: 2026-12-22.

## Verdict

**used on the owner's decision.** Thor chose the game on 2026-12-22, knowing that the source is free and run by players. The project states no licence and no commercial terms. Its site quotes the publisher's position on reading the market: "As long as you just look and analyze we are ok with it."

Conditions:
1. The project is named and linked beside the prices.
2. No logos and no item pictures. Item names are plain text.
3. Nothing that sells silver, gold or accounts for money.
4. If the project or Sandbox Interactive objects, switch it off: `Connectors:Albion<City>:Enabled` and `DisplayEnabled` to false for the seven cities, and the two jobs `AlbionOnlineCatalogueImportJob` and `AlbionOnlineHistoryImportJob`.

## Live answers, 2026-12-22

| Item | Result |
|---|---|
| Server | `https://europe.albion-online-data.com`; the Americas and Asia have servers of their own |
| Prices | `/api/v2/stats/prices/{items}.json?locations=&qualities=`, lowest and highest sell and buy order per city, each with the time a player saw it; 0 with the year 1 for "never" |
| Trades | `/api/v2/stats/history/{items}.json?...&time-scale=24`, daily average price and units; about 175 days back |
| Limits | 180 requests a minute, 300 in five minutes, addresses up to 4,096 characters; above that it answers 429. One round of prices takes about 60 requests, the history of all items about 80 |
| Items | 11,018 identifiers asked: 5,301 with an offer in normal quality, 5,257 of them seen within 24 hours, 3,374 within 6 hours. The source forgets an offer after about a day |
| Cities | 2,034 identifiers with three or more cities within 24 hours; the median of dearest over cheapest city is 1.34 |
| Odd offers | single absurd offers exist, for example 889,990,000 for a drake that has no other offer. They are why the game is in `ReferencePrice:GamesComparedWithDailyClose` |
| Names | https://github.com/ao-data/ao-bin-dumps, `formatted/items.txt` and `items.json` |

## Not read

The Black Market (nobody can buy there), qualities above normal, the other two servers, and the older history that the project offers as database dumps.
