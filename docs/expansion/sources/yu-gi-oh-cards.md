# TCGCSV terms record (Yu-Gi-Oh! cards)

Task: EXP-052. Date of the record: 2026-12-22. Decisions applied: POS-6, DATA-1, DATA-3, DATA-5, DATA-10.

**Verdict: permitted with conditions, live check open.** Prices are TCGplayer market prices in United States dollars, passed on by tcgcsv.com. The build environment could not reach tcgcsv.com when this record was written, so no live answer has been read yet.

## How this record was made

- Search results and stored copies of pages, read on 2026-12-22. Nothing was read from tcgcsv.com itself.
- Nothing was guessed: what could not be read is marked "not verified".

## Verify results

| Item | Result |
|---|---|
| Endpoint needs no key | Not verified live. Other projects read `/tcgplayer/<category>/groups` and `/tcgplayer/<category>/<group>/prices` without one |
| Category of Yu-Gi-Oh! | 2, not verified live |
| Price unit | United States dollars, not verified live |
| History (DATA-10) | One 7z file per day under `/archive/tcgplayer/`, about 4 MB, for all games together; first day 2024-02-08, not verified live |
| Reliability of the history | The archive answered 403 from September 2026 ("temporarily removed due to rising server costs and its growing moderation burden") and was found working again on 2026-11-01, with files up to 2026-10-30. The daily addresses kept working. Sources: `https://github.com/mtgban/mtgban-website/pull/672`, `https://github.com/mtgban/mtgban-website/issues/1226` |
| Permission | The site's questions page is reported to say that permission is implicit and to advise care when seeking profit. Not read by this task |
| Pictures and names | Not used. Names are used as plain words; no publisher logo, no claim of endorsement |

## Conditions

1. A 403 on an archive day pauses the history import only. Daily prices and the release of the game never wait for it.
2. Each archive day is downloaded once and read for every card game we follow.
3. No card pictures.
4. Every price names its source (DATA-3). The raw price list is never offered as a download (DATA-5).
5. Switch off on a complaint: `Connectors:TcgCsv:Enabled` and `DisplayEnabled`.

## Before the game is published

Read the live groups, products and prices of category 2, compare one card with tcgplayer.com, and read one archive day. Then correct the lines marked "not verified live".
