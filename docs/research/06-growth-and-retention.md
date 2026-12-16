# 06 — Growth and retention beyond search: channels, public relations and link earning

Research date: 2026-12-16. Scope: every acquisition and retention channel except search engine optimization, for virtualeconomyindex.com (VEI). Operator: one developer in Denmark, small budget, AI agents doing most production.

## How to read this report (verification status)

The shared web-fetch budget for this session ran out partway through. Each claim is therefore tagged:

- **[V]** read on the source page during this session.
- **[T]** supported only by a search-result title or URL; the page was not opened.
- **[U]** unverified: from background knowledge or my own estimate. Check before it is used in a plan that costs money.

Not retrieved and to be checked before execution: current subreddit subscriber counts and rules (except r/GlobalOffensive), extension counts for BetterFloat and Pricempire, creator price lists, Google/TikTok ad policy wording, X API prices, Steam user-content rules.

## Core thesis

1. **The product that earns coverage is a branded number.** When Valve's October 2025 trade-up change crashed prices, the Bloomberg-bylined story (Cecilia D'Anastasio, 23 October 2025, "Market for 'Counter-Strike' Items Falls $1.75 Billion Overnight") credited the figure to "Pricempire, an analytics company" [V]. Tom's Hardware's $6.08 billion to $3.08 billion figures were also "according to Price Empire" [V]. Dozens of outlets repeated those numbers (Kotaku, Dot Esports, GamesRadar, Hypebeast, Notebookcheck, PC Games, Sportskeeda, crypto press) [T]. One site owned the citation because it had a public, named, live market-capitalisation figure on the day journalists needed one. VEI's name is already an index name; the plan is to be the second source every journalist checks, then the first for anything outside Counter-Strike.
2. **Retention comes from utility the visitor configures** (alerts, tracked inventory, watchlist, extension), not from content.
3. **Distribution should be embedded in other people's surfaces** (Discord servers, streams, articles, Steam pages); each is a permanent link back.

---

## 1. Reddit

**Scale and role.** Reddit reported 130.3 million daily active uniques in Q2 2026, up 18% year on year, with logged-out (mostly search) visitors up 27% [V]. Its place in AI answers is real but volatile: Semrush reported Reddit's share of ChatGPT citations at 3.8% in July to early August 2026, falling to 0.5% in mid-August (an 86% drop, flagged as provisional); Google AI Mode share fell 31% and AI Overviews 11% in the same window; a year earlier Reddit had dropped from roughly 60% of ChatGPT responses to about 10% [V]. Conclusion: treat Reddit as a community and reputation channel that also feeds search and AI answers, not as an AI-visibility hack to build a plan around.

**Communities** (subscriber counts are approximate and [U]; rules [U] unless tagged):

| Subreddit | Approx. size | What works | Promotion rules |
|---|---|---|---|
| r/GlobalOffensive | ~2.5–3M | Update analysis, crash charts, odd statistics | Undisclosed participation threshold before video/stream links are allowed; no self-promotion in match threads [V]. Trading/market posts are routinely redirected elsewhere [U] |
| r/csgomarketforum | ~200–300K | The core audience: investing discussion, market analysis, tools | Tool posts tolerated if useful and not spammed; mods remove referral links [U] |
| r/cs2 | ~300–500K | Looser moderation, casual skin questions | Lenient [U] |
| r/GlobalOffensiveTrade | ~300K | Trade listings with strict format; price-check threads | Not a content channel; strict bot-enforced format [T] |
| r/2007scape | ~1M+ | Grand Exchange charts after updates; humour | Very meme-driven; tools welcome if free and no real-money trading [U] |
| r/pathofexile | ~900K–1M | League-start currency charts | Real-money trading talk banned [U] |
| r/Steam | ~2–3M | Sale statistics, Steam Market oddities | Limited self-promotion [U] |
| r/dataisbeautiful | ~20M+ | One clean original chart with a surprising claim | Must be tagged [OC], author must comment the data source and tool; watermark allowed, link in comment not in title [T/U] |
| r/gaming | ~45M+ | Only mass-interest stories | Hostile to promotion [U] |
| r/pkmntcg / r/PokemonTCG / r/PokeInvesting | ~0.3–1M+ each | Set price indexes, sealed-product return charts | Varies [U] |
| r/Economics | ~4–5M | Article links only; self-posts restricted | Hard; better r/dataisbeautiful, r/investing-adjacent subs [U] |

Platform-wide, Reddit's old "no more than about 10% of your activity should be self-promotion" guideline remains the working norm moderators apply [T].

**What goes viral [T/U]:** one chart of a dramatic event within hours; absurd-scale comparisons; return tables ("every case since 2013, annualised"); expected-value maths for case opening and trade-ups; windfall and loss stories; long-horizon animated charts.

**Tactics.**
- One named founder account, not a brand account; three months of real comments in r/csgomarketforum before any link.
- Post charts as images with the domain watermarked; source and method in the first comment.
- Weekly recap self-post in r/csgomarketforum with moderator consent.
- Effort: 3–4 hours a week. Yield [U]: a front-page hit brings 2–20K visits, about one in 10–15 attempts; routine posts bring hundreds of engaged visits.

**Reddit Ads.** Reddit publishes no official cost benchmarks; it reported ad prices up about 40% year on year in Q2 2026 [V]. A third-party guide puts gaming at $0.20–$0.80 per click and $2–$6 per thousand impressions, with a $5/day minimum [V, third-party estimate]. See section 10.

## 2. Discord and Telegram

**Discord bot as distribution.** A price bot that other servers install puts the brand and a link into every price query in those servers. Precedent: "Prices by Skin.Broker" is listed on top.gg and discordbotlist; "CS2 Market Sniper" and "Cs2 Skin Price Bot" also exist [T]; server counts were not retrieved. Specification:
- Slash commands (`/price`, `/inventory`, `/movers`, `/index`, `/alert`), which avoid the privileged message-content intent; every reply embeds a chart and a tracked link.
- Channel subscriptions ("post daily movers in #channel") as the hook for server owners.
- Discord requires developer verification once a bot passes 75 servers [U; confirm in current docs]. List on top.gg, discordbotlist.com and the App Directory.
- Effort: 1–2 weeks of agent work. Yield [U]: 100–500 servers in year one.

**Own server.** Automated channels (movers, update alerts, index close) plus one discussion channel; apply for Server Discovery when eligible (Skinscanner's server is listed there [T]). It is a retention and feedback surface, not an acquisition channel.

**Telegram.** The main channel for Russian-speaking, Turkish and much of the Brazilian trading audience; Russian skin channels such as LIS-SKINS are tracked on Telemetr [T] (sizes not retrieved). Run English and Russian broadcast channels from the same automation as X, plus an alert bot (`/watch AK-47 Redline < 20`), which is cheaper than email alerts and has near-complete delivery.

## 3. YouTube, TikTok, Reels, Shorts

**Demand.** Streams Charts describes four established skin-content formats: mass unboxings, skin trading, giveaways and battles, and reaction content, and cites about $4.2 billion of 2025 trading volume and roughly 10 million marketplace users [V, secondary]. Sponsor-tracking sites list Skinport, SkinsMonkey, Skin.Club, CSGO-Skins, Skin.Land, SkinSwap, SkinVault and Skinplace as active YouTube sponsors [T]. This means creators in the niche are used to being paid, mostly by case-opening and marketplace sites with far higher revenue per user than a data site. Do not compete on sponsorship money.

**Sponsorship rates [U].** General YouTube integrations cost roughly $15–$40 per thousand expected views and case-opening sites pay above that, so a 50K-view video is about $750–$2,500. Not affordable as a habit.

**What is affordable: be the creators' data source.** Investing creators screen-record price sites constantly (Pricempire, CSFloat, Steam Market charts) [U]. Offer:
- Free "creator" tier: no-watermark-removal but clean, high-contrast, 16:9 "presentation mode" charts with a large logo, and a one-click "copy chart as image/video".
- A public page "This week's data for creators" with the five most interesting facts, pre-rendered charts and a required attribution line.
- Early access to data studies under embargo for 5–10 mid-sized creators (10K–200K subscribers). Cost: zero; yield: on-screen brand exposure and description links.

**Automated faceless formats** (agent-produced, human-approved):
1. **Weekly market recap** (60–90 seconds vertical; 4–6 minutes horizontal): index change, top five gainers and losers, one explanation, one chart. Template video rendered from data (Remotion or similar), synthetic or founder voice.
2. **"Biggest mover of the day"** Short: one item, one chart, 20 seconds.
3. **Event explainers** within 6 hours of a Counter-Strike update: "what the update did to prices".
4. **Evergreen series**: "If you bought every case in 20XX", "The most expensive items ever sold", "What $100 of skins in 2015 is worth now".

Cautions [U]: YouTube penalises mass-produced repetitive content and TikTok restricts gambling-adjacent content, so keep videos analytical and never show gambling sites. Expect 3–6 slow months; Shorts convert under 0.5% to visits. The value is brand recall, not clicks.

## 4. X, Bluesky, Threads

- **X** is where Counter-Strike traders, data miners and esports journalists are. Automate: daily index close with chart image, intraday "mover alert" when an item or the index moves more than a threshold, update-day threads. Reply with charts to large community accounts when they discuss prices (manually; automated replies get accounts limited). Cost warning: X moved to paid, usage-priced API access and reportedly raised the price of posts containing links sharply in 2026 [T]; post images without links and put the link in the profile and first reply, or post manually via scheduling.
- **Bluesky** (free API, labelled bots accepted [U], many journalists and academics) and **Threads** (publishing API with daily caps [U]): mirror only.
- Yield [U]: hundreds of visits a month in year one; the value is being visible to journalists.

## 5. Steam and browser extensions

**Steam surfaces.** A useful Counter-Strike 2 Steam Guide ("How skin prices work", "Trade-up maths") ranks in Google and in the client and can carry one or two contextual links; groups and Workshop are not worth effort. Steam shows a warning for unknown external domains and removes advertising and referral links [U; rules page did not load]. The Steam Web API terms allow 100,000 calls a day, require a privacy policy, forbid implying Valve endorsement and let Valve revoke access at any time [V].

**Browser extensions are the largest proven daily-return mechanism in this niche.** Chrome Web Store figures read this session:

| Extension | Users | Rating |
|---|---|---|
| CSFloat Market Checker | 1,000,000 | 4.0 (587) [V] |
| Steam Inventory Helper | ~1,000,000 | 4.9 (~18K) [V] |
| CS2 Trader – Steam Trading Enhancer | ~300,000 | 3.2 (154) [V] |
| BetterFloat | not retrieved; order of 100K+ [U] | |
| Pricempire extension | not retrieved [U] | |

Why they drive returns: the extension injects third-party prices, float values and profit figures into Steam inventory, market and trade-offer pages, so the user meets the brand on every Steam visit, and each injected price is a deep link to the site. CSFloat used its extension as the on-ramp to its marketplace.

VEI angle (do not clone incumbents): an index and history overlay on Steam Market and inventory pages (reference price, 30-day sparkline, all-time percentile, "add alert"), later for other games' Steam markets where incumbents are weak. Effort: 3–5 weeks plus store review; Manifest V3; Steam-only permissions. Yield [U]: 5–20K installs in year one, each worth more than 50 one-off visitors.

## 6. Email, push, alerts and product retention

**Benchmarks.** beehiiv reports average open rates above 41% across its publishers in 2025 [V]; such figures are inflated by Apple Mail privacy auto-opens, so track clicks (2–5% is typical for niche newsletters [U]). Web push opt-in runs roughly 5–15% on desktop and lower on mobile, with iOS requiring an installed web app [U].

**Weekly market report format** ("The VEI Weekly", Sunday evening CET, before the trading week):
1. Index level and change, one chart.
2. Five gainers, five losers, with one-line reasons.
3. "What changed" (updates, drop pool changes, tournament effects).
4. One original statistic of the week (also posted to Reddit and X).
5. Calendar: upcoming events (section 11).
6. Personalised block for logged-in users: your inventory change, your triggered alerts.

Growth: every alert sign-up carries a newsletter opt-in; the inventory result page offers "email me this weekly"; referral rewards are premium features, not money.

**Retention feature ranking** (by expected daily/weekly return per unit of effort):

1. **Price alerts** (email, Discord direct message, Telegram, web push). User-configured, event-driven, the cheapest reliable return loop. Free tier with a cap, more on premium.
2. **Inventory/portfolio tracking** via Steam sign-in or public profile URL: daily value, profit and loss, history chart. The reason to open the site every day.
3. **Browser extension** (section 5).
4. **Watchlists** with a personalised "my movers" home page.
5. **Daily movers and "market today" page**, updated on a fixed schedule so a habit can form.
6. **Weekly email digest** personalised from 1, 2 and 4.
7. **Shareable inventory value card** (image with total value, best item, percentile rank, site URL). Acquisition loop more than retention; very cheap to build once inventory tracking exists.
8. **Public profile pages and leaderboards** ("top inventories", "best performers this month"), opt-in only.
9. **Prediction game** (guess next week's index; season leaderboard) — engagement without money, avoids gambling framing.
10. **Streaks and badges** — lowest; add only if data shows daily use already.

Privacy note: inventory data linked to Steam identities is personal data under GDPR; public profiles must be opt-in, with deletion.

## 7. Digital public relations and link earning

**How a branded index gets cited.** The Big Mac Index and Case-Shiller are named, documented, scheduled, historical and quotable in one sentence. Pricempire's market-capitalisation figure met a weaker version of that and still won the October 2025 coverage [V]; 2026 record-high headlines repeated the pattern [T].

Build list:
- **Named indexes**: "VEI CS2 Index", "VEI Case Index", "VEI Knife Index", later "VEI Virtual Economy Composite" across games. Daily close, base value 100 at a fixed date.
- **Methodology page** with constituents, weighting, data sources, revision policy, and limitations. This is what distinguishes VEI from marketplace marketing figures and what academics need.
- **Press page**: one-paragraph description, founder name and contact, response-time promise, downloadable charts (light and dark, PNG and SVG), citation format, licence (CC BY 4.0 for index data), and "last updated" times.
- **Live statistics pages** written for citation: "Counter-Strike skin market size", "Steam Market statistics", "Case opening odds and expected return", "Most expensive skins ever sold", each with dated figures and a "cite this" box. Statistics pages attract passive links because writers search for a number and link the source.
- **Rapid-response notes**: within two hours of a market-moving update, publish a short dated note with the index move, a chart and two quotable sentences, then send it to the list below.

**Outlets.** Coverage of the 2025 crash: Bloomberg [V], Tom's Hardware [V], Kotaku, Dot Esports, GamesRadar, Hypebeast, Notebookcheck, PC Games (Germany), Sportskeeda, Yahoo Tech, The Star, crypto press [T]. Also relevant [U]: PC Gamer, Dexerto, Eurogamer, GamesIndustry.biz, Polygon, The Verge, HLTV, Esports Insider, Insider Gaming, and Danish media (DR, TV 2, Børsen) for a local-founder angle.

**How to pitch.** Build a list of 40–60 named reporters who have written about skins, loot boxes, game economies or collectibles in the past 18 months. Email subject is the number ("CS2 item index fell 18% in 6 hours after tonight's update — chart and data"). Body under 120 words, chart attached and linked, data offered under free licence, founder available for a quote. Pitch only when there is news; two or three useful emails a year build more trust than a monthly release. Offer exclusives on annual reports to one top outlet.

**Journalist-request services in 2026.** BuzzStream's study of May–June 2025 found Qwoted had by far the most requests (roughly 10,800, about 70% from high-authority outlets); Source of Sources about 900 with the highest follow-link rate (36%); HARO was shut by Cision in December 2024 (as Connectively) and then revived under Brett Farmiloe with manual review and three emails a day, though 38% of its requests came from very low-authority sites [V]. Help a B2B Writer and Featured still operate [T]. For VEI the relevant queries (gaming, collectibles, alternative investments, youth gambling) are rare; set up keyword alerts on Qwoted and Source of Sources and let an agent draft replies for founder approval. Effort: 30 minutes a week. Yield: a handful of links a year.

**Original data studies** (one per quarter; each also a video, Reddit post and newsletter lead): an annual "Virtual Economy Report" comparing returns with the S&P 500, gold and bitcoin; "the real expected return of every case"; an event study of what game updates do to prices; an estimate of Steam Market fees paid to Valve.

**Free API and embeds.** A free, keyed, rate-limited API with required attribution ("Data: Virtual Economy Index" with link) seeds hobby projects, Discord bots, spreadsheets and student theses, each a link. Embeddable chart widgets (script or iframe) with a visible, followed attribution link: offer to fan wikis, bloggers and news sites; publish a "chart for this article" generator. Open a monthly CSV/Parquet data dump on GitHub, Kaggle and Hugging Face with a DOI via Zenodo.

**Academic interest is real and growing.** Found this session: a 2025 Frontiers in Artificial Intelligence article on skin price modelling, a 2025 Finance Research Letters paper, a 2026 arXiv paper "CSTrader: A Testbed for Language-Grounded Trading in a Community-Driven Virtual Asset Market", a Finnish thesis on the 2025 crash, and a Tampere University game research lab post on Valve reshaping the skin ecosystem [T]. Academics need clean historical data and a citable source. Provide a "For researchers" page, a citation string, a DOI dataset and free extended API access for university addresses. University and journal links are among the strongest available, and gambling-harm researchers are frequently quoted by mainstream press.

## 8. Community and user-generated content

- **Comments on item pages**: spam-prone and a magnet for phishing "trade offer" links; moderation cost exceeds value. Defer until 50K+ monthly users.
- **Predictions**: structured votes and price targets, not free text; near-zero moderation, unique page data, a reason to return. Launch with this.
- **User guides**: by invitation, edited before publishing.
- **Forum**: do not build; the audience lives on Reddit and Discord and an empty forum signals a dead site.
- Rankings: genuine discussion can help; thin or spam content hurts and brings EU Digital Services Act notice-and-action duties [U].

## 9. Partnerships

- **Marketplaces**: list every marketplace with a neutral profile page and price comparison; ask each for a link from their "as seen on / price sources" pages; most run affiliate programmes (revenue) and blogs (guest data). Stay neutral: disclose affiliate links, never rank by payout.
- **Streamers**: a browser-source overlay for OBS showing live inventory value, session change and "last unboxed item value", with a small logo and `!inventory` chat command pointing to a public profile page. No directly comparable inventory-value overlay appeared in a quick search (existing overlays are for match stats) [T], so this may be open ground; confirm before building. Effort 1–2 weeks after inventory tracking exists.
- **Tournament organisers and esports media**: offer a free "sticker capsule price tracker" widget during Majors and a "team sticker index" (which team's stickers are worth most), a ready-made story for HLTV, Dust2, Dexerto.
- **Liquipedia**: commercial links are removed but data references for specific facts can survive [U]; do not spam.
- **Fan wikis** (Counter-Strike Fandom, Old School RuneScape Wiki, Path of Exile wiki): offer embeds with attribution and cross-game context.
- Valve restricted skin-site sponsorship visibility at sanctioned events in 2025 [T]; a neutral data site is not a trading or gambling site, so keep that distinction clean.

## 10. Paid acquisition sanity check

Estimates [U]: display advertising to a gaming audience earns roughly $2–$8 per thousand sessions, so $0.002–$0.008 per session; affiliate revenue might lift blended revenue to $0.01–$0.03 per session. Reddit clicks in gaming cost an estimated $0.20–$0.80 [V, third-party]; Google Search clicks on skin keywords are typically higher and compete with marketplaces whose customer value is 100 times larger. Paid traffic to content pages therefore loses money by a factor of 10–100.

Paid can make sense only to buy extension installs or alert sign-ups (test $5–$10 a day on Reddit; stop above about $1 per install), to sell premium once lifetime value is measured, or to boost an already-viral study for 48 hours. Policy risk [U]: Google and TikTok place skins gambling under certified gambling policies and a data site may be mis-flagged; never mention case opening or "win" in ads. Year-one cap: under $1,000, all experimental.

## 11. Timing hooks and newsjacking

Recurring triggers:
- **Counter-Strike**: new cases, collections and Armory rotations; trade-up or drop-pool rule changes; Major sticker capsules and end-of-sale dates (2026: IEM Cologne Major in June and a Singapore Major with stickers [T]; April 2026 was called possibly "the busiest month for CS2 skins ever" [T]); Valve policy changes.
- **Steam**: Summer and Winter sales.
- **Old School RuneScape**: weekly updates, new raids, leagues, ban waves.
- **Path of Exile**: league launches every three to four months.
- **Trading cards**: Pokémon and Magic set releases, rotations and bans.
- **Regulation**: loot-box rulings and cases against Valve.

Preparation system:
- A public **event calendar** page (itself linkable) plus an internal run-book per event type.
- **Pre-built templates**: "price tracker for <new case>" pages generated automatically within minutes of new items appearing in the data; "update impact" page with index before/after, auto-filled.
- **Monitoring** of the Counter-Strike update feed and SteamDB with a phone alert; target a chart on X and Reddit within 60 minutes and a press note within 3 hours.
- **Evergreen event hubs**: one persistent URL per Major, case or league so links accumulate.

## 12. Multi-language reach

Order of priority [U unless tagged]:
1. **Chinese**: largest market by value, anchored by Buff163, Youpin and C5 [T]; channels are Bilibili, Douyin, QQ and WeChat. Hard to enter socially; add Chinese pages, CNY and Buff prices and treat it as a search audience.
2. **Russian**: Telegram and VK; Russian gaming press (esports.ru, VGTimes, vc.ru, iXBT) cites market-capitalisation data regularly [T]. Best return of any non-English language; check sanctions and payment limits before monetising.
3. **Portuguese (Brazil)**: YouTube, Discord, Telegram; BRL pricing; cheaper creators.
4. **Turkish**: Telegram and Discord; TRY display.
5. **Polish, German, Spanish**: later; German press covered the crash in German [T].

Implementation: translate interface and templates with AI, have a native speaker review the top templates, add currency switching.

---

## Ranked: the 15 highest return-on-effort actions for months 1–12

1. **Named, documented VEI indexes with a daily close and a methodology page** — the asset every other channel points at.
2. **Press kit plus rapid-response note workflow for update days** — the October 2025 crash showed one data site collects nearly all citations.
3. **Price alerts (email, Telegram, Discord, web push)** — the main retention loop, and each alert is a newsletter opt-in.
4. **Inventory value tracker with shareable value card** — daily-use reason and built-in viral loop.
5. **Automated chart posts to X, Telegram and Bluesky (daily close, movers)** — one pipeline, three channels, constant journalist-visible presence.
6. **Founder presence in r/csgomarketforum plus event-day charts in r/GlobalOffensive and r/dataisbeautiful** — free, proven spikes, feeds search and AI answers.
7. **Discord bot other servers install** — permanent embedded distribution with channel subscriptions.
8. **Citation-ready statistics pages and "cite this" boxes** — passive links from writers looking for a number.
9. **Free attributed API, embeddable charts and open dataset with DOI** — links from developers, wikis, students and researchers.
10. **Browser extension with index/history overlay on Steam pages** — the niche's biggest proven daily-return mechanism (1M-user incumbents).
11. **Weekly newsletter generated from the same data** — owned audience; low cost once alerts exist.
12. **Event calendar and auto-generated event pages** — captures every predictable spike.
13. **Creator data programme (presentation-mode charts, embargoed studies)** — on-screen exposure without sponsorship money.
14. **Quarterly original data study, annual Virtual Economy Report** — the scheduled public-relations engine; pitch exclusives.
15. **Russian and Portuguese localisation with Telegram channels** — the largest underserved audiences per unit of effort.

Deliberately not in the top 15: paid ads, own forum, text comments, TikTok volume posting, sponsorships, Steam groups.

## Retention feature ranking (summary)

See the ranked list in section 6; the order there is the recommendation.

## Sources

Read this session:
- https://ghostarchive.org/archive/4pir9 (archived "Market for 'Counter-Strike' Items Falls $1.75 Billion Overnight", Cecilia D'Anastasio, 23 Oct 2025)
- https://www.tomshardware.com/video-games/ludicrous-usd6-billion-counter-strike-2-skins-market-crashes-loses-usd3-billion-overnight-game-update-destroys-inventories-collapses-market
- https://chromewebstore.google.com/detail/csfloat-market-checker/jjicbefpemnphinccgikpdaagjebbnhg
- https://chromewebstore.google.com/detail/cs2-trader-steam-trading/kaibcgikagnkfgjnibflebpldakfhfih
- https://chromewebstore.google.com/detail/steam-inventory-helper/cmeakgjggjdlcpncigglobpjbkabhmjl
- https://www.semrush.com/blog/reddits-citations-in-chatgpt-fall/
- https://www.digitalapplied.com/blog/reddit-statistics-2026-community-ad-data-points
- https://www.stackmatix.com/blog/reddit-ads-cost
- https://buzzstream.com/blog/journalist-request-platform-study/
- https://r.enesgenc.dev/r/GlobalOffensive/wiki/subreddit-regulations (mirror of the r/GlobalOffensive rules wiki)
- https://steamcommunity.com/dev/apiterms
- https://streamscharts.com/news/how-has-cs2-skin-economy-shaped-streaming-trends
- https://www.beehiiv.com/blog/beehiiv-the-state-of-newsletters-2026

Found by search, not opened (title-level support only):
- https://kotaku.com/counter-strike-2-cs2-valve-skin-marketplace-covert-red-2000638560
- https://www.thestar.com.my/tech/tech-news/2025/10/28/market-for-counter-strike-items-falls-us3bil
- https://www.gamesradar.com/au/games/fps/valve-does-not-get-anywhere-near-enough-criticism-about-gambling-in-its-video-games-says-dayz-creator-after-usd6-billion-counter-strike-2-market-crashes/
- https://hypebeast.com/2025/10/counter-strike-2-cosmetic-market-crash-knife-update-info
- https://www.notebookcheck.net/Counter-Strike-2-patch-ravages-an-eye-watering-2B-from-skin-market-as-knives-gloves-become-craftable.1146430.0.html
- https://www.pcgames.de/Counter-Strike-2-Spiel-74230/News/Update-Valve-zerstoert-Skin-Markt-1485096/
- https://www.sportskeeda.com/esports/why-cs2-skins-market-crash-today-october-23-2025-nearly-2-billion-market-cap-loss-explained
- https://windowsreport.com/cs2-skin-market-record-high/
- https://esports.ru/counter-strike-2/news/kapitalizaciya-skinov-cs2-na-15-dekabrya-sostavila-5-63-mlrd/
- https://www.steamanalyst.com/guides/cs2-market-report-2025
- https://dotesports.com/counter-strike/guides/cs2-skin-sponsorship-ban
- https://www.geeky-gadgets.com/april-2026-might-be-the-busiest-month-for-cs2-skins-ever-heres-everything-happening-at-once/
- https://csgoskins.gg/updates/singapore-2026-stickers
- https://esports.gg/news/counter-strike-2/iem-cologne-cs2-major-2026-returns-to-lanxess-arena-with-1-25-million-prize-pool/
- https://top.gg/bot/1193946367798820945 (Prices by Skin.Broker bot)
- https://discordbotlist.com/bots/cs2-market-sniper
- https://discord.com/servers/skinscanner-cs2-community-1333397416883261461
- https://docs.discord.com/developers/discovery/enabling-discovery.md
- https://docs.discord.com/developers/gateway/getting-started-with-privileged-intent-review
- https://docs.x.com/x-api/getting-started/pricing
- https://www.webpronews.com/xs-20-fold-api-surge-for-link-posts-hits-news-aggregators-and-developers-hard/
- https://redship.io/blog/reddit-self-promotion-rules-2026
- https://axebps-redlib.hf.space/r/globaloffensivetrade/wiki/rules
- https://axebps-redlib.hf.space/r/dataisbeautiful/wiki/rules/rule3
- https://searchengineland.com/ai-search-engines-cite-reddit-youtube-and-linkedin-most-study-473138
- https://tinuiti.com/research-insights/research/ai-citation-trends-report-q1-2026/
- https://buzzstream.com/blog/digital-pr-statistics/
- https://buzzstream.com/blog/state-of-digital-pr/
- https://searchengineland.com/guide/haro-alternatives
- https://support.google.com/adspolicy/answer/15132179
- https://ads.tiktok.com/resources/help/article/tiktok-ads-policy-gambling-and-games?lang=en
- https://help.steampowered.com/faqs/view/6862-8119-C23E-EA7B
- https://www.frontiersin.org/journals/artificial-intelligence/articles/10.3389/frai.2025.1702924/full
- https://ideas.repec.org/a/eee/finlet/v83y2025ics1544612325009298.html
- https://arxiv.org/pdf/2606.31461
- https://www.theseus.fi/items/23c7aaef-7df0-4f8c-b33d-0a5ec9f6c60a/full
- https://blogs.tuni.fi/playlab/game-related-media/how-valve-is-trying-to-re-shape-the-counter-strike-skin-ecosystem/
- https://sponsorradar.com/brands/skinport/get-sponsored
- https://creatordb.app/brands/skinsmonkey.com
- https://influencermarketinghub.com/youtube-influencer-rates
- https://telemetr.me/content/lis_skins
- https://csboard.com/en/blog/cs2-market-predictions-2026-chinese-market-trends-and-price-analysis
- https://www.airship.com/mobile-app-push-notification-benchmarks-for-2026/
- https://www.pushwoosh.com/blog/push-notification-benchmarks/
- https://obsproject.com/forum/resources/cs2-stats-overlay.2669/
