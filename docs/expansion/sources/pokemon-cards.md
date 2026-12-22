# Pokémon cards: source verification record

Task: EXP-038, step 1. Date of the record: 2026-12-22. Decisions applied: DATA-1, DATA-4.

**Verdict: blocked.** Prices exist behind several free addresses, but all of them come from TCGplayer or Cardmarket, and neither allows this use without written permission. No connector is built. EXP-039 waits.

| Source | Price data | Terms read | Result |
|---|---|---|---|
| Pokémon TCG API (`https://pokemontcg.io`) | TCGplayer and Cardmarket prices | Home page only: "The Pokémon TCG API is now part of **Scrydex**". It shows no terms | **blocked** by the terms of TCGplayer and Cardmarket |
| TCGdex (`https://tcgdex.dev`) | The same two marketplaces | `https://tcgdex.dev/faq`, `https://tcgdex.dev/markets-prices`: free, no key, no word on reuse of the prices | Prices **blocked**, as above. The catalogue (cards and sets) is open source, licence still to be read |
| TCGCSV (`https://tcgcsv.com`) | Daily copies of the TCGplayer prices, archive since 2024-02-08 | `https://tcgcsv.com/faq`: "You must be very careful in this space if you are seeking to profit." | **blocked** by the terms of TCGplayer |
| TCGplayer API | The source of the above | `https://help.tcgplayer.com/hc/en-us/articles/360061115874-TCGplayer-API-Terms-Conditions` | **blocked**, see below |
| Cardmarket API | The source of the above | `https://help.cardmarket.com/en/cardmarket-api`: "Currently, we are not accepting applications for access to the Cardmarket API." | **blocked** without written permission |
| Scrydex (`https://scrydex.com`) | Raw and graded prices, price history, several card games; from $29 a month, no free plan | `https://scrydex.com/terms` | **possible with written permission**: section 4 forbids to "Resell, sublicense, redistribute, mirror, or commercially exploit the Services" without prior written authorization |

## TCGplayer

- Forbidden: distributing its content to end users or third parties "for commercial or competitive purposes", combining its prices with other prices, and obtaining its prices from third parties that collected them through the API or by other automated means (paraphrased except the quotation).
- The last rule reaches every free copy above, so using a copy does not help.
- Access needs an approved application: "TCGplayer has sole discretion to grant or deny any request for API access."

## Way forward

1. Written permission from Scrydex to show prices and price history on a public site that carries advertising. This is the only one-step way found; it costs at least $29 a month. Also ask whether their own agreements with TCGplayer and Cardmarket cover display by a customer.
2. Until then the site does not collect or show Pokémon card prices.

## How this record was made

Web search and the web-fetch tool, which return stored copies and summaries, not live responses (copies of 2026-12-21 and 2026-12-22). Text in quotation marks is wording the tool returned. No live call was made: the sandbox cannot reach these hosts. `docs/expansion/owner-permissions.md` lists the Pokémon TCG API and Cardmarket as not covered by the owner's approvals.
