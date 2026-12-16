# 04 - Traffic, growth and retention playbook

> **Owner decision, 2026-12-16: build everything as planned.** Features this document calls conditional on a demand test or a gate are built in their phase regardless; the tests and gates run as measurement only (decision EVD-3 in `01-decisions.md`, which wins over this document).

Date: 2026-12-16. Status: plan. Binding source: `docs/01-decisions.md`. Where this document and the decisions file disagree, the decisions file wins.

**Revision note (2026-12-16).** This document was revised after the evidence review (`docs/research/08-evidence-search.md`, `docs/research/09-evidence-demand-and-traffic-model.md`, `docs/research/10-evidence-product-and-revenue.md`; decisions EVD-1 to EVD-7). The assumption register and the validation experiments are in `docs/14-assumptions-evidence-and-validation.md`. Any figure marked "estimate" is a planning assumption, not a measurement. A channel or feature marked "conditional" keeps its specification here but is built only after its demand test has passed (EVD-3; gate C in EVD-6); its phase is the earliest phase in which it may be built.

Scope: every traffic source except organic search (covered in the search engine optimisation document), plus retention and digital public relations. Readers: artificial intelligence coding agents that build the automated parts, and the owner who does the human parts.

How to read it:

- "Built" means an automated part, written as a specification. Growth automation lives in `site/src/VirtualEconomyIndex.Worker/Distribution/` and `extension/` (workstream GRO); senders live in `site/src/VirtualEconomyIndex.Notifications/` (workstream ACC); the API and embeds live in `site/src/VirtualEconomyIndex.Api/` (workstream API).
- "Owner" means a task only the human can do, with time per week.
- "Phase" refers to phases 0 to 5 in section 10 of the decisions file. "Month N" counts from the start of phase 0.
- "(Verify)" marks a figure the research could not confirm on a primary source. The first task that depends on it must confirm it. All forecasts and targets in this document are planning estimates, not measurements.
- All times are Coordinated Universal Time unless a line says otherwise. Every schedule, threshold, limit and switch named here is a configuration value (TECH-13).
- Rule that applies to every section (POS-5): no money, links, sponsorship, advertising or co-promotion involving gambling, case-opening or skin-betting sites. This covers bots, embeds, creators, partners, paid advertising and outreach lists.

## 1. The traffic model

### 1.1 Channels and expected share of visits

Search is the main source of visits for a neutral data site (POS-4). Comparable neutral databases get 50 to 85 percent of their visits from search (csgodatabase.com 84.5 percent, stash.clash.gg 72.4, csgoskins.gg 62.5, tradeupspy.com 50.2; Similarweb, November 2026), so total visits are 1.2 to 2 times organic visits. Only products with strong daily-use features reach 2.5 to 4 times (pricempire.com, after several years with portfolio and alert features). The earlier statement here, that comparable sites get 45 to 75 percent of visits direct and 6 to 14 percent from search, came from marketplaces and from a figure weighted to the United States; it does not describe a new neutral site and is withdrawn. "Direct" also does not measure habit: it collects brand navigation, chat applications and email clients, so this playbook measures returning users instead (section 16). The estimated chance that retention features produce more visits than search on this site by month 24 is 20 to 40 percent.

The organic row is the median of the model behind EVD-1 (organic visits divided by total visits). Every other row is an estimate (judgement, grade D) of how the remainder might divide, to be replaced by measured shares at gate B; rows marked conditional are zero if the feature is not built.

| Channel | Month 6 | Month 12 | Month 18 | Mechanism |
|---|---|---|---|---|
| Organic search | 40% | 46% | 42% | Released page cohorts (SEO-2); other document |
| Direct and returning | 22% | 24% | 27% | Bookmarks and brand navigation; return visits from watchlists and the daily movers page; more only if the conditional retention features are built and work |
| Community (Reddit, own Discord server, Steam guides) | 18% | 10% | 8% | Founder participation and event-day charts; spiky |
| Referral and links | 8% | 7% | 7% | Statistics pages, studies, marketplace and wiki links |
| Email | 3% | 3% | 4% | Alert emails and the weekly report, each if built (conditional) |
| Social (Bluesky, X, later video) | 3% | 2% | 2% | Automated chart posts (conditional); mostly brand visibility |
| Press | 3% | 1% | 1% | Bursts on game-update days if an index is cited; zero in most months |
| Bots (Discord, Telegram) | 2% | 2% | 2% | Tracked links in bot replies and channel subscriptions (conditional) |
| Browser extension | 0% | 3% | 5% | Deep links on Steam pages (conditional; phase 3 at the earliest) |
| API and embeds | 1% | 2% | 2% | Attribution links on other people's pages (phase 3) |

The shares fall for community and press only because the total grows.

### 1.2 Forecast of total monthly visits

This is the planning forecast of EVD-1. Low, base and high are the 10th percentile, the median and the 90th percentile of the bottom-up model in `docs/research/09-evidence-demand-and-traffic-model.md` (estimates, not measurements). The model gives figures for these four months only. The earlier forecast in this section (base 80,000 visits at month 12, 200,000 at month 18 and 400,000 at month 24) was about four times too high: each of its base figures was above the model's 90th percentile, because it assumed total visits of about 5 times organic visits where comparable sites show 1.2 to 4. It is withdrawn, and no document may state a higher expectation without citing new evidence.

| Month | Low (10th percentile) | Base (median) | High (90th percentile) |
|---|---|---|---|
| 6 | 1,800 | 7,000 | 19,900 |
| 12 | 5,400 | 20,200 | 51,800 |
| 18 | 12,700 | 46,600 | 112,900 |
| 24 | 20,800 | 77,600 | 193,000 |

For scale: the largest Counter-Strike 2 aggregator with portfolio and alert features has 680,000 to 760,000 visits after several years, and all neutral data sites together receive about 4 million visits a month. The median at month 24 is about 2 percent of that segment. The model rests on only 16 measured keyword volumes and on judgement for ranking share; its first inputs are replaced with measured data at gate A (EVD-4) and the forecast is re-run then and at gate B (EVD-5). It does not apply the falling trend of the game; a continued 20 percent yearly decline in players would cut the month-24 figures by about a third.

The low column is what slow indexation (SEO-3) and no links produce. Passing the high column (about 200,000 visits at month 24) requires at least two of the following. They are routes to the high case, not parts of the base case, and each is tested before money or months are spent on it:

1. **A tool that ranks in the top three for its head term.** One tool that wins its head term could alone add 10,000 to 30,000 visits a month (search playbook).
2. **A retention product that lifts total visits to 4 times organic visits.** Section 4; each loop is conditional on its demand test.
3. **A second-vertical pilot that works.** POS-6: 300 to 500 pages before the end of phase 1, trading cards through Scryfall subject to its terms, Old School RuneScape as the fallback; scaled only by gate B.
4. **An index citation during a market-moving event.** Section 3. The estimated chance of at least one citation in a recognised outlet within 18 months is 30 to 50 percent, and in October 2025 the citations went to an established publisher.

The browser extension is no longer counted as a lever: the earlier target of 20,000 installs has an estimated 8 to 20 percent chance within twelve months of release (section 8).

## 2. The flywheel

```
        archived prices (DATA-1)
                 |
                 v
        NAMED INDEXES, daily close  ------------------> press, creators, Reddit, X
                 |                                              |
                 v                                              v
   item, movers, index, release pages  <------ new visitors (search, links, social)
                 |
                 v
   visitor configures something: alert, watchlist, inventory, extension, bot
                 |
                 v
   triggers: alert fired, weekly email, extension overlay, bot post, push
                 |
                 v
        RETURN VISIT  ----> value card shared, bot added to a server,
                 |          widget embedded, index quoted
                 |                       |
                 +-----------------------+----> new visitors and new links
```

The flywheel is a hypothesis, not a finding. No evidence shows that any one loop causes return visits on a site like this, so each arrow below the first two boxes is built only when its demand test passes (POS-4, EVD-3, gate C), in the order the tests justify.

How the parts feed each other:

- Indexes give the daily posts, the weekly email, the bot commands and the press notes their content. No channel needs separately written material.
- Alerts and inventory tracking create accounts. Every account is a newsletter opt-in opportunity and a personalised weekly email.
- The extension, if its demand test passes and it is built, shows index and cross-market data on Steam pages and links back to item pages; from release 1.1 it creates alerts and watchlist entries.
- Content (statistics pages, studies, release pages) earns the links that help the search pages rank, which bring the visitors who configure alerts.

## 3. Named indexes as the public relations engine (POS-3)

Phase: index pages in phase 1; press kit in phase 2; automated posts in phase 2, conditional on the posting test (section 5); studies from phase 3; annual report in phase 5.

What the evidence says about this section (POS-3; `docs/research/10-evidence-product-and-revenue.md` section 5):

- **The index position is not unowned.** Pricempire publishes a market value that the press already quotes, and CSMarketCap publishes a Composite CS2 Index (base 1,000 on 1 January 2021) and nine category indexes with a written method. Ours would be the third. It must differ by open methodology, free data under an open licence (PROD-6: values, daily closes and a monthly open dataset under Creative Commons Attribution 4.0) and, later, the cross-game composite, which nobody publishes.
- **Press citations are possible, not likely.** Estimated chance of at least one citation in a recognised outlet within 18 months: 30 to 50 percent; of 5 citations by month 6: 8 to 18 percent; of 30 by month 12: 3 to 10 percent. Agency averages for link campaigns come from full-time teams, and about half of journalists rarely or never answer cold pitches.
- **The opening that exists.** The two incumbents' figures disagree (5.19 against 4.76 billion United States dollars on 23 November 2026) and one series appears to have been restated. Neither offers a reconciliation of the differing figures or a strict revision policy. The press angle is therefore a fixed revision policy and a public note that reconciles the published figures, not "the first index".
- **Consequence.** Indexes are built because they are cheap once prices exist, not as the growth plan. No forecast in this document assumes a citation. The owner's time on this section stays at about one hour a week until a first citation arrives.

### 3.1 Daily close procedure

Built (workstream ING calculates; GRO publishes). The index mathematics are defined in `docs/02-product-specification.md` section 4.2; this section fixes only the publication routine.

| Step | Time | Action |
|---|---|---|
| 1 | 00:00 | The index day ends. Closing value uses the last valid observation per constituent before 00:00. |
| 2 | 00:10 | Worker calculates the close for each index: "VEI CS2 100", "VEI CS2 Case Index", "CS2 listed market capitalisation". |
| 3 | 00:12 | Quality gate: at least 90 percent of constituents priced; at least 3 source marketplaces live; absolute daily change below 8 percent. |
| 4 | 00:15 | Gate passed: the close is stored as final and the index page, API and embeds update. Gate failed: the close is stored as `Provisional`, posts are held, and the owner receives a Telegram message with "Approve" and "Reject" buttons. |
| 5 | 00:30 | Distribution jobs run (section 5). |

An hourly indicative value is calculated at five minutes past each hour and is always labelled "indicative". Revisions to a final close are listed on the methodology page with date and reason; a close is never silently changed.

### 3.2 The index page

`/indexes/{index}/` (for example `/indexes/cs2-100/`) contains, in this order: the level and daily change as plain text in the first sentence with the date ("The VEI CS2 100 closed at 1,042.37 on 16 December 2026, up 0.8 percent"); the chart (server SVG, TECH-7); changes over 1 day, 7 days, 30 days, 1 year and since base; top constituents and their contribution; a "Cite this" box; a download link for the daily closes as CSV (free with attribution, PROD-6; product specification section 3.14); the embed snippet (section 9); the methodology link (DATA-3); the two automated posts of the day as shareable images.

"Cite this" box text: `Virtual Economy Index, VEI CS2 100, close of {date}: {value}. https://virtualeconomyindex.com/indexes/cs2-100/ (Creative Commons Attribution 4.0)`.

### 3.3 Automated daily and weekly posts

Specified in section 5. The daily close post and the Sunday recap are the minimum public presence; they run before any other channel work.

### 3.4 Press page and press kit

`/press/` (content in `content/press/`). Contents:

1. One paragraph describing the site, and one sentence a journalist can paste: "Virtual Economy Index, an independent data site that sells no items and takes no money from gambling sites".
2. Founder name, photograph, press email address, and a promise: replies within 2 hours between 07:00 and 21:00 Danish time on working days.
3. Current index values with "last updated" times.
4. Downloadable charts for each index: light and dark, PNG at 1600 by 900 and SVG.
5. Logo files and the correct way to write index names.
6. Citation format and licence: index values and charts under Creative Commons Attribution 4.0.
7. Archive of dated press notes, newest first.
8. Sections "For creators" and "For researchers" (sections 7 and 9).
9. "As cited in" list, added only after real citations exist.

### 3.5 Rapid response on game-update days

Built: an update monitor polls the public Steam news feed for Counter-Strike 2 every 5 minutes and compares the hourly indicative index with the previous close. Event mode starts when a new official update post appears, or when any index moves more than 4 percent within 6 hours. Counter-Strike updates usually arrive during the European night (Verify), so the automated steps must not depend on the owner being awake.

| Time after trigger | Automation | Owner |
|---|---|---|
| 0 to 5 minutes | Telegram and phone alert to the owner. Indicative index calculation switches to every 15 minutes. | Acknowledge when awake |
| 5 to 30 minutes | Draft `/cs2/updates/{slug}/` page generated from the update-impact template (section 11) in state `NoIndex`. New items found in the data get tracker pages. | Read the patch notes; write a two-sentence explanation |
| 30 to 60 minutes | Chart image and draft post generated. The post is published automatically only if the move is confirmed in two consecutive calculations and the quality gate passes; otherwise it waits for approval. | Approve; post the chart to r/csgomarketforum and, if the move is large, r/GlobalOffensive (section 6) |
| 60 to 120 minutes | Draft press note generated from the template below with all numbers filled in. | Edit the two quotable sentences; publish on `/press/`; set the update page to `Indexable` |
| 120 to 180 minutes | Mail merge prepared for the journalist list. | Send the emails personally; stay reachable for quotes for 12 hours |

Emails to journalists are never sent automatically.

Template press note:

```
Subject: CS2 item index fell {change}% in {hours} hours after tonight's update: chart and data

{Date, time in Coordinated Universal Time}. The VEI CS2 100, an index of 100
Counter-Strike 2 skins weighted by listed market capitalisation across {n} marketplaces, fell from {before} to
{after} ({change}%) in the {hours} hours after Valve's update of {date}.
Listed market capitalisation moved from ${capBefore} to ${capAfter}.

"{Quotable sentence 1: what happened, one number.}"
"{Quotable sentence 2: why, in plain words.}"  - {Founder name}, Virtual Economy Index

Chart (free to use with credit): {URL}   Live data: {index URL}
Method: {methodology URL}. We sell no items and take no gambling money.
Contact: {name}, {email}, {telephone}. Available for comment now.
```

The email body stays under 120 words. The chart is attached and linked.

Template chart post:

```
VEI CS2 100: {after} ({change}% in {hours}h) after the {date} update.
Listed market capitalisation: ${capBefore} -> ${capAfter}.
Biggest falls: {item1} {p1}%, {item2} {p2}%, {item3} {p3}%.
Data from {n} marketplaces. Method and live chart: link in profile.
[image: index chart, 48 hours, update time marked with a vertical line]
```

### 3.6 Building the outlet and journalist list

Target: 40 to 60 named reporters who wrote about skins, loot boxes, game economies or collectibles in the past 18 months.

1. An agent searches news for coverage of the October 2025 crash, the highs of March 2026 and the decline since (market value down about 41 percent in the year to November 2026) and extracts outlet, headline, date, author and URL. Seed outlets with verified coverage: Bloomberg, Tom's Hardware. Seed outlets from search-result titles (Verify): Kotaku, Dot Esports, GamesRadar, Hypebeast, Notebookcheck, PC Games (Germany), Sportskeeda. Candidates (Verify): PC Gamer, Dexerto, Eurogamer, GamesIndustry.biz, Polygon, The Verge, HLTV, Esports Insider, and Danish media (DR, TV 2, Børsen) for the local-founder angle.
2. The owner confirms each author still covers the topic and finds the public work contact (2 hours once, 30 minutes per quarter after).
3. The list is a private spreadsheet outside the repository with columns: outlet, name, topic, last relevant article, contact, last contacted, result. It holds personal data, so it is never committed and holds only public professional details.
4. Rules: write only when there is news; two or three useful emails a year per reporter; offer the annual report exclusively to one top outlet.

### 3.7 Journalist request services

Monitor Qwoted (the largest volume of requests) and Source of Sources (the highest share of followed links). Featured and Help a B2B Writer are optional (Verify that they still operate). Set keyword alerts: skins, Counter-Strike, loot boxes, virtual items, game economy, collectibles, alternative investments, youth gambling. An agent drafts a reply of up to 150 words with one dated figure and the source page; the owner approves and sends. Owner time: 30 minutes per week. Expected yield: a handful of links per year. Stop if 6 months pass with no accepted reply.

### 3.8 Quarterly data studies

One study per quarter from phase 3. Each study is a `/learn/{slug}/` article plus a living `/statistics/{topic}/` page with a CSV, and is reused as a Reddit post, a newsletter lead and a video script. Proposed titles:

1. "What a game update does to prices: an event study of every Counter-Strike 2 update since launch"
2. "The real expected return of every Counter-Strike 2 case"
3. "If you had bought every case in its release week: annualised returns by case"
4. "How much do Steam Community Market fees cost traders each year? An estimate"
5. "The price of leaving Steam: cross-market spreads and the true cost of cashing out"
6. "Major tournament sticker capsules: price paths during and after the sale"
7. "How liquid is a knife? Time to sell by price band across marketplaces"
8. "Game currencies as exchange rates: WoW Token, EVE PLEX and RuneScape bonds in real money" (after the currency board, phase 5)

### 3.9 Annual report

"Virtual Economy Report {year}", phase 5, first edition in the first January after month 12. Contents: index returns against the S&P 500, gold and bitcoin; the year's ten largest events; market size per game; marketplace share; method and limits. One top outlet gets it under embargo 5 working days early; 5 to 10 creators get it 48 hours early (section 7).

Targets: the planning value is zero citations, and no traffic figure depends on one. The stretch targets are 1 index citation by month 6 and 5 by month 12 (cumulative articles or videos that name an index); the earlier targets of 5 and 30 are withdrawn (estimated chances 8 to 18 percent and 3 to 10 percent). Stop or double down: if a market-moving event passes and no outlet cites the index, review the list and the response time before the next event; after the first citation, raise the owner's public relations time from 1 to 3 hours a week for the following month.

## 4. Retention product loops

The numbering below is the order of the earlier research, not the build order. POS-4 now fixes the build order: retention features are built in the order the validation experiments justify, not all at once, and a loop that fails its demand test is not built (EVD-3, gate C). Free-tier limits come from MON-1: 50 alerts on every channel, one watchlist of 200 entries, three portfolios, 90 days of history. A competitor gives alerts and portfolios away without limit, so these are acquisition features, not paid features.

| # | Loop | Phase | Trigger | Action | Reward | Return path | Metric | Deliberately excluded |
|---|---|---|---|---|---|---|---|---|
| 1 | Price alerts | 2; conditional (email first, then each channel that passes) | Price or index crosses the user's threshold | User sets item, direction, value, channel (email first; Telegram, Discord webhook and web push only if chosen often enough in the channel test) | Timely message with price, source marketplace and observation time (DATA-3) | Link to the item page | Accounts with at least one active alert; alert click rate | SMS; alerts on gambling outcomes; more than one message per alert per 6 hours |
| 2 | Inventory tracker and value card | 2; conditional beyond the basic import | Daily value change; weekly summary | Sign in with Steam or paste a public profile URL | Total value, daily change, history chart, best and worst item | `/account/` portfolio page; weekly email | Inventories tracked; weekly active trackers; cards shared | Private inventories; logged-in Steam endpoints (DATA-4); trading or selling features (POS-2) |
| 3 | Browser extension | 3; conditional | Any visit to a Steam Market or inventory page | Install once | Cross-market price and index data in place | Deep link on every overlay | Weekly active users | See section 8 |
| 4 | Watchlists | 2 | "My movers" block changes daily | Star an item on any page | Personal movers list on the account dashboard | Account dashboard; weekly email | Accounts with a watchlist of 3 or more items | Social following of other users' lists |
| 5 | Daily movers page | 1 | Fixed refresh: hourly at five past, official daily list frozen at the close | None; visit `/cs2/movers/gainers/` or `/losers/` | A fresh, complete list every day at a known time | Bookmark; daily post links | Direct visits to movers pages | Unfiltered lists (items below a liquidity floor are excluded to stop manipulation) |
| 6 | Personalised weekly email | 2; conditional | Sunday 17:00 | Opt in | Own inventory change, fired alerts, watchlist movers, market summary | Links to the portfolio and item pages | Click rate (not open rate) | Daily marketing emails; purchased lists |
| 7 | Public profiles and leaderboards | 4 | Monthly leaderboard reset | Explicit opt-in per profile | Rank and percentile | Profile page; shareable card | Opted-in profiles | Any default-public setting; display of Steam identifiers without consent; indexing of profiles by default |
| 8 | Prediction game | 4 | Weekly round opens Monday 00:30, closes Wednesday 23:59, settles at the following Sunday close | Guess next Sunday's index close | Points, season leaderboard, badge | Results email and page | Weekly players | Money, stakes, prizes with monetary value, odds, any wording such as "bet" or "win" (POS-5) |
| 9 | Streaks and badges | 5, only if daily use already exists | Daily visit while signed in | None | Streak count on the account page | Account page | Share of accounts with a 7-day streak | Streak-loss pressure notifications |

Demand tests for the conditional loops (running by the end of phase 1). Designs, samples and thresholds are owned by `docs/14-assumptions-evidence-and-validation.md`; the figures here repeat it and rates are per page view in which the element was shown:

| Loop | Experiment | Pass | Fail | What the evidence says |
|---|---|---|---|---|
| Price alerts by email | VAL-E06: a labelled "notify me" form on item pages, shown to a random half of page views | 2 percent submit an address; later 15 percent of delivered alert emails clicked | Under 0.7 percent; under 5 percent | Triggered messages beat broadcasts, but an alert that never fires does nothing; 35 to 55 percent chance that alerts are the strongest loop. A fail means alerts are not built and the watchlist stays the only saved state |
| Alert channels beyond email | VAL-E07: tick boxes for email, Telegram, Discord and browser notification on the same form | A channel is chosen by 25 percent of sign-ups | Under 10 percent | No evidence was found for Telegram or Discord alerts; each channel is built only if it passes |
| Inventory tracking beyond the basic import | VAL-E08: the inventory value tool (profile address pasted, no account) with a "track this daily, notify me" form on the result | 5 percent complete and 25 percent return within 7 days | Under 2 percent or under 10 percent | Supports sign-ups (55 to 75 percent chance of being a top-two source of accounts); weak for daily return (15 to 30 percent) |
| Browser extension | VAL-E09: a "notify me" button on item pages and the tools hub, 30 days | 3 percent | Under 1 percent | Section 8 |
| Weekly email | VAL-E10: an inline sign-up box on index and movers pages | 1 percent sign up; later 2.5 percent clicks over six issues | Under 0.3 percent; under 1.2 percent | Worth keeping because it is generated from existing data; small as a traffic source |
| Automated posts and bots | VAL-E13: one chart post a day for four weeks on Bluesky, a Telegram channel and one Discord server, posted by hand so that no automation is built first | Median of 20 tagged visits per post on one channel | Under 5 on all | No evidence found either way; 10 to 25 percent chance that social and bots bring 7 percent of visits at month 12 |

Inventory data tied to a Steam identity is personal data under the General Data Protection Regulation. Public profiles are opt-in, and deletion removes the public cards immediately and the profile and history within 24 hours (product specification section 6.1).

**Shareable value card.** Built: a PNG of 1200 by 630 rendered on the server with total value, item count, most valuable item, 30-day change, the date and the site URL (product specification section 6.4). It is generated only when the user presses "Create card". The card page has a "Value your own inventory" button. No Steam name appears unless the user ticks a box.

### 4.1 Onboarding sequences

**First visit (no account).** The page works fully without an account. One prompt only, placed below the main content of the page: "Get an alert when this price moves" on item pages, "See what your inventory is worth" on the home and hub pages. No pop-ups, no push permission request, no newsletter overlay.

**First sign-in.** Step 1: Steam sign-in (TECH-11) returns the visitor to the page they came from. Step 2: if the inventory is public, its value is shown within 10 seconds; if it is private, a short instruction explains how to make it public and offers the watchlist instead. Step 3: three suggested alerts based on the most valuable items. Step 4: one screen asks for an email address and offers the weekly report (unticked box, double opt-in).

**First alert.** After saving: confirm the channel with a test message; offer one more channel where one has been built (Telegram or web push, both conditional; this is the only place the browser push permission is requested); show "49 of 50 free alerts left". When the first alert fires, the message ends with one line suggesting an alert on the opposite side.

### 4.2 Email lifecycle

Rules: double opt-in; an unsubscribe link in every email; alert emails are transactional and separate from the newsletter consent; Danish marketing law requires prior consent for electronic marketing (Verify the exact wording with the legal document). Track clicks, not opens: open rates are inflated by mail privacy features. Niche newsletters typically see 2 to 5 percent clicks (Verify).

Welcome series (sent only to confirmed subscribers):

| Email | When | Subject line | Content outline |
|---|---|---|---|
| 1 | Immediately | "Your Virtual Economy Index account is ready" | What the site is in two sentences; the three things to set up (alert, inventory, watchlist) with one button each; neutrality statement |
| 2 | Day 2 | "What is your inventory worth today?" | Inventory value if tracked, otherwise how to track it; how the price is calculated across marketplaces; link to the value card |
| 3 | Day 5 | "The one number to watch: VEI CS2 100" | What the index is, the current level, a chart, how to read it; link to the methodology and the weekly report |
| 4 | Day 10 | "Three tools most traders miss" | Trade-up calculator, fee calculator, case expected value pages; the Discord bot and Telegram bot where they exist (conditional); once billing exists, a mention of Plus (MON-2) in one line, no discount pressure |

Weekly market report (conditional on the sign-up test above; "The VEI Weekly", Sunday 17:00, generated by the worker, approved by the owner in the first 8 weeks, automatic after):

1. Index levels and weekly change, one chart.
2. Five gainers and five losers with one-line reasons.
3. What changed: updates, drop pool changes, tournament effects.
4. One original statistic of the week (also posted to Reddit and X).
5. Calendar: events in the next 14 days (section 11).
6. Personal block for signed-in subscribers: inventory change, alerts fired, watchlist movers.

Re-engagement: after 60 days without a click, one email "Still want the weekly numbers?" with the subscriber's inventory change since their last visit. After 90 days without a click, one final email, then automatic unsubscribe from the newsletter. Alerts continue. Referral rewards are product features (extra alerts for 3 months), never money.

Targets (estimates): about 1 percent of unique visitors subscribe, which on the median path of EVD-1 is roughly 100 confirmed subscribers by month 6 and 450 by month 12 (about 120 to 1,150 at month 12 across the 10th to 90th percentile; arithmetic: about 113,000 cumulative visits in the first twelve months, divided by 2.5 visits per visitor, times 1 percent). The earlier targets of 600 and 5,000 are withdrawn: 5,000 by month 12 had an estimated 8 to 18 percent chance even on the earlier, higher forecast. Click rate of 3 percent or more, which is about the median for enthusiast newsletters (2.86 percent) and has a 40 to 55 percent chance. At 450 subscribers and 3 percent the newsletter brings under 100 visits a month; it is kept for retention and because it costs little, not for traffic. Stop or double down: below 1.5 percent clicks for 8 weeks, rework the format before adding subscribers; above 5 percent, add a second, shorter midweek "movers" edition.

## 5. Automated distribution

Phase 2, conditional (EVD-3 names automated social posting and bots). The first step is the cheap test of section 4 (VAL-E13): one chart post a day for four weeks on the free channels (Bluesky, a Telegram channel, one Discord server), posted by hand with tagged links so that no automation is built first, and measured in tagged visits per post. The generator is then built for the channels that passed; the remaining post types, the X channel, the installable Discord bot and the Telegram bot follow only on a pass. X is added only after its current fees have been confirmed on its own pages; no money is spent on posting. Code: `Worker/Distribution/`, one `IBackgroundJob` per job, run by the worker's scheduler (TECH-4; `docs/06-architecture.md` section 2.3), each registered through the feature's own extension method (REPO-3).

### 5.1 Post generator

Inputs: index closes, daily rollups, movers lists, new release pages, all-time high and low flags. Output per post: a record `DistributionPost` with type, channel, text, image path, alternative text, target URL, scheduled time, state (`Draft`, `Held`, `Sent`, `Failed`, `Cancelled`) and the platform's post identifier.

| Post type | Schedule | Channels | Text template |
|---|---|---|---|
| Daily index close | 00:30 daily | X, Bluesky, Telegram, Discord | `VEI CS2 100 closed at {value} ({change}% today, {change7}% this week). Case Index: {caseValue} ({caseChange}%). Listed market capitalisation: ${cap}.` |
| Top movers | 12:00 daily | X, Bluesky, Telegram, Discord | `Movers, last 24 hours. Up: {item1} +{p1}%, {item2} +{p2}%, {item3} +{p3}%. Down: {item4} {p4}%, {item5} {p5}%, {item6} {p6}%. Items with at least {n} sales a day.` |
| New all-time high or low | Checked hourly at ten past; at most 3 a day | X, Bluesky, Telegram | `{item} set a new all-time {high or low} of ${price} across {n} marketplaces. Previous: ${previous} on {date}.` |
| New release page | Within 15 minutes of the page becoming `Indexable` | All four | `New: price tracker for the {name}. {count} items, first prices from {n} marketplaces.` |
| Weekly recap | Sunday 17:00 | All four, plus the email | `Week {week}: VEI CS2 100 {change}% to {value}. Biggest gainer {item} +{p}%. Biggest faller {item} {p}%. Full report: {link}.` |

Example output (daily close, X): `VEI CS2 100 closed at 1,042.37 (+0.8% today, -1.3% this week). Case Index: 976.20 (-0.2%). Listed market capitalisation: $5.61 billion.` with one image and no link.

Chart image specification: PNG, 1200 by 675, rendered on the server from the same SVG code as the site charts; dark theme; index name and date top left; value and change top right in large type; the domain `virtualeconomyindex.com` bottom right; no advertising; no more than two series; file under 300 KB; alternative text generated from the same numbers. The weekly recap also renders a 1080 by 1920 version for later video use.

Links: Telegram, Discord and Bluesky posts carry a link tagged `?utm_source={channel}&utm_medium=auto-post&utm_campaign={postType}`. On X the default is an image with no link, with the link in the profile, because the X API is paid by usage and posts with links reportedly cost far more (Verify current prices before enabling). If the price is unacceptable, the X channel runs in "manual queue" mode: the generator writes the day's posts to a private page and the owner posts them by hand (5 minutes a day).

Rate rules: at most 6 automated posts per channel per day; at least 60 minutes between posts on one channel except in event mode; never an automated reply, mention, follow, like or direct message; Bluesky account labelled as a bot; a failed post is retried twice and then marked `Failed`; no post is sent more than 2 hours after its scheduled time.

Kill switch: `Distribution:Enabled` stops everything; `Distribution:Channels:{Channel}:Enabled` and `Distribution:PostTypes:{Type}:Enabled` stop one channel or one type. The owner can send `/pause` and `/resume` to the private Telegram control bot, which sets a database flag checked before every send. The quality gate of section 3.1 puts posts in `Held` automatically.

Owner: 15 minutes a week to review the sent log; replies to large community accounts with a chart by hand (1 hour a week). Targets (estimates, if the channel is built): about 400 followers across X and Bluesky by month 12 (the earlier 1,500 scaled to the EVD-1 median) and at least 3 journalists from the list following. Stop: under 100 visits a month from a channel at month 9 means it stays automated with zero owner time. Double down: when a post passes 50,000 views, the owner posts a follow-up thread within 2 hours.

### 5.2 Installable Discord bot

Phase 2, conditional on the posting test of section 5 and on the alert test for the `/alert` command. Slash commands only, so no privileged message-content intent is needed.

| Command | Reply |
|---|---|
| `/price item:` | Embed: lowest price per marketplace (top 5), cross-market median, 7-day change, 30-day sparkline image, observation time |
| `/index name:` | Index level, daily and weekly change, chart image |
| `/movers` | Top 5 gainers and losers |
| `/inventory profile:` | Total value of a public Steam inventory and the top 3 items |
| `/alert item: below: above:` | Creates an alert delivered by direct message; requires linking a site account once |
| `/subscribe type: channel:` | Server administrators only: posts the daily close, movers or releases in a channel |
| `/unsubscribe`, `/help` | Housekeeping |

Embed rules: title links to the page on the site with `utm_source=discord-bot`; footer reads "Data: Virtual Economy Index" with the observation time; one "Open on site" button; no advertising; no affiliate links. Permissions requested: Send Messages, Embed Links, Attach Files, Use Application Commands. Nothing else. Limits: 30 commands per server per minute, replies cached for 60 seconds.

Platform rules: Discord requires verification of the developer when a bot approaches 75 to 100 servers (Verify in the current documentation); apply at 60. List the bot on top.gg, discordbotlist.com and the Discord App Directory. Servers whose purpose is gambling or case opening are not approached, and the bot is removed from them on report.

Owner: 30 minutes a week listing and answering support. Target (estimate, if built; the earlier 40 and 250 scaled to the EVD-1 median): 20 servers by month 6, 60 by month 12. Stop: under 10 servers at month 8 means listings only, no outreach. Double down: above 30 servers by month 8, add the `/compare` command and server-level leaderboards.

### 5.3 Telegram bot and channel

Phase 2 for the English broadcast channel (same posts as section 5.1; it is one of the three channels of the posting test) and, conditional on the alert test, the alert bot. Commands: `/watch AK-47 Redline < 20`, `/list`, `/remove`, `/price`, `/index`, `/link` (connects a site account). Alerts respect the free limit of 50 through the linked account (MON-1); unlinked users get 2. Channels in other languages start only with those languages, which are conditional on the German test (section 12). Target (estimate, if built; the earlier 200 and 1,500 scaled to the EVD-1 median): about 90 bot users by month 6, 375 by month 12.

### 5.4 Web push

Phase 2, conditional on the alert test and on its own result in the channel test (it is an alert channel beyond email, EVD-3). Used only for alerts and, by separate opt-in, the daily close. The permission prompt appears only after the visitor creates an alert and chooses push. Expected opt-in is 5 to 15 percent on desktop and lower on mobile; iPhones require the site to be installed to the home screen (Verify). At most 3 pushes per user per day. Stop: if fewer than 3 percent of alert creators choose push after 3 months, hide the option.

## 6. Community channels

### 6.1 Reddit

One named founder account, never a brand account. The platform norm is that no more than about one tenth of activity is self-promotion (Verify). Subscriber counts below are approximate and all rules must be re-read on each subreddit's rules page before the first post (Verify).

| Subreddit | Approximate size (Verify) | What to post | Cadence | Rules and ban risks |
|---|---|---|---|---|
| r/csgomarketforum | 200,000 to 300,000 | Real comments for 3 months first; then a weekly recap self-post with moderator consent; event-day charts | Comments 4 days a week; one post a week from month 4 | Referral links removed; repeated tool posts read as spam |
| r/GlobalOffensive | 2.5 to 3 million | Only event-day charts and unusual statistics, as images | A few times a year | A participation threshold applies before links are allowed (verified); market posts are often redirected; no promotion in match threads |
| r/cs2 | 300,000 to 500,000 | Helpful answers to skin questions with a chart | Weekly comments | Lenient, but link drops still get removed |
| r/GlobalOffensiveTrade | 300,000 | Nothing | Never | Strict bot-enforced format; not a content channel |
| r/dataisbeautiful | above 20 million | One clean original chart per study | Quarterly | Must be tagged as original content; source and tool in the first comment; link in a comment, not the title |
| r/Steam | 2 to 3 million | Steam Market statistics during sales | Twice a year | Limited self-promotion |
| r/2007scape, r/pathofexile | about 1 million each | Charts after updates, only once those economies have pages on the site (Old School RuneScape if it becomes the pilot of POS-6; otherwise after gate B) | Per event | No real-money trading talk |
| r/gaming, r/Economics | very large | Nothing | Never | Hostile to promotion; links only |

Format: charts as images with the domain watermarked; source and method in the first comment; no link in the title. No account automation, no vote requests, no second accounts.

Owner routine: 3 to 4 hours a week. Monday to Thursday: 20 minutes of real comments. Friday: prepare the weekly recap. Event days: post within 60 minutes. Expected yield (Verify): roughly one front-page post in 10 to 15 attempts bringing 2,000 to 20,000 visits; routine posts bring hundreds. Stop: a moderator warning ends posting in that subreddit for 3 months. Double down: when a format reaches the front page, repeat that format at the next comparable event.

### 6.2 Steam guides and groups

Phase 2. Write two Counter-Strike 2 Steam guides: "How skin prices work across marketplaces" and "Trade-up mathematics". Each is useful on its own and carries at most two contextual links. Steam warns on unknown external domains and removes advertising and referral links (Verify), so no tagged or affiliate links. Create one Steam group only to reserve the name; put no effort into it. Owner: 4 hours once, 1 hour per quarter.

### 6.3 Own Discord server

Phase 2. A retention and feedback surface, not an acquisition channel.

| Channel | Content | Who posts |
|---|---|---|
| `#announcements` | Releases, studies | Owner |
| `#index-close` | Daily close post | Automation |
| `#movers` | Daily movers, all-time highs and lows | Automation |
| `#game-updates` | Event-mode posts and release pages | Automation |
| `#market-talk` | The only open discussion channel | Members |
| `#feedback-and-bugs` | Forum-style channel | Members, owner |
| `#bot-help` | Bot commands | Members |

Rules: no trade offers, no referral links, no gambling links; link filtering on from day one to stop phishing "trade offer" links. Apply for Server Discovery when eligible (Verify the threshold). Owner: 1 hour a week.

### 6.4 What is not built, and why

- **Own forum.** The audience already lives on Reddit and Discord; an empty forum signals a dead site.
- **Text comments on item pages.** They attract spam and phishing links, cost more moderation than they return, and bring notice-and-action duties under the European Union Digital Services Act (Verify). Reconsider above 50,000 monthly users. Structured input (predictions, votes) replaces them.

## 7. Video

### 7.1 Automated faceless formats (phase 4, specification only)

| Format | Length | Inputs | Output | Schedule |
|---|---|---|---|---|
| Weekly market recap | 60 to 90 seconds vertical; 4 to 6 minutes horizontal | Weekly recap data and the 1080 by 1920 chart | Rendered template video: index change, top 5 gainers and losers, one explanation, one chart | Sunday 18:00, after owner approval |
| Biggest mover of the day | 20 seconds vertical | Top movers post | One item, one chart, one sentence | Daily only if the weekly format reaches the target |

Every video is approved by the owner before upload; uploads are manual or through official upload interfaces only. Platforms penalise mass-produced repetitive content (Verify), so start weekly, not daily. Never show case opening or gambling sites. Expect 3 to 6 slow months; short videos convert under 0.5 percent of views to visits (Verify), so the goal is brand recall. Target: 1,000 subscribers 6 months after start. Stop: under 300 average views after 12 weekly videos.

### 7.2 Creator data programme (phase 3)

No sponsorship money: creators in this niche are paid by sites with far higher revenue per user, and many of those are case-opening sites the project cannot stand beside (POS-5).

Offer:

- **Free data and presentation mode**: a clean, high-contrast 16:9 chart view with a large logo and a "copy chart as image" button.
- **Custom charts**: on request, within 48 hours, for creators above 10,000 subscribers.
- **"This week's data"** at `/statistics/this-week/`: five facts, pre-rendered charts, the required credit line "Data: virtualeconomyindex.com".
- **Embargoed studies** for 5 to 10 creators with 10,000 to 200,000 subscribers.
- **On-stream inventory value overlay** (phase 4, only if inventory tracking passed its demand test and was built): a browser source for OBS Studio at a secret URL showing live inventory value, session change and a small logo, plus an `!inventory` chat reply pointing to the opted-in public profile. Excluded: any "last unboxed item" display. Confirm that no comparable overlay exists before building (Verify).

Creators whose channels are mainly sponsored case opening may use public data under the licence like anyone else, but are not approached, featured or given early access.

Outreach template:

```
Subject: Free chart data for your {topic} videos

Hi {name}. I run virtualeconomyindex.com, an independent price index for
Counter-Strike 2 items. We sell nothing and take no gambling money.
I saw your video "{title}" and built this chart for the point at {timestamp}: {link}.
You can use any of our charts free with an on-screen credit. I can also make
custom charts within 48 hours and send you our studies two days early.
No payment either way. Interested? - {founder name}
```

Owner: 1 hour a week. Target: 10 creators using charts by month 12. Stop: no replies after 30 personalised emails.

## 8. Browser extension

Phase 3, and only if its demand test passed (phase table; EVD-3; gate C). The test is a button on item pages and the tools hub that says the extension is not built yet and offers to notify the visitor, run for 30 days and measured as sign-ups per page view (VAL-E09; section 4). Nothing in `extension/` is built before the test passes; the specification below is kept for that case.

Evidence: the largest incumbents have about 1,000,000 users each (verified from store pages), but they were early or belong to a marketplace. The fair comparison for a latecomer is BetterFloat: open source, more than 15 marketplaces, about 60,000 users. Estimated chance of 20,000 installs within twelve months of release: 8 to 20 percent; of 5,000: 30 to 50 percent. Platform risk is double: the Chrome Web Store policy on affiliate links (enforced from 10 June 2025; this extension carries none) and Valve changing its pages or pulling activity back to Steam.

Code in `extension/`. Manifest V3. The extension must not copy the incumbents, so it shows what they do not: index and cross-market history.

| Release | Phase | Features |
|---|---|---|
| 1.0 | 3 | On Steam Community Market item pages and inventory pages for Counter-Strike 2: cross-market reference price with source count and observation time, 30-day sparkline, all-time percentile, index membership, and a link "Full history on Virtual Economy Index". A toolbar pop-up with today's index close. No account needed. |
| 1.1 | 3 | "Add alert" and "Add to watchlist" buttons for signed-in users. |
| 1.2 | 4 | Total inventory value on the Steam inventory page and one-press sync to the site's tracker. |
| 2.0 | 4 to 5 | Market pages of further Steam Community Market games (Rust, Dota 2, Team Fortress 2), only for games the site covers after gate B. |

Permissions: host access to `steamcommunity.com/market/*`, `steamcommunity.com/id/*/inventory*`, `steamcommunity.com/profiles/*/inventory*` and `virtualeconomyindex.com/api/*` (the data interface lives under `/api/` on the main domain, HOST-4); the `storage` permission. Nothing else. The extension never reads Steam cookies or session data, never buys, sells, lists or accepts trades, loads no remote code, carries no advertising and no affiliate links. The source code is public so that traders, who fear inventory theft, can inspect it.

Store listing: Chrome Web Store, Firefox Add-ons, Microsoft Edge Add-ons. Name: "Virtual Economy Index: prices and index for Steam Market". Short description: "See cross-market prices, price history and index data on Steam Market and inventory pages." The listing states the single purpose, links the privacy policy and says "Not affiliated with Valve".

Policy risks: store review delays (allow 2 weeks); the single-purpose and limited-data-use rules of the Chrome Web Store; Valve changing page structure (keep selectors in one file and run a daily automated check against a public page); the Steam Subscriber Agreement grey area (DATA-4), so the extension has its own remote disable flag read from the API.

Owner: 2 hours a week in the launch month, then 30 minutes. Target (estimates, if built; the earlier 5,000 and 15,000 scaled to the EVD-1 median): about 1,250 installs by month 12 and 3,500 by month 18. The extension cannot be live at month 6, so the earlier month-6 target is dropped. Stop: under 250 installs 4 months after launch means maintenance only. Double down: above 1,250 before month 10, bring release 2.0 forward.

## 9. Free API, embeddable widgets and open dataset

Phase 3 (phase table: public API with a free attributed tier, embeddable widgets). These exist to earn links from developers, wikis, students and researchers. Under PROD-6 index values, daily closes (including the daily-close CSV), embeds and the monthly open dataset are free to quote and embed with attribution under Creative Commons Attribution 4.0; what is sold is depth and convenience.

**Free API tier.** Keyed, rate limited (limits set in `docs/05-monetisation-plan.md` section 8), under `/api/` on the main domain, `https://virtualeconomyindex.com/api/` (HOST-4; there is no `api` subdomain). Attribution rule in the terms: any public use shows "Data: Virtual Economy Index" as a followed link to `https://virtualeconomyindex.com/` or the specific page. Keys used publicly without attribution get one warning email, then suspension. Commercial use requires Pro (MON-2). University addresses get an extended free tier on request through the "For researchers" section of `/press/`, which also gives a citation string.

**Embeddable widgets.** Three widgets: index chart, item price chart, index ticker. A "Get this chart" button on every index and item page shows the snippet:

```html
<div class="virtual-economy-index-embed">
  <iframe src="https://virtualeconomyindex.com/embed/v1/indexes/cs2-100/chart?theme=dark&range=90-days"
          width="100%" height="320" loading="lazy" style="border:0"
          title="VEI CS2 100 index chart"></iframe>
  <p>Data: <a href="https://virtualeconomyindex.com/indexes/cs2-100/">Virtual Economy Index</a></p>
</div>
```

Exact behaviour:

- The iframe content is server-rendered SVG and works without script. It sets no cookies, shows no advertising and loads no third-party resources.
- Responses carry `X-Robots-Tag: noindex`, allow framing on any site, and are cached for 5 minutes.
- The attribution link sits in the host page's own HTML, outside the iframe, so it is a real link on that page. The anchor text is always the brand name, never a keyword, and carries no `nofollow`. A second small logo link inside the iframe opens the canonical page in a new tab.
- The embed keeps working if the host removes the outer link; there is no punitive behaviour. The terms ask for the link.
- Parameters: `theme` (`dark`, `light`), `range` (`30-days`, `90-days`; embeds never show more than the 90 days of history that are free, MON-1). Unknown values fall back to defaults.
- Embeds for retired items keep showing the last known history (URL-5).

**Open dataset.** Monthly, on the first day at 02:00: daily index values and daily cross-market aggregates (median price, volume estimate) per item, as CSV and Parquet, under Creative Commons Attribution 4.0, published to GitHub, Kaggle and Hugging Face, with a digital object identifier from Zenodo. It contains only the project's derived data, never a marketplace's raw feed (DATA-5).

Owner: 1 hour a week (key requests, outreach to wikis and researchers). Target (estimates; the earlier 60, 300 and 25 scaled to the EVD-1 median and aligned with the gate B thresholds of 20 referring domains at about month 5 and 40 at about month 8): 25 referring domains by month 6 and 80 by month 12 across all link earners; 6 live embeds by month 12. Stop: fewer than 2 embeds 6 months after launch means no more widget types. Double down: when a wiki adopts a widget, build the variant that wiki asks for.

## 10. Partnerships

| Partner | Phase | What is offered | What is asked |
|---|---|---|---|
| Marketplaces | 1 (with the DATA-6 permission emails) | A neutral profile page at `/marketplaces/{marketplace}/`, comparison ordered by price (MON-5), a chance to correct fee data | A link to the profile or comparison page from their "price sources" or partner page. Affiliate terms are in the monetisation plan. |
| Fan wikis (Counter-Strike wiki, Old School RuneScape Wiki, Path of Exile wiki) | 3 | Free embeds with attribution, a data reference for specific facts | Use of the widget on item pages |
| Tournament organisers and esports media | 3 to 4 | A free sticker capsule price tracker widget during Majors and a "team sticker index" story | Embed or citation |
| Event calendars | 3 | Our event calendar data in exchange for a source credit | Listing and link |

Rules: marketplaces that operate case opening or betting as their main business get no profile and no link. Commercial links are removed from Liquipedia (Verify); offer only factual references and do not add links ourselves.

Marketplace template (append to the DATA-6 permission email):

```
We have published a neutral profile of {marketplace} at {URL}: fees, payment
methods and live price comparison, ordered by price. Please tell us if any fee
figure is wrong. If you list price sources or partners, we would welcome a link.
```

Wiki template:

```
Subject: Free price history charts for {wiki} item pages

Hello. I run virtualeconomyindex.com, an independent data index: we sell
no items and take no gambling money. We offer a free embeddable price chart
(no script, no cookies, no advertising) for any item: {example URL}.
Would the editors consider it for item pages? I am happy to adapt size and theme.
```

Tournament and media template:

```
Subject: Live sticker capsule prices for {event}: free widget and data

For {event} we track every team sticker across {n} marketplaces and publish a
team sticker index (which team's stickers are worth most, updated hourly).
You may embed it or quote it free with credit: {URL}. I can send a custom chart
for any article within a few hours.
```

Owner: 1 hour a week. Target: links from 5 marketplaces and 2 wikis by month 12. Stop: two unanswered follow-ups per partner.

## 11. Event calendar and newsjacking

Phase 2 for Counter-Strike 2 events; other games as they launch. The public calendar is the listing page `/cs2/updates/`, showing upcoming and past events. Each event keeps one permanent URL so links accumulate.

| Recurring event type | Prepared page template | Generated when |
|---|---|---|
| New case, collection or Armory rotation | Release tracker: item list, first prices per marketplace, expected value once 48 hours of data exist | New items appear in the data |
| Rule change (trade-up, drop pool, policy) | Update impact: index before and after, most affected items, timeline, plain explanation | Event mode starts |
| Major tournament sticker capsule and end of sale | Event hub: capsule prices, team sticker index, sale end countdown | 14 days before the event |
| Steam Summer and Winter sales | Sale effect: index and volume during past sales | 7 days before |
| Card set releases, Old School RuneScape updates, Path of Exile leagues | Same update-impact template per game | For the pilot vertical of POS-6 from phase 1 (set releases are the class where speed beats authority); other games only after gate B |
| Regulation (loot box rulings, cases involving Valve) | Explainer with dated facts and index reaction | By hand |

Checklist for the day of an event:

1. Confirm the monitor fired and event mode is on.
2. Check the generated page: numbers, item names, images, observation times.
3. Write the two-sentence explanation; set the page to `Indexable`; confirm the IndexNow ping (SEO-5).
4. Approve or check the automated chart post on all channels.
5. Post the chart to the right subreddit by hand (section 6.1).
6. Post in `#game-updates` and pin it.
7. If the index moved more than 4 percent: publish the press note and send the emails (section 3.5).
8. Add the event to the weekly email.
9. After 24 hours: update the page with settled numbers and log results (visits, citations, links) in the growth log.

## 12. Localisation as a traffic lever

English only for the first six months (TECH-12). Languages use path prefixes (URL-6).

Translation is conditional (EVD-3; phase table: "first translated language only if the German test passes"). The German test (VAL-E14 in `docs/14-assumptions-evidence-and-validation.md`, which owns its design and thresholds) publishes the 50 English pages with the most clicks in German and runs 90 days; the pass is German clicks of at least 15 percent of the English counterparts' clicks, at least 60 percent of the German pages indexed, and no fall of more than 5 points in the English indexed share; the fail is under 5 percent of English clicks. The evidence is weak: the four languages below other than Russian cover perhaps 15 to 25 percent of the audience by country, item names are searched in English, those visitors already reach English pages, and translation multiplies page count on a domain whose constraint is indexation. Estimated chance that four languages add 20 percent or more to organic visits within six months: 20 to 40 percent; that Russian adds 10 percent or more: 25 to 45 percent. The table is the candidate order if the test passes; German is first because it is the test.

| Order | Language | Phase | Community channels | Notes |
|---|---|---|---|---|
| 1 | German | 4, as the test; full release only if it passes | Reddit, YouTube, German gaming press | Press covered the 2025 crash in German (Verify) |
| 2 | Portuguese (Brazil) | 4 or later, only after the German test passes | YouTube, Discord, Telegram | Prices shown in Brazilian real |
| 3 | Polish | 4 or later, only after the German test passes | Discord, YouTube | Large share of the trading audience |
| 4 | Turkish | 4 or later, only after the German test passes | Telegram, Discord | Prices shown in Turkish lira |
| 5 | Russian | 5, only after the German test passes | Telegram, VK, Russian gaming press that already cites market capitalisation data (Verify) | Earlier research rated this the best return of any non-English language, but its audience sits largely on another search engine; check sanctions and payment limits before any monetisation |

Chinese is not planned: the audience is the largest by value, but its marketplaces cannot be covered under DATA-4 and it has no prefix in URL-6.

What gets translated first: (1) interface strings and item, index and movers templates; (2) the automated post templates and a Telegram channel per language; (3) bot replies; (4) the methodology pages and the top 20 glossary terms; (5) the weekly email. Articles come last. An artificial intelligence model produces the translation; a native speaker reviews the top templates and the post templates once (paid per job, about 100 euro per language). Target: each language reaches 5 percent of visits within 6 months of launch. Stop: a language under 2 percent after 6 months gets no channel work.

## 13. Paid acquisition

Rule: paid traffic to content pages is never allowed. Arithmetic from the research (all Verify): display advertising earns about 0.001 to 0.005 United States dollars per session, and all lines together about 0.002 to 0.008 dollars in the low and base cases of the monetisation plan (section 2.2 there; affiliate programmes credit new accounts only, so they add little). A Reddit click in gaming costs an estimated 0.20 to 0.80 dollars. A paid visit therefore costs 25 to 400 times what it earns.

Paid acquisition is allowed only to buy a retained user (an extension install, if the extension was built, or an alert sign-up), to sell Plus once billing exists and lifetime value has been measured, or to boost an already successful study for 48 hours. An extension install is valued at more than 50 one-off visits (Verify), which is 0.10 to 0.40 dollars at the revised earnings per session; the ceiling is therefore 0.40 dollars per install and 0.40 dollars per alert sign-up (estimate; the earlier ceiling of 1 dollar rested on the higher earnings figure).

First-year budget: at most 900 United States dollars, all experimental.

| Test | When | Budget | Design | Pass |
|---|---|---|---|---|
| Extension installs on Reddit Ads (only if the extension passed its demand test and is live) | Two months after the extension's release | 10 dollars a day for 14 days (140) | Two creatives, targeting Counter-Strike trading subreddits, landing on the store listing | Under 0.40 dollars per install and 30-day retention above 40 percent |
| Alert sign-ups on Reddit Ads | Month 8 | 10 dollars a day for 14 days (140) | Landing on the inventory value page | Under 0.40 dollars per account with an active alert |
| Study boost | Months 9 to 12, once | 150 | Boost a post that already performed without payment, 48 hours | Cost per visit under 0.10 dollars and at least 3 new referring domains |
| Reserve for repeating a passed test | Months 9 to 12 | 470 | Same design, double the daily budget | Same thresholds |

Advertising text never mentions case opening, winning or profit, because advertising platforms may classify the site as gambling (Verify). No advertising is bought on gambling-related placements. A failed test is not repeated in year one.

## 14. Twelve-month calendar

Owner hours are for growth work only, not for reviewing code. The phase column follows the phase table in section 10 of the decisions file (phase 0 "Live": week 1; phase 1: weeks 2 to 6; phase 2: weeks 7 to 14; phase 3: months 4 to 6; phase 4: months 7 to 9; phase 5: months 10 to 18). The month rows below were laid out against an earlier, slower phase table; where a row's month and the decisions file's phase for a feature differ, the decisions file wins and the feature is built in its phase. Conditional items appear in the first month in which they may be built; a failed demand test removes them.

| Month | Phase | Actions that start, by channel | Owner hours per week |
|---|---|---|---|
| 1 | 0 to 1 | Indexes: closes calculated privately from the first day of data. Measurement: Search Console verified and the first-party page-view counter running (HOST-7); the keyword export and model re-run are optional (checkpoint A, EVD-4) and not needed before launch. Pilot: Scryfall guidelines read and the wiki question sent (`docs/08-data-sources-and-compliance.md` section 4). Community: founder Reddit account starts commenting. Accounts on X, Bluesky, Telegram, Discord, Steam, YouTube and the extension stores are created only in the phase whose feature uses them (MIN-1), not before launch. Partnerships: DATA-6 emails with the marketplace template. | 4 |
| 2 | 1 | Indexes: index pages, methodology pages and movers pages live. Release: cohort 1 (300 pages) and the second-vertical pilot (300 to 500 pages). Demand tests start: alert "notify me" form with channel tick boxes, inventory value by pasted profile, extension "notify me" button, pricing page with "Notify me" buttons. Press: journalist list built. Community: Reddit comments continue. | 5 |
| 3 | 2 | Retention: email sign-in, watchlists; alerts by email if the alert test passed. Tests: newsletter sign-up box; four weeks of daily chart posts by hand on the free channels (Bluesky, Telegram channel, one Discord server). Press: press page and kit; rapid-response rehearsal with a past event. Events: update monitor live. | 6 |
| 4 | 2 | Only what passed its demand test: alert channels beyond email, inventory tracking beyond the basic import and the value card, weekly email and welcome series, post generator and bots. Unconditional: statistics pages; two Steam guides; first weekly Reddit recap; journalist request alerts on. | 8 |
| 5 | 2 | Gate B, first reading (90 days after cohort 1): scale Counter-Strike 2, scale the second vertical, or stop and rethink. Demand-test results recorded in the assumption register. | 8 |
| 6 | 3 | API and embeds: free attributed tier and widgets. Subscriptions at tested prices, if the pricing experiment passed. Creators: presentation mode and "This week's data". Studies: first quarterly study. | 8 |
| 7 | 3 | Open dataset: first monthly publication. Partnerships: wiki outreach. Extension: release 1.0 submitted to three stores, only if its demand test passed. Creators: first outreach batch of 30. | 8 |
| 8 | 3 | Gate B, second reading (180 days). Paid: alert sign-up test. Studies: second study. Extension: release 1.1 if 1.0 was released. | 8 |
| 9 | 4 | Expansion: full catalogue of the vertical chosen at gate B; bot and post templates extended to it where those exist. Localisation: German test starts (50 pages). Paid: extension install test if the extension is live. | 9 |
| 10 | 4 | Expansion: further economies in measured order. Retention, only on a passed inventory test: opt-in public profiles and leaderboards, prediction game. Partnerships: tournament sticker widget for the next Major. Paid: study boost if a study qualifies. | 8 |
| 11 | 4 | Studies: third study. Video: weekly recap pilot. Creators: stream overlay, only if inventory tracking was built. Extension: release 1.2 if the extension is live. Annual report: data freeze rules and outline. | 8 |
| 12 | 4 | Localisation: German test read; first translated language only if it passed. Annual report (phase 5, published after month 12): draft, embargo offers to one outlet and to creators. Review: every channel against its stop or double-down indicator; next year's plan. | 10 |

## 15. Ranked actions and things not done

The 15 highest return-on-effort actions, as ranked by the earlier research. The ranking is judgement (grade D) and was not confirmed by the evidence review: indexes and press are less likely to pay off than their rank suggests (section 3), and actions marked conditional are built only after their demand test passes (EVD-3, gate C). The order in which things are actually built is the order the tests justify (POS-4).

| Rank | Action | Phase |
|---|---|---|
| 1 | Named, documented indexes with a daily close and methodology pages | 1 |
| 2 | Press kit and rapid-response workflow for update days | 2 |
| 3 | Price alerts (conditional on the alert test): email first; Telegram, Discord and web push only for channels that pass the channel test | 2 |
| 4 | Inventory value by pasted profile (basic import); tracker and shareable value card conditional | 2 |
| 5 | Chart posts to Bluesky, Telegram and Discord by hand as a four-week test; post generator and X conditional | 2 |
| 6 | Founder presence in r/csgomarketforum and event-day charts in r/GlobalOffensive and r/dataisbeautiful | 0 onward |
| 7 | Installable Discord bot with channel subscriptions (conditional) | 2 |
| 8 | Citation-ready statistics pages with "Cite this" boxes | 2 |
| 9 | Free attributed API, embeddable charts and open dataset with a digital object identifier | 3 |
| 10 | Browser extension with index and history overlay on Steam pages (conditional; only if its demand test passed) | 3 |
| 11 | Weekly newsletter generated from the same data (conditional on the sign-up test) | 2 |
| 12 | Event calendar and automatically generated event pages | 2 |
| 13 | Creator data programme | 3 |
| 14 | Quarterly data studies and the annual report | 3 and 5 |
| 15 | Localisation (conditional: German test first; other languages only if it passes; Russian in phase 5) | 4 and 5 |

Deliberately not done:

- Anything involving gambling, case-opening or skin-betting money or promotion (POS-5).
- Paid traffic to content pages; sponsorship of creators.
- An own forum; text comments on item pages.
- High-volume posting on TikTok or daily mass-produced videos.
- Effort on Steam groups or the Steam Workshop.
- Automated replies, mentions, follows or direct messages on any platform; second accounts; vote requests.
- Buying links, guest-post campaigns, monthly press releases without news.
- SMS alerts; a native mobile application in year one.
- Trading, selling or escrow features of any kind (POS-2).
- Default-public profiles or any display of Steam identities without opt-in.
- Chinese localisation.

## 16. Weekly growth dashboard

Built in phase 2 as a private page under `/account/` for the owner, refreshed every Monday at 06:00, with a 12-week trend per indicator. The first-party page-view counter (HOST-7) uses no cookies and cannot report returning visitors, so that indicator is defined from first-party server data.

| Indicator | Exact definition | Month 6 (estimate) | Month 12 (estimate) |
|---|---|---|---|
| Returning visitor share | Visits in the week that carry a signed-in session, or arrive tagged from email, alert, extension, bot or web push, divided by all visits | 15% | 25% |
| Alert subscribers | Accounts with at least one active alert | 230 | 750 |
| Inventories tracked | Accounts or public profiles with a value calculated in the past 7 days | 370 | 1,500 |
| Extension installs | Weekly active users summed across the three stores' dashboards (conditional; not live before phase 3) | 0 | 1,250 |
| Newsletter subscribers and clicks | Confirmed subscribers; unique clicks divided by delivered for the latest weekly report (conditional) | 100; 3% | 450; 3% |
| Referring domains | Domains linking to the site according to the Search Console Links report (and Bing Webmaster Tools if it is added later, HOST-7), excluding our own properties | 25 | 80 |
| Index citations | Cumulative articles, papers or videos above 10,000 views that name an index, logged by hand from news alerts | 0 planned; 1 as a stretch | 0 planned; 5 as a stretch |
| Bot installs | Discord servers with the bot installed; Telegram bot users active in 30 days (conditional) | 20; 90 | 60; 375 |
| Live embeds | Distinct host domains requesting an embed in the week (embeds start in phase 3) | 0 | 6 |
| Total visits | Page views in the past 28 days from the first-party page-view counter (HOST-7); page views, not visits, so it overstates visits by the pages-per-visit ratio | 7,000 (1,800 to 19,900) | 20,200 (5,400 to 51,800) |

How the targets were set: total visits are the EVD-1 median with the 10th and 90th percentile in brackets. Referring domains, newsletter and citations follow sections 9, 4.2 and 3.9. The remaining counts are the earlier targets scaled by the ratio of the EVD-1 median to the earlier base forecast (0.47 at month 6, 0.25 at month 12); the returning-visitor figures use the range proposed in the product-and-revenue review (fail under 12 percent, pass at 25 percent). All are estimates, and all are replaced by the thresholds and measurements of `docs/14-assumptions-evidence-and-validation.md` as they arrive. An indicator for a conditional feature that was not built is left out.

Review rule: every Monday the owner spends 20 minutes on the dashboard. An indicator below half its target path for 4 weeks triggers the "stop" check of its channel; an indicator above 150 percent of its path for 4 weeks triggers the "double down" action. Each decision is written to a growth log, a dated list the owner keeps in `docs/growth-log.md`, so later agents can see why a channel was stopped or expanded.
