# Price sources for Yu-Gi-Oh! cards

Task: EXP-052. Date of the record: 2026-12-22. Decisions applied: POS-6, DATA-1, DATA-3, DATA-5, DATA-10.

**Verdict: TCGCSV blocked until the owner decides.** It passes on TCGplayer market prices, and TCGplayer's terms are reported to forbid commercial use of its prices, also when they come through a third party (`docs/expansion/sources/pokemon-cards.md`, commit 4a3b5051). Prices stay switched off until the owner decides. The best alternative found is JustTCG, a paid source that licenses public display in writing.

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

- Search results and stored copies of pages, read on 2026-12-22. Nothing was read from tcgcsv.com itself.
- Nothing was guessed: what could not be read is marked "not verified".

## Verify results for TCGCSV

| Item | Result |
|---|---|
| Endpoint needs no key | Not verified live. Other projects read `/tcgplayer/<category>/groups` and `/tcgplayer/<category>/<group>/prices` without one |
| Category of Yu-Gi-Oh! | 2, not verified live |
| Price unit | United States dollars, not verified live |
| History (DATA-10) | One 7z file per day under `/archive/tcgplayer/`, about 4 MB, for all games together; first day 2024-02-08, not verified live |
| Reliability of the history | The archive answered 403 from September 2026 ("temporarily removed due to rising server costs and its growing moderation burden") and was found working again on 2026-11-01, with files up to 2026-10-30. The daily addresses kept working. Sources: `https://github.com/mtgban/mtgban-website/pull/672`, `https://github.com/mtgban/mtgban-website/issues/1226` |
| Permission | The site's questions page is reported to say that permission is implicit and to advise care when seeking profit. Not read by this task |
| Pictures and names | Not used. Names are used as plain words; no publisher logo, no claim of endorsement |

## Conditions if TCGCSV is used

1. A 403 on an archive day pauses the history import only. Daily prices and the release of the game never wait for it.
2. Each archive day is downloaded once and read for every card game we follow.
3. No card pictures.
4. Every price names its source (DATA-3). The raw price list is never offered as a download (DATA-5).
5. Switch off on a complaint: `Connectors:TcgCsv:Enabled` and `DisplayEnabled`.

## Before the game is published from TCGCSV

Read the live groups, products and prices of category 2, compare one card with tcgplayer.com, and read one archive day. Then correct the lines marked "not verified live".
