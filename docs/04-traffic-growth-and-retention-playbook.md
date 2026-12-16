# 04 - Traffic, growth and retention playbook

Date: 2026-12-16. Status: plan. Binding source: `docs/01-decisions.md`. Where this document and the decisions file disagree, the decisions file wins.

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

Comparable tool sites get 45 to 75 percent of visits direct and 6 to 14 percent from search (POS-4). A new domain starts the other way round and moves toward that mix as retention features take hold.

| Channel | Month 6 | Month 12 | Month 18 | Mechanism |
|---|---|---|---|---|
| Direct and returning | 22% | 30% | 38% | Habit built by inventory value, watchlists and the daily movers page; brand recall from index citations |
| Organic search | 28% | 34% | 28% | Released page cohorts (SEO-2); other document |
| Referral and links | 8% | 7% | 6% | Statistics pages, studies, marketplace and wiki links |
| Social (X, Bluesky, later video) | 6% | 4% | 3% | Automated chart posts; mostly brand visibility to journalists |
| Community (Reddit, own Discord server, Steam guides) | 16% | 8% | 6% | Founder participation and event-day charts; spiky |
| Email | 6% | 5% | 5% | Alert emails and the weekly report |
| Browser extension | 2% | 6% | 7% | Deep links injected into Steam pages (phase 3 onward) |
| Bots (Discord, Telegram) | 4% | 3% | 3% | Tracked links in every bot reply and channel subscription |
| API and embeds | 1% | 2% | 2% | Attribution links on other people's pages |
| Press | 7% | 1% | 2% | Index citations on game-update days; arrives in bursts |

The shares fall for community and press only because the total grows; their absolute visits should rise.

### 1.2 Forecast of total monthly visits

Research benchmarks: 30,000 to 150,000 monthly visits in year one and 300,000 to 1,000,000 in year two if two or three economies and localisation are live; the largest Counter-Strike 2 aggregator with verified data has 759,000 visits after several years. These are research estimates, not sourced data.

| Month | Low | Base | High |
|---|---|---|---|
| 3 | 1,000 | 3,000 | 10,000 |
| 6 | 5,000 | 15,000 | 50,000 |
| 12 | 30,000 | 80,000 | 150,000 |
| 18 | 80,000 | 200,000 | 500,000 |
| 24 | 150,000 | 400,000 | 1,000,000 |

The low case assumes slow indexation (SEO-3), no press citation and an extension that stalls below 2,000 installs. The low figure at month 24 is below the research range on purpose: that range assumes several economies and languages are live.

Three levers move the site from base to high:

1. **One index citation during a market-moving event.** In October 2025 one site took nearly all citations (POS-3). Being ready on that day is worth more than a year of routine posting. Section 3.
2. **The browser extension reaching 20,000 installs.** The research values one install above 50 one-off visitors (Verify). Section 8.
3. **The inventory tracker and its shareable value card.** It is the daily reason to return and the only loop where each user recruits others. Section 4.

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

How the parts feed each other:

- Indexes give the daily posts, the weekly email, the bot commands and the press notes their content. No channel needs separately written material.
- Alerts and inventory tracking create accounts. Every account is a newsletter opt-in opportunity and a personalised weekly email.
- The extension shows index and cross-market data on Steam pages and links back to item pages; from release 1.1 it creates alerts and watchlist entries.
- Content (statistics pages, studies, release pages) earns the links that help the search pages rank, which bring the visitors who configure alerts.

## 3. Named indexes as the public relations engine (POS-3)

Phase: index pages in phase 1; press kit and automated posts in phase 2; studies from phase 3; annual report in phase 5.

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

`/indexes/{index}/` (for example `/indexes/cs2-100/`) contains, in this order: the level and daily change as plain text in the first sentence with the date ("The VEI CS2 100 closed at 1,042.37 on 16 December 2026, up 0.8 percent"); the chart (server SVG, TECH-7); changes over 1 day, 7 days, 30 days, 1 year and since base; top constituents and their contribution; a "Cite this" box; a download link for the daily closes as CSV (Plus; product specification section 3.14); the embed snippet (section 9); the methodology link (DATA-3); the two automated posts of the day as shareable images.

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

1. An agent searches news for coverage of the October 2025 crash and the 2026 record highs and extracts outlet, headline, date, author and URL. Seed outlets with verified coverage: Bloomberg, Tom's Hardware. Seed outlets from search-result titles (Verify): Kotaku, Dot Esports, GamesRadar, Hypebeast, Notebookcheck, PC Games (Germany), Sportskeeda. Candidates (Verify): PC Gamer, Dexerto, Eurogamer, GamesIndustry.biz, Polygon, The Verge, HLTV, Esports Insider, and Danish media (DR, TV 2, Børsen) for the local-founder angle.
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
8. "Game currencies as exchange rates: WoW Token, EVE PLEX and RuneScape bonds in real money" (after the currency board, phase 4)

### 3.9 Annual report

"Virtual Economy Report {year}", phase 5, first edition in the first January after month 12. Contents: index returns against the S&P 500, gold and bitcoin; the year's ten largest events; market size per game; marketplace share; method and limits. One top outlet gets it under embargo 5 working days early; 5 to 10 creators get it 48 hours early (section 7).

Targets: 5 index citations by month 6, 30 by month 12 (cumulative articles or videos that name an index). Stop or double down: if a market-moving event passes and no outlet cites the index, review the list and the response time before the next event; after the first citation, raise the owner's public relations time from 1 to 3 hours a week for the following month.

## 4. Retention product loops

Priority order follows the research. Free-tier limits come from MON-1: 5 alerts, one portfolio, 90 days of history.

| # | Loop | Phase | Trigger | Action | Reward | Return path | Metric | Deliberately excluded |
|---|---|---|---|---|---|---|---|---|
| 1 | Price alerts | 2 | Price or index crosses the user's threshold | User sets item, direction, value, channel (email, Telegram, Discord webhook, web push) | Timely message with price, source marketplace and observation time (DATA-3) | Link to the item page | Accounts with at least one active alert; alert click rate | SMS; alerts on gambling outcomes; more than one message per alert per 6 hours |
| 2 | Inventory tracker and value card | 2 | Daily value change; weekly summary | Sign in with Steam or paste a public profile URL | Total value, daily change, history chart, best and worst item | `/account/` portfolio page; weekly email | Inventories tracked; weekly active trackers; cards shared | Private inventories; logged-in Steam endpoints (DATA-4); trading or selling features (POS-2) |
| 3 | Browser extension | 3 | Any visit to a Steam Market or inventory page | Install once | Cross-market price and index data in place | Deep link on every overlay | Weekly active users | See section 8 |
| 4 | Watchlists | 2 | "My movers" block changes daily | Star an item on any page | Personal movers list on the account dashboard | Account dashboard; weekly email | Accounts with a watchlist of 3 or more items | Social following of other users' lists |
| 5 | Daily movers page | 1 | Fixed refresh: hourly at five past, official daily list frozen at the close | None; visit `/cs2/movers/gainers/` or `/losers/` | A fresh, complete list every day at a known time | Bookmark; daily post links | Direct visits to movers pages | Unfiltered lists (items below a liquidity floor are excluded to stop manipulation) |
| 6 | Personalised weekly email | 2 | Sunday 17:00 | Opt in | Own inventory change, fired alerts, watchlist movers, market summary | Links to the portfolio and item pages | Click rate (not open rate) | Daily marketing emails; purchased lists |
| 7 | Public profiles and leaderboards | 4 | Monthly leaderboard reset | Explicit opt-in per profile | Rank and percentile | Profile page; shareable card | Opted-in profiles | Any default-public setting; display of Steam identifiers without consent; indexing of profiles by default |
| 8 | Prediction game | 4 | Weekly round opens Monday 00:30, closes Wednesday 23:59, settles at the following Sunday close | Guess next Sunday's index close | Points, season leaderboard, badge | Results email and page | Weekly players | Money, stakes, prizes with monetary value, odds, any wording such as "bet" or "win" (POS-5) |
| 9 | Streaks and badges | 5, only if daily use already exists | Daily visit while signed in | None | Streak count on the account page | Account page | Share of accounts with a 7-day streak | Streak-loss pressure notifications |

Inventory data tied to a Steam identity is personal data under the General Data Protection Regulation. Public profiles are opt-in, and deletion removes the public cards immediately and the profile and history within 24 hours (product specification section 6.1).

**Shareable value card.** Built: a PNG of 1200 by 630 rendered on the server with total value, item count, most valuable item, 30-day change, the date and the site URL (product specification section 6.4). It is generated only when the user presses "Create card". The card page has a "Value your own inventory" button. No Steam name appears unless the user ticks a box.

### 4.1 Onboarding sequences

**First visit (no account).** The page works fully without an account. One prompt only, placed below the main content of the page: "Get an alert when this price moves" on item pages, "See what your inventory is worth" on the home and hub pages. No pop-ups, no push permission request, no newsletter overlay.

**First sign-in.** Step 1: Steam sign-in (TECH-11) returns the visitor to the page they came from. Step 2: if the inventory is public, its value is shown within 10 seconds; if it is private, a short instruction explains how to make it public and offers the watchlist instead. Step 3: three suggested alerts based on the most valuable items. Step 4: one screen asks for an email address and offers the weekly report (unticked box, double opt-in).

**First alert.** After saving: confirm the channel with a test message; offer one more channel (Telegram or web push; this is the only place the browser push permission is requested); show "4 of 5 free alerts left". When the first alert fires, the message ends with one line suggesting an alert on the opposite side.

### 4.2 Email lifecycle

Rules: double opt-in; an unsubscribe link in every email; alert emails are transactional and separate from the newsletter consent; Danish marketing law requires prior consent for electronic marketing (Verify the exact wording with the legal document). Track clicks, not opens: open rates are inflated by mail privacy features. Niche newsletters typically see 2 to 5 percent clicks (Verify).

Welcome series (sent only to confirmed subscribers):

| Email | When | Subject line | Content outline |
|---|---|---|---|
| 1 | Immediately | "Your Virtual Economy Index account is ready" | What the site is in two sentences; the three things to set up (alert, inventory, watchlist) with one button each; neutrality statement |
| 2 | Day 2 | "What is your inventory worth today?" | Inventory value if tracked, otherwise how to track it; how the price is calculated across marketplaces; link to the value card |
| 3 | Day 5 | "The one number to watch: VEI CS2 100" | What the index is, the current level, a chart, how to read it; link to the methodology and the weekly report |
| 4 | Day 10 | "Three tools most traders miss" | Trade-up calculator, fee calculator, case expected value pages; the Discord bot and Telegram bot; a mention of Plus (MON-2) in one line, no discount pressure |

Weekly market report ("The VEI Weekly", Sunday 17:00, generated by the worker, approved by the owner in the first 8 weeks, automatic after):

1. Index levels and weekly change, one chart.
2. Five gainers and five losers with one-line reasons.
3. What changed: updates, drop pool changes, tournament effects.
4. One original statistic of the week (also posted to Reddit and X).
5. Calendar: events in the next 14 days (section 11).
6. Personal block for signed-in subscribers: inventory change, alerts fired, watchlist movers.

Re-engagement: after 60 days without a click, one email "Still want the weekly numbers?" with the subscriber's inventory change since their last visit. After 90 days without a click, one final email, then automatic unsubscribe from the newsletter. Alerts continue. Referral rewards are product features (extra alerts for 3 months), never money.

Targets: 600 newsletter subscribers by month 6, 5,000 by month 12; click rate of 3 percent or more. Stop or double down: below 1.5 percent clicks for 8 weeks, rework the format before adding subscribers; above 5 percent, add a second, shorter midweek "movers" edition.

## 5. Automated distribution

Phase 2. Code: `Worker/Distribution/`, one `IBackgroundJob` per job, run by the worker's scheduler (TECH-4; `docs/06-architecture.md` section 2.3), each registered through the feature's own extension method (REPO-3).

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

Owner: 15 minutes a week to review the sent log; replies to large community accounts with a chart by hand (1 hour a week). Targets: 1,500 followers across X and Bluesky by month 12 and at least 3 journalists from the list following. Stop: under 100 visits a month from a channel at month 9 means it stays automated with zero owner time. Double down: when a post passes 50,000 views, the owner posts a follow-up thread within 2 hours.

### 5.2 Installable Discord bot

Phase 2. Slash commands only, so no privileged message-content intent is needed.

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

Owner: 30 minutes a week listing and answering support. Target: 40 servers by month 6, 250 by month 12 (research range 100 to 500 in year one, Verify). Stop: under 20 servers at month 8 means listings only, no outreach. Double down: above 100 servers by month 8, add the `/compare` command and server-level leaderboards.

### 5.3 Telegram bot and channel

Phase 2 for the English broadcast channel (same posts as section 5.1) and the alert bot. Commands: `/watch AK-47 Redline < 20`, `/list`, `/remove`, `/price`, `/index`, `/link` (connects a site account). Alerts respect the free limit of 5 through the linked account; unlinked users get 2. A Russian channel starts with the Russian language in phase 5; Portuguese and Turkish channels start with those languages in phase 4. Target: 200 bot users by month 6, 1,500 by month 12.

### 5.4 Web push

Phase 2. Used only for alerts and, by separate opt-in, the daily close. The permission prompt appears only after the visitor creates an alert and chooses push. Expected opt-in is 5 to 15 percent on desktop and lower on mobile; iPhones require the site to be installed to the home screen (Verify). At most 3 pushes per user per day. Stop: if fewer than 3 percent of alert creators choose push after 3 months, hide the option.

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
| r/2007scape, r/pathofexile | about 1 million each | Charts after updates, only once those economies are live (phase 4 and later) | Per event | No real-money trading talk |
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
- **On-stream inventory value overlay** (phase 4, after inventory tracking): a browser source for OBS Studio at a secret URL showing live inventory value, session change and a small logo, plus an `!inventory` chat reply pointing to the opted-in public profile. Excluded: any "last unboxed item" display. Confirm that no comparable overlay exists before building (Verify).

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

Phase 3. Code in `extension/`. Manifest V3. The largest incumbents have about 1,000,000 users each (verified from store pages); the extension must not copy them, so it shows what they do not: index and cross-market history.

| Release | Phase | Features |
|---|---|---|
| 1.0 | 3 | On Steam Community Market item pages and inventory pages for Counter-Strike 2: cross-market reference price with source count and observation time, 30-day sparkline, all-time percentile, index membership, and a link "Full history on Virtual Economy Index". A toolbar pop-up with today's index close. No account needed. |
| 1.1 | 3 | "Add alert" and "Add to watchlist" buttons for signed-in users. |
| 1.2 | 4 | Total inventory value on the Steam inventory page and one-press sync to the site's tracker. |
| 2.0 | 4 to 5 | Rust, Dota 2 and Team Fortress 2 market pages, where incumbents are weak. |

Permissions: host access to `steamcommunity.com/market/*`, `steamcommunity.com/id/*/inventory*`, `steamcommunity.com/profiles/*/inventory*` and `api.virtualeconomyindex.com`; the `storage` permission. Nothing else. The extension never reads Steam cookies or session data, never buys, sells, lists or accepts trades, loads no remote code, carries no advertising and no affiliate links. The source code is public so that traders, who fear inventory theft, can inspect it.

Store listing: Chrome Web Store, Firefox Add-ons, Microsoft Edge Add-ons. Name: "Virtual Economy Index: prices and index for Steam Market". Short description: "See cross-market prices, price history and index data on Steam Market and inventory pages." The listing states the single purpose, links the privacy policy and says "Not affiliated with Valve".

Policy risks: store review delays (allow 2 weeks); the single-purpose and limited-data-use rules of the Chrome Web Store; Valve changing page structure (keep selectors in one file and run a daily automated check against a public page); the Steam Subscriber Agreement grey area (DATA-4), so the extension has its own remote disable flag read from the API.

Owner: 2 hours a week in the launch month, then 30 minutes. Target: 300 weekly active users by month 6, 5,000 installs by month 12, 15,000 by month 18 (research range 5,000 to 20,000 in year one, Verify). Stop: under 1,000 installs 4 months after launch means maintenance only. Double down: above 5,000 before month 10, bring release 2.0 forward.

## 9. Free API, embeddable widgets and open dataset

Phase 3. These exist to earn links from developers, wikis, students and researchers.

**Free API tier.** Keyed, rate limited (limits set in `docs/05-monetisation-plan.md` section 8), on `api.virtualeconomyindex.com` (HOST-4). Attribution rule in the terms: any public use shows "Data: Virtual Economy Index" as a followed link to `https://virtualeconomyindex.com/` or the specific page. Keys used publicly without attribution get one warning email, then suspension. Commercial use requires Pro (MON-2). University addresses get an extended free tier on request through the "For researchers" section of `/press/`, which also gives a citation string.

**Embeddable widgets.** Three widgets: index chart, item price chart, index ticker. A "Get this chart" button on every index and item page shows the snippet:

```html
<div class="virtual-economy-index-embed">
  <iframe src="https://api.virtualeconomyindex.com/embed/v1/indexes/cs2-100/chart?theme=dark&range=90-days"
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

Owner: 1 hour a week (key requests, outreach to wikis and researchers). Target: 60 referring domains by month 6 and 300 by month 12 across all link earners; 25 live embeds by month 12. Stop: fewer than 5 embeds 6 months after launch means no more widget types. Double down: when a wiki adopts a widget, build the variant that wiki asks for.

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
| Old School RuneScape updates, Path of Exile leagues, card set releases | Same update-impact template per game | Phase 4 and 5 |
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

| Order | Language | Phase | Community channels | Notes |
|---|---|---|---|---|
| 1 | Portuguese (Brazil) | 4 | YouTube, Discord, Telegram | Prices shown in Brazilian real |
| 2 | German | 4 | Reddit, YouTube, German gaming press | Press covered the 2025 crash in German (Verify) |
| 3 | Polish | 4 | Discord, YouTube | Large share of the trading audience |
| 4 | Turkish | 4 | Telegram, Discord | Prices shown in Turkish lira |
| 5 | Russian | 5 | Telegram, VK, Russian gaming press that already cites market capitalisation data (Verify) | Research rates this the best return of any non-English language; check sanctions and payment limits before any monetisation |

Chinese is not planned: the audience is the largest by value, but its marketplaces cannot be covered under DATA-4 and it has no prefix in URL-6.

What gets translated first: (1) interface strings and item, index and movers templates; (2) the automated post templates and a Telegram channel per language; (3) bot replies; (4) the methodology pages and the top 20 glossary terms; (5) the weekly email. Articles come last. An artificial intelligence model produces the translation; a native speaker reviews the top templates and the post templates once (paid per job, about 100 euro per language). Target: each language reaches 5 percent of visits within 6 months of launch. Stop: a language under 2 percent after 6 months gets no channel work.

## 13. Paid acquisition

Rule: paid traffic to content pages is never allowed. Arithmetic from the research (all Verify): display advertising earns about 0.002 to 0.008 United States dollars per session, and affiliate income may lift the blend to 0.01 to 0.03 dollars. A Reddit click in gaming costs an estimated 0.20 to 0.80 dollars. A paid visit therefore costs 10 to 100 times what it earns.

Paid acquisition is allowed only to buy a retained user (an extension install or an alert sign-up), to sell Plus once lifetime value has been measured, or to boost an already successful study for 48 hours. An extension install is valued at more than 50 one-off visits (Verify), which is 0.50 to 1.50 dollars; the ceiling is therefore 1 dollar per install and 1 dollar per alert sign-up.

First-year budget: at most 900 United States dollars, all experimental.

| Test | When | Budget | Design | Pass |
|---|---|---|---|---|
| Extension installs on Reddit Ads | Month 7 | 10 dollars a day for 14 days (140) | Two creatives, targeting Counter-Strike trading subreddits, landing on the store listing | Under 1 dollar per install and 30-day retention above 40 percent |
| Alert sign-ups on Reddit Ads | Month 8 | 10 dollars a day for 14 days (140) | Landing on the inventory value page | Under 1 dollar per account with an active alert |
| Study boost | Months 9 to 12, once | 150 | Boost a post that already performed without payment, 48 hours | Cost per visit under 0.10 dollars and at least 3 new referring domains |
| Reserve for repeating a passed test | Months 9 to 12 | 470 | Same design, double the daily budget | Same thresholds |

Advertising text never mentions case opening, winning or profit, because advertising platforms may classify the site as gambling (Verify). No advertising is bought on gambling-related placements. A failed test is not repeated in year one.

## 14. Twelve-month calendar

Owner hours are for growth work only, not for reviewing code.

| Month | Phase | Actions that start, by channel | Owner hours per week |
|---|---|---|---|
| 1 | 0 to 1 | Indexes: closes calculated privately from the first day of data. Community: founder Reddit account starts commenting; names reserved on X, Bluesky, Telegram, Discord, Steam, YouTube and the extension stores. Partnerships: DATA-6 emails with the marketplace template. | 4 |
| 2 | 1 | Indexes: index pages, methodology pages and movers pages live. Press: journalist list built. Community: Reddit comments continue. | 5 |
| 3 | 2 | Distribution: post generator live on Telegram, Bluesky, Discord and X. Retention: accounts, watchlists, alerts. Press: press page and kit; rapid-response rehearsal with a past event. Events: update monitor live. | 6 |
| 4 | 2 | Retention: inventory tracker, value card, weekly email, welcome series, web push. Bots: Discord bot and Telegram bot listed. Community: own Discord server; first weekly Reddit recap; two Steam guides. Statistics pages live. Journalist request alerts on. | 8 |
| 5 | 3 | API and embeds: free tier and widgets. Creators: presentation mode and "This week's data". Studies: first quarterly study. | 8 |
| 6 | 3 | Extension: release 1.0 submitted to three stores, then 1.1. Open dataset: first monthly publication. Partnerships: wiki outreach. | 8 |
| 7 | 4 | Paid: test 1. Expansion: bot and post templates extended to Rust, Dota 2 and Team Fortress 2. Creators: first outreach batch of 30. | 8 |
| 8 | 4 | Paid: test 2. Studies: second study. Localisation: Portuguese (Brazil) and German with Telegram channels. Retention: prediction game. | 8 |
| 9 | 4 | Localisation: Polish and Turkish. Retention: opt-in public profiles and leaderboards. Extension: release 1.2. Video: weekly recap pilot. Creators: stream overlay. | 9 |
| 10 | 5 | Partnerships: tournament sticker widget for the next Major. Extension: release 2.0. Paid: study boost if a study qualifies. | 8 |
| 11 | 5 | Studies: third study. Localisation: Russian with its Telegram channel. Annual report: data freeze rules and outline. | 8 |
| 12 | 5 | Annual report: draft, embargo offers to one outlet and to creators. Review: every channel against its stop or double-down indicator; next year's plan. | 10 |

## 15. Ranked actions and things not done

The 15 highest return-on-effort actions:

| Rank | Action | Phase |
|---|---|---|
| 1 | Named, documented indexes with a daily close and methodology pages | 1 |
| 2 | Press kit and rapid-response workflow for update days | 2 |
| 3 | Price alerts on email, Telegram, Discord and web push | 2 |
| 4 | Inventory value tracker with shareable value card | 2 |
| 5 | Automated chart posts to X, Telegram, Bluesky and Discord | 2 |
| 6 | Founder presence in r/csgomarketforum and event-day charts in r/GlobalOffensive and r/dataisbeautiful | 0 onward |
| 7 | Installable Discord bot with channel subscriptions | 2 |
| 8 | Citation-ready statistics pages with "Cite this" boxes | 2 |
| 9 | Free attributed API, embeddable charts and open dataset with a digital object identifier | 3 |
| 10 | Browser extension with index and history overlay on Steam pages | 3 |
| 11 | Weekly newsletter generated from the same data | 2 |
| 12 | Event calendar and automatically generated event pages | 2 |
| 13 | Creator data programme | 3 |
| 14 | Quarterly data studies and the annual report | 3 and 5 |
| 15 | Localisation with Telegram channels (Portuguese first, Russian in phase 5) | 4 and 5 |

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

Built in phase 2 as a private page under `/account/` for the owner, refreshed every Monday at 06:00, with a 12-week trend per indicator. Cloudflare Web Analytics (HOST-7) uses no cookies and cannot report returning visitors, so that indicator is defined from first-party server data.

| Indicator | Exact definition | Month 6 | Month 12 |
|---|---|---|---|
| Returning visitor share | Visits in the week that carry a signed-in session, or arrive tagged from email, alert, extension, bot or web push, divided by all visits | 20% | 35% |
| Alert subscribers | Accounts with at least one active alert | 500 | 3,000 |
| Inventories tracked | Accounts or public profiles with a value calculated in the past 7 days | 800 | 6,000 |
| Extension installs | Weekly active users summed across the three stores' dashboards | 300 | 5,000 |
| Newsletter subscribers and clicks | Confirmed subscribers; unique clicks divided by delivered for the latest weekly report | 600; 3% | 5,000; 3% |
| Referring domains | Domains linking to the site according to Search Console and Bing Webmaster Tools, excluding our own properties | 60 | 300 |
| Index citations | Cumulative articles, papers or videos above 10,000 views that name an index, logged by hand from news alerts | 5 | 30 |
| Bot installs | Discord servers with the bot installed; Telegram bot users active in 30 days | 40; 200 | 250; 1,500 |
| Live embeds | Distinct host domains requesting an embed in the week | 5 | 25 |
| Total visits | Cloudflare Web Analytics visits in the past 28 days | 15,000 | 80,000 |

Review rule: every Monday the owner spends 20 minutes on the dashboard. An indicator below half its target path for 4 weeks triggers the "stop" check of its channel; an indicator above 150 percent of its path for 4 weeks triggers the "double down" action. Each decision is written to a growth log, a dated list the owner keeps in `docs/growth-log.md`, so later agents can see why a channel was stopped or expanded.
