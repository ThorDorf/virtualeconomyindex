# Scryfall terms record (Magic: The Gathering, second-vertical pilot)

Archiving the daily bulk file may start now: no published rule of Scryfall forbids storing the prices (point 7), and archiving is not display (`docs/08-data-sources-and-compliance.md` section 4.1, decision DATA-1).

Task: EXP-041. Date of the record: 2026-12-18. Decisions applied: POS-6, DATA-1, DATA-3, DATA-4, DATA-5, SEO-1.

## How this record was made

- Every page below was read on 2026-12-18 with the web-fetch tool. The sandbox blocks direct requests to `scryfall.com` and `api.scryfall.com`, so no page was opened in a browser and no live API response was recorded.
- The fetch tool served stored copies of the Scryfall pages and did not report their dates. The stored copy of the bulk-data page lists files "last updated on 2025-01-15", so these copies may be from January 2025. The Wizards of the Coast Fan Content Policy copy was retrieved on 2026-12-18.
- The fetch tool refuses to copy long passages word for word. Text in quotation marks below is exact wording as the tool returned it; text marked "Paraphrase" is the tool's restatement, not Scryfall's words. Whoever sends the permission question (OWN-035) or builds the connector (EXP-042) should re-read the live pages and correct this record if a rule differs.
- Words used at the end of each section: **allowed** means the published rules permit the use this plan makes for that point; **not allowed** means they forbid it; **not answered** means they do not settle it explicitly, so it is asked in writing where it is one of points 1, 2, 6 and 7 (`docs/expansion/sources/scryfall-permission-question.md`).

## Values for the connector (EXP-042)

| Key | Value |
|---|---|
| `TermsUrl` | `https://scryfall.com/docs/api` (the page that holds Scryfall's data guidelines and image guidelines) |
| `TermsReviewedOnDate` | `2026-12-18` |
| `AttributionText` | `Prices from Scryfall (TCGplayer market price, United States dollars)`, shown with a link to `https://scryfall.com/` (see point 9 for why it names TCGplayer and how it must not read as endorsement) |
| Request headers | `User-Agent` as `Ingestion:UserAgent` (`docs/08` section 1.2 rule 1, which names the application and its version as Scryfall requires) and `Accept: application/json` |
| Rate limit | `RateLimit:TokenLimit` 1, `RateLimit:TokensPerPeriod` 1, `RateLimit:PeriodSeconds` 1: one request per second, slower than Scryfall's limit of 10 per second (point 8) |
| Polling interval | 10800 seconds for the bulk-data listing; the `default_cards` file is downloaded only when its `updated_at` changes (EXP-042), which is at most twice a day (point 8) |

## Point 1. Display on a site that will carry advertising

- Sources: `https://scryfall.com/docs/api` (section on use of Scryfall data), `https://scryfall.com/docs/terms`, `https://company.wizards.com/en/legal/fancontentpolicy`. Read 2026-12-18.
- Scryfall's API page. Paraphrase: card data and images are provided free of charge, mainly for creating more Magic software, doing research, or making community content about Magic and related products, with reference to the Wizards of the Coast Fan Content Policy. The tool reported that "The page doesn't mention ads or advertising."
- Scryfall's terms of service: "Scryfall is not for advertising, trades, or sales." This sentence governs what users post on scryfall.com, not what an API consumer shows on its own site, so it does not answer the point.
- Fan Content Policy (the publisher's rule, which Scryfall's page refers to): sponsorships, ad revenue and donations are allowed "so long as it doesn't interfere with the Community's access." This permits advertising on fan content about Magic; it is not Scryfall's answer about its own price data.
- Result: Scryfall's own rules neither allow nor forbid showing its prices on a site with advertising.

**not answered**

## Point 2. The rule against paywalling

- Source: `https://scryfall.com/docs/api` (data guidelines). Read 2026-12-18.
- Rule. Paraphrase: do not paywall Scryfall data; do not require payments, surveys, subscriptions, content ratings, joining chat servers or following channels in exchange for access; if the software has accounts, end users must be able to access card data anonymously or with a free account.
- Fan Content Policy, rule 1: "One word: F-R-E-E"; you cannot require "payments, surveys, downloads, subscriptions, or email registration" to access fan content.
- What the rule settles: card pages, and every Scryfall-derived price on them, must stay free and reachable without an account. This is already the plan (rule E3 of `docs/tasks/EXP-expansion.md`, decision DATA-5).
- What it does not settle: whether our own features built on stored Scryfall prices (alerts, history beyond 90 days, exports on card pages) are "Scryfall data" behind a paywall or our own derived data. Until a written answer arrives, card pages are excluded from Plus and Pro features (`docs/08` section 4.1 point 2).

**not answered**

## Point 3. The rule against plain repackaging

- Source: `https://scryfall.com/docs/api` (data guidelines). Read 2026-12-18.
- Rule. Paraphrase: do not simply repackage, republish or proxy Scryfall data; the software must add value for end users.
- Our use: a card page is released only when it shows our stored price history, liquidity where available, index membership or a calculation, never a restated price alone (decision SEO-1; single-source rule of `docs/02-product-specification.md` section 2.7, which EXP-045 builds). That is added value in the sense of the rule. No page, export or API response passes the bulk file on.

**allowed**

## Point 4. Price freshness

- Sources: `https://scryfall.com/docs/api/bulk-data`, `https://scryfall.com/docs/api/rate-limits`, `https://scryfall.com/docs/faqs/where-do-scryfall-prices-come-from-7`. Read 2026-12-18.
- Bulk-data page: "Card objects in bulk data include price information, but prices should be considered dangerously stale after 24 hours." Paraphrase of the following text: use them only to track trends or give a general estimate of card value; they are not updated often enough for a storefront or sales system, and such use is at your own risk. The page also says "Bulk data is only collected once every 12 hours."
- Price FAQ: "Scryfall syncs prices from each of our affiliates every 24 hours."
- Rate-limits page. Paraphrase: prices update once a day, so fetching more often than every 24 hours returns no new prices.
- Our use: showing the price with the date of the price file (DATA-3), as a trend and value estimate, never as a shop price. The 6-hour "current" limit of `docs/02-product-specification.md` section 2.3 cannot be met by a daily file; the proposal for this is "Points for the owner" (b) below.

**allowed**

## Point 5. Current prices only, or history

- Sources: `https://scryfall.com/docs/api/cards` (field `prices` of the Card object), `https://scryfall.com/docs/api/bulk-data`. Read 2026-12-18.
- Card object, field `prices`: "An object containing daily price information for this card, including usd , usd_foil , usd_etched , eur , eur_foil , eur_etched , and tix prices, as strings."
- The tool reported that the Card object page "doesn't mention price history" and that the bulk-data page "doesn't say whether bulk files contain only current prices or any price history". No documented endpoint returns past prices.
- Result: each file carries one price per finish and currency, the day's price only. History exists only from the day our archive starts, so archiving must start in phase 0 (DATA-1); it can start now (first line of this record, point 7). Nothing is backfilled.

**allowed**

## Point 6. Where the prices come from, and whether that is one source or two

- Sources: `https://scryfall.com/docs/faqs/where-do-scryfall-prices-come-from-7`, `https://scryfall.com/docs/api`. Read 2026-12-18.
- United States dollars: the "TCGplayer market price (not TCGplayer low, mid, or high)."
- Euro: Cardmarket's "Trend Price, one-day average, seven-day average, average price, or suggested price, whichever is available."
- Prices are synced "from each of our affiliates" every 24 hours.
- The tool reported no statement on either page about reusing these prices, and nothing about the terms or database rights of TCGplayer or Cardmarket reaching a site that republishes the prices through Scryfall.
- Result: the origin is confirmed (TCGplayer for dollars, Cardmarket for euro). Whether Scryfall's permission covers republishing a marketplace's prices is not answered. Cardmarket needs written permission before any use (`docs/08` section 4), so `prices.eur` is never read (EXP-042). With only the dollar price in use, Scryfall relays one marketplace; the eligibility proposal is "Points for the owner" (a).

**not answered**

## Point 7. Permanent price history and use in our own indexes

- Sources: `https://scryfall.com/docs/api`, `https://scryfall.com/docs/api/rate-limits`, `https://scryfall.com/docs/api/bulk-data`, `https://scryfall.com/docs/terms`. Read 2026-12-18.
- API page and rate-limits page. Paraphrase: cache downloaded data or process it locally for at least 24 hours; use the bulk data files for large numbers of lookups of names or prices.
- Bulk-data page. Paraphrase: bulk prices may be used "to track trends or provide a general estimate of card value".
- Terms of service: "Price data is for informational purposes only." The tool reported no clause on storing or archiving card data; the storage clauses cover only content that users post.
- Result: nothing forbids storing the daily prices, and tracking trends is a named use, so archiving may start before the answer arrives. Whether a permanent history and our own indexes built from it are acceptable (DATA-1, DATA-5) is not answered explicitly. No index uses Scryfall data in the pilot.

**not answered**

## Point 8. Request rules

- Sources: `https://scryfall.com/docs/api`, `https://scryfall.com/docs/api/rate-limits`, `https://scryfall.com/docs/api/bulk-data`, `https://scryfall.com/blog/user-agent-and-accept-header-now-required-on-the-api-225`, `https://scryfall.com/docs/faqs/i-m-having-trouble-accessing-the-scryfall-api-or-i-m-blocked-17`. Read 2026-12-18.
- Headers (blog): "You now must provide a User-Agent header and an Accept header." The User-Agent "should reflect the name and version of your application"; "Do not allow HTTP libraries to choose the header for you." "The Accept header must be present, but you can provide a generic preference." Access FAQ: requests without an Accept header "are often flagged as junk."
- Rate limit. Paraphrase of the rate-limits page: 2 requests per second for `/cards/search`, `/cards/named`, `/cards/random` and `/cards/collection`; 10 per second for all other methods (which includes `/bulk-data`); the file origins on `*.scryfall.io` have no rate limit. Exceeding the limit returns HTTP 429, which blocks access for 30 seconds; continuing to overload the API may lead to a temporary or permanent ban; ignoring 429 responses is not acceptable. Access FAQ: keep API traffic "under 10 requests per second"; "we may permanently block your access to our API."
- Transport. Paraphrase: HTTPS with TLS 1.2 or later only; plain HTTP is not honoured; responses are UTF-8; use `https` addresses directly to avoid redirects.
- Bulk file. Bulk data is "only collected once every 12 hours"; download addresses change their timestamp each day. File size as the stored copy lists it (uncompressed): Default Cards 462 MB (EXP-042 verifies the current size).
- Our use: one request to `https://api.scryfall.com/bulk-data` every 3 hours, and one download of the `default_cards` file from its `download_uri` only when its `updated_at` changes, from one server with the headers and rate limit in "Values for the connector" above. On HTTP 429 the connector procedure (`docs/08` section 1.2 rule 3) pauses for at least 15 minutes, longer than Scryfall's 30-second block.

**allowed**

## Point 9. Card images, card names and attribution

- Sources: `https://scryfall.com/docs/api` (image guidelines and data guidelines), `https://company.wizards.com/en/legal/fancontentpolicy` (last updated November 15, 2017). Read 2026-12-18.
- Image guidelines. Paraphrase: do not cover, crop or clip off the copyright or artist name; do not distort, skew or stretch card images; do not blur, sharpen, desaturate or colour-shift them; do not add watermarks, stamps or logos; do not display images in a way that implies someone other than Wizards of the Coast created the card or that it is from another game; when using `art_crop`, list the artist name and copyright elsewhere in the same interface or show the full card image there too. Repeated mishandling may lead Scryfall to restrict or block API access.
- Attribution. Paraphrase: Scryfall's pages ask for no particular credit wording; they forbid using the Scryfall name or logo in a way that implies Scryfall endorses the site. The attribution text above names Scryfall as the source of the price and does not use its logo.
- Card names and the Fan Content Policy. Fan content must be free (point 2). It must carry a notice that "[Title of your Fan Content] is unofficial Fan Content permitted under the Fan Content Policy", with "Not approved/endorsed by Wizards" and "Portions of the materials used are property of Wizards of the Coast." "Don't use Wizards' logos and trademarks"; the FAQ adds that "we don't allow anyone to sell Wizards-related content without our permission." Advertising is allowed as long as it does not interfere with the community's access.
- Result: card names and unaltered card images may be used on free pages that carry the fan content notice and no Wizards logo. The pages show them since 2026-12-23 ("Points for the owner" (c)). The notice must appear on pilot pages before release; which task places it is listed as follow-up in `docs/tasks/done/EXP-041.md`.

**allowed**

## Points for the owner

`docs/02-product-specification.md` section 2.7 leaves two points unsettled. Each has the proposal this plan builds unless the owner decides otherwise in the pull request of this task.

**(a) Eligibility rule for Scryfall card pages.** Proposal: card pages built on Scryfall fall under the single-source rule of section 2.7 (at least 30 days of history and a current price from the one source), not under PROD-5 (3 marketplaces). Only the United States dollar price (`prices.usd`, the TCGplayer market price) is used, because the euro price comes from Cardmarket, which needs written permission before any use (`docs/08` section 4.1 point 6). Scryfall therefore relays one marketplace and counts as one source.

**(b) What "current" means for a daily file.** Proposal: "current" keeps the 6-hour meaning of section 2.3. It is met by polling the bulk-data listing every 3 hours (EXP-042): a poll that finds the same file confirms each price as still published, so the "last confirmed" time is never older than about 3 hours while Scryfall keeps publishing. The page shows the date of the price file, not only the poll time (DATA-3).

**(c) Card images.** Proposal: card images are not used in the pilot, so the "image" part of the item gate (`docs/02-product-specification.md` section 3) is switched off for the pilot game (EXP-045). Point 9 shows images could be used under conditions; using them is a later decision. Decided 2026-12-23: the pages show the whole, unaltered pictures under the conditions of point 9. Nothing is laid over a picture, it is never cropped, faded or tinted, only its corners are rounded where the printed card is round, and the notice stands on the page of the game, on every card page and in the footer.

## Fallback trigger (POS-6)

The pilot switches to Old School RuneScape if any of these happens:

1. Scryfall answers "no" to any question of `docs/expansion/sources/scryfall-permission-question.md`, recorded by OWN-035 or in this record;
2. no answer from Scryfall has arrived when EXP-046 is due.

When it switches, the completion note of EXP-041 or OWN-035 says so; EXP-042 to EXP-044 are closed as not done; a senior model writes their replacements from EXP-008, EXP-009 and EXP-010 restricted to the game `osrs`; EXP-045 and EXP-046 run unchanged with the slug `osrs` (`docs/tasks/EXP-expansion.md`, "Fallback"). On a "no", the connector's `Enabled` and `DisplayEnabled` are set to false the same day (DATA-6) and the data is not used.

This record does not trigger the fallback: no published rule says "no" to the pilot's use, and four points (1, 2, 6, 7) are open.
