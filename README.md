# Virtual Economy Index

**What is a rare skin, a trading card or a pile of game gold worth today?** Prices, price history and marketplaces for the items of 16 games, on one neutral site.

### [virtualeconomyindex.com](https://virtualeconomyindex.com/) · [Free price data](https://virtualeconomyindex.com/api/docs/)

[![The front page of Virtual Economy Index: the price and price history of an AWP Dragon Lore, above a row of 16 games to choose from](.github/images/front-page.jpg)](https://virtualeconomyindex.com/)

## Free price data

Prices from Counter-Strike 2, Rust, Dota 2 and Team Fortress 2 as JSON. Try it now, no key needed:

```
curl https://virtualeconomyindex.com/api/v1/games/cs2/items/kilowatt-case
```

```json
{
  "data": {
    "slug": "kilowatt-case",
    "name": "Kilowatt Case",
    "pageAddress": "https://virtualeconomyindex.com/cs2/cases/kilowatt-case/",
    "variants": [{
      "slug": "standard",
      "name": "Standard",
      "referencePrice": {
        "amount": 0.08,
        "calculatedAtUtc": "2026-12-24T11:06:21Z",
        "isCurrent": true,
        "marketplaceCount": 4
      }
    }]
  },
  "meta": {
    "generatedAtUtc": "2026-12-24T11:10:05.5361293Z",
    "attribution": "Data: virtualeconomyindex.com",
    "currencyCode": "USD"
  }
}
```

A [free key](https://virtualeconomyindex.com/api/docs/) gives you 5,000 requests a day and every price of a game in one file. The same page has programs to copy for Python, JavaScript, C# and Google Sheets, and says how you may use the data.

## The games

[Counter-Strike 2](https://virtualeconomyindex.com/cs2/) · [Rust](https://virtualeconomyindex.com/rust/) · [Dota 2](https://virtualeconomyindex.com/dota2/) · [Team Fortress 2](https://virtualeconomyindex.com/tf2/) · [Old School RuneScape](https://virtualeconomyindex.com/osrs/) · [RuneScape 3](https://virtualeconomyindex.com/rs3/) · [Guild Wars 2](https://virtualeconomyindex.com/gw2/) · [Path of Exile](https://virtualeconomyindex.com/poe/) · [Path of Exile 2](https://virtualeconomyindex.com/poe2/) · [Warframe](https://virtualeconomyindex.com/warframe/) · [Pokémon Cards](https://virtualeconomyindex.com/pokemon/) · [Final Fantasy XIV](https://virtualeconomyindex.com/ffxiv/) · [EVE Online](https://virtualeconomyindex.com/eve/) · [Hypixel SkyBlock](https://virtualeconomyindex.com/hypixel-skyblock/) · [Yu-Gi-Oh! Cards](https://virtualeconomyindex.com/yu-gi-oh/) · [Albion Online](https://virtualeconomyindex.com/albion/)

## Neutral

We sell no items and own no marketplace, and nobody can pay for a better place in a table. Some links to marketplaces earn us money; they are marked and never change the order. [How prices are worked out](https://virtualeconomyindex.com/methodology/)

Writing about game items? [Press page](https://virtualeconomyindex.com/press/) · Questions or a wrong price? contact@virtualeconomyindex.com

<sub>Not affiliated with or endorsed by any game publisher or marketplace. All trademarks belong to their owners.</sub>
