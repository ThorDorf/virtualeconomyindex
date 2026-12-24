# Price sources for Yu-Gi-Oh! cards

Task: EXP-052. Date of the record: 2026-12-22. Decisions applied: POS-6, DATA-1, DATA-3, DATA-5, DATA-10.

**Verdict: TCGCSV is used, chosen by the owner on 2026-12-22** with its risk known: it passes on TCGplayer market prices, and TCGplayer's terms are reported to forbid commercial use of its prices, also when they come through a third party (`docs/expansion/sources/pokemon-cards.md`). TCGplayer may ask us to stop. One setting switches the prices off without a new build: `Connectors:TcgCsvYuGiOh:Enabled` and `DisplayEnabled`. If that happens, JustTCG is the best alternative found: a paid source that licenses public display in writing.

## Sources compared

Read on 2026-12-22 as stored copies of the pages, unless another date is given.

| Source | May a site that earns money show the prices? | Cost | History |
|---|---|---|---|
| JustTCG, `https://justtcg.com/terms` | Yes, on a paid plan. Section 7.1 allows to "display current prices, historical trends, and percentage changes to end users within a consumer-facing application". Advertising is not mentioned | From $19 a month (10,000 requests a month, 100 cards a request), all card games together | Offered; the longest period is not verified |
| TCGCSV, `https://tcgcsv.com/faq` | No, by TCGplayer's terms as reported | Free | Daily files since 2024-02-08, reported |
| Cardmarket | Only with prior written agreement, clause 9 of its terms. Second-hand: `https://github.com/colombod-personal/the-vault/pull/292`, read there on 2026-10-07; the terms page could not be opened | Not known | None found |
| CardTrader, `https://static.cardtrader.com/en/pages/terms-of-service` | Prices are given on request, each case is judged. Scraping needs permission | Not stated | None found |
| TickerMint, `https://tickermint.cards/developers` | On a commercial plan with a visible link, but its prices are TCGplayer market prices too | From $49 a month | Yu-Gi-Oh! since September 2026 |
| PriceCharting, `https://www.pricecharting.com/api-documentation` | Only with a commercial licence and written permission | On request | Not offered |
| YGOPRODeck, `https://ygoprodeck.com/api-guide/` | Not answered. It relays prices of TCGplayer, Cardmarket and others, so their terms reach it. Usable for set codes and rarities | Free | None |

Limits of JustTCG to keep: the right to use stored prices ends with the subscription (section 7.2), and its prices may not be part of a pricing API or a data export of ours (sections 7.2 and 7.3). Card prices must therefore stay out of our public API and downloads.

## How this record was made

- Search results and stored copies of pages, read on 2026-12-22. tcgcsv.com was read live the same day.
- Nothing was guessed: what could not be read is marked "not verified".

## Verify results for TCGCSV

| Item | Result |
|---|---|
| Endpoint needs no key | Verified live: `/tcgplayer/2/groups`, `/tcgplayer/2/<group>/products` and `/tcgplayer/2/<group>/prices` answer 200 |
| Category of Yu-Gi-Oh! | 2, verified live: 662 groups. A group with a future `publishedOn` is an announced set |
| Fields | Product: `extendedData` holds `Number` (`LOB-027`) and `Rarity`. Price: one row per edition in `subTypeName` (`Unlimited`, `1st Edition`), with `marketPrice` |
| Prices left out | A `marketPrice` whose `lowPrice`, the cheapest offer, is more than 3 times higher (`MaximumOfferToMarketPriceRatio`): it is left over from an old sale. On 2026-12-23 that was 220 of the 11,020 Yu-Gi-Oh! prices of 3 dollars or more, such as Blue-Eyes White Dragon SDK-001 1st Edition at $469.95 with offers from $2,500. The daily archive carries `lowPrice` too and has the same rule |
| Example | Aqua Madoor LOB-027: Unlimited 0.54, 1st Edition 13.02. Not compared with tcgplayer.com yet, so the unit (United States dollars) is not verified |
| History (DATA-10) | Verified live: `/archive/tcgplayer/prices-<date>.ppmd.7z` answers for 2024-02-08 (2.1 MB) and 2026-12-20 (4.3 MB), all card games together |
| Reliability of the history | The archive answered 403 from September 2026 ("temporarily removed due to rising server costs and its growing moderation burden") and was found working again on 2026-11-01, with files up to 2026-10-30. The daily addresses kept working. Sources: `https://github.com/mtgban/mtgban-website/pull/672`, `https://github.com/mtgban/mtgban-website/issues/1226` |
| Permission | Its questions page: "Permission is implicit." and "You must be very careful in this space if you are seeking to profit." This does not settle TCGplayer's own terms |
| Pictures and names | Not used. Names are used as plain words; no publisher logo, no claim of endorsement |

## Conditions

1. A 403 on an archive day pauses the history import only. Daily prices and the release of the game never wait for it.
2. Each archive day is downloaded once and read for every card game that still waits for it. A game added after another has finished its history needs its days again.
3. No card pictures.
4. Every price names its source (DATA-3). The raw price list is never offered as a download (DATA-5).
5. Switch off on a complaint: `Connectors:TcgCsvYuGiOh:Enabled` and `DisplayEnabled`.

## Limits of use

The source asks for an identifiable `User-Agent`, about 100 milliseconds between requests and at most 10,000 requests in 24 hours, and it updates once a day. A price list of Yu-Gi-Oh! takes about 1,320 requests, four a second, once per build.

## Still to check

One price against the page of the same card on tcgplayer.com, by eye. That site cannot be opened from the build environment.
