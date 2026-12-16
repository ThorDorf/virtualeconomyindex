# 10. Evidence review: product, retention, distribution and revenue assumptions

Date: 16 December 2026. Scope: web research only. Reviewed against `docs/01-decisions.md` (sections 1, 8, 9, 10), `docs/04-traffic-growth-and-retention-playbook.md` (sections 1 to 4), `docs/05-monetisation-plan.md` (sections 1, 2, 6) and research reports 05 and 06.

## How to read this review

- **Budget.** 30 page fetches were used (28 returned content, one redirected, one failed). Search returned titles only, so anything marked "title only" is weak.
- **Grades.** A: primary measurement or official statistic. B: large third-party study with stated method. C: case studies or vendor data. D: opinion or our own judgement.
- **Probabilities** are judgement, not calculation.

Labels used below: [F] read on the fetched page; [P] verified in the earlier research reports; [K] background knowledge, not checked in this session.

---

## 1. Retention features, not search, produce most visits (direct share 45 to 75 percent)

**Claim (POS-4).** Comparable sites get 45 to 75 percent of visits direct and 6 to 14 percent from search.

**Evidence.**

| Site | Month | Visits | Direct | Google | Pages per visit | Source |
|---|---|---|---|---|---|---|
| pricempire.com | November 2026 | 758,870 | 47.4% | 25.4% | 6.6 | Semrush overview [F] |
| csfloat.com | October 2026 | 16.01 million | 52.2% | 12.7% | 12.8 | Semrush overview [F] |

- Semrush figures are modelled from a panel, not measured; the Pricempire page also shows organic search at 104,020 visits (13.7 percent), contradicting its 25.4 percent.
- Of Pricempire's top five organic keywords, three are its own name (18.7 percent of organic traffic) and two are generic (2.8 percent) [F]. Much of its "search" is navigation to the brand.
- Groupon removed itself from Google for six hours and "direct" visits to deep URLs fell about 60 percent; modern desktop browsers hid 10 to 20 percent (Search Engine Land) [F]. One site, one day, old browser mix.
- [K] "Direct" also collects clicks from chat applications, extensions and email clients.

**Assessment.** The lower half of the range holds for two sites; the 75 percent end was not found, and csgoskins.gg could not be read. But "direct" does not measure habit, and nothing shows that retention features cause it. Both sites are established brands, and CSFloat is a marketplace with a one-million-user extension.

**Verdict: weakens the causal claim; supports the share.** Grade B for the share, D for the cause. Probability that retention features produce more visits than search on our site by month 24: **20 to 40 percent** (the plan itself forecasts 38 percent direct at month 18; a new domain has no brand recall to inflate direct).

## 2. Price alerts are the strongest retention feature

**Claim.** Alerts rank first among retention loops.

**Evidence.**

- Airship, 63 million new application users, late 2016: opted-in users who received no messages had lower 90-day retention than users who opted out; weekly messages went with 2.5 to 5 times higher retention in retail [F]. Observational; vendor.
- Pushwoosh, more than 600 applications, 2024 to 2025: push click rate 2.1 to 2.8 percent in financial technology, under 1.1 percent in games [F]. Vendor; applications, not websites.
- PushPushGo (web push vendor, 2025 data, no sample size): 6 percent of unique visitors opt in; broadcast campaigns get 0.84 percent clicks, triggered ones 8.21 percent [F].
- Pricempire now offers unlimited price alerts free [F]. Alerts are table stakes in this niche.
- Nothing was found for Telegram or Discord alerts, and no controlled study of alerts in a price tracker.

**Assessment.** Triggered messages outperform broadcasts, and a user-set threshold is the most relevant trigger there is. The Airship data carries a warning: an alert that never fires does nothing, and in a quiet market most thresholds are not hit. "Strongest" is unproven, and four channels at launch is investment ahead of evidence.

**Verdict: plausible, unproven.** Grade C. Probability that alerts produce more return visits per account than any other loop: **35 to 55 percent**.

## 3. Inventory or portfolio tracking drives daily return visits and sign-ups

**Evidence.**

- Pricempire gives unlimited portfolios and an inventory manager away free, and its page claims both "10,000+ users" and "1,000,000+ active users" [F]. The numbers contradict each other and are marketing copy.
- CSMarketCap offers a portfolio manager; Trustpilot reviewers of Pricempire (50 reviews) praise its portfolio features [F].
- No source gave the share of visitors who connect an account, or their retention.
- [K] Research on investor attention (Sicherman and others, 2016, Vanguard logins) found investors log in less when markets fall.

**Assessment.** Every competitor has it, so lacking it would be a gap; that is not evidence of daily return. A portfolio that shows a loss most days (section 13) may repel. The share of public inventories is unknown and caps reach.

**Verdict: supports sign-ups, weak for daily return.** Grade C to D. Probability it is a top-two source of account creation: **55 to 75 percent**. Probability that tracked users return on four or more days a week: **15 to 30 percent**.

## 4. A browser extension produces a large base of daily returning users

**Evidence.**

| Extension | Users | Source |
|---|---|---|
| CSFloat Market Checker | about 1,000,000 | [P] |
| Steam Inventory Helper | about 1,000,000 | [P] |
| CS2 Trader | about 300,000 | [P] |
| BetterFloat | about 60,000 (October 2026) | Chrome Web Store [F] |

- BetterFloat is open source, supports more than 15 marketplaces, has a paid plan and applies affiliate codes at account creation [F].
- Chrome Web Store policy, enforced from 10 June 2025: an extension may not add affiliate links unless the programme is disclosed before installation, the user acts first and gets a direct benefit; violators may be removed [F].
- Valve's tournament rules now name "companies that interact with players' Valve game inventories" as unacceptable sponsors (section 11) [F].
- No ratio of extension users to site visits was found.

**Assessment.** The million-user extensions were early or belong to a marketplace. BetterFloat is the fair comparison for a latecomer, and it has 60,000 users. The plan's lever of 20,000 installs is one third of that with a narrower feature. Platform risk is double: Google's store policy and Valve's page changes.

**Verdict: weakens the size of the claim.** Grade C. Probability of 20,000 installs within twelve months of release: **8 to 20 percent**; of 5,000: **30 to 50 percent**.

## 5. A named, documented index gets cited by press and earns links

**Evidence.**

- October 2025: Bloomberg and Tom's Hardware credited Pricempire [P]. Many outlets repeated it [title only].
- **A second documented index exists.** CSMarketCap publishes a Composite CS2 Index (base 1,000 on 1 January 2021, at 1,153.4) and nine category indexes, with a written method: median sale prices from "20+" marketplaces including Buff163 and Youpin, monthly rebalancing, 2 percent weight caps, chain-linking [F]. It is absent from our competitor research.
- A 23 November 2026 article on steamdb.com (a third-party site, Steam Dashboard, not SteamDB) quotes Pricempire (5.19 billion dollars) and CSMarketCap (4.76 billion) side by side [F]. Journalists now have two sources, which disagree.
- It gives Pricempire's October 2025 record as 10.41 billion dollars; press at the time printed about 6 billion from the same source [P, F]. The series appears to have been restated.
- Referring domains (Semrush): pricempire.com 7,300, csfloat.com 5,520 [F].
- Base rates: Digitaloft, more than 500 agency campaigns, average 42 referring domains per campaign; 49 percent of journalists rarely or never answer cold pitches [F]. Reboot, 6,200 links from its 2024 campaigns: 48 percent followed [F]. BuzzStream, 150 practitioners: cost per link up to about 750 dollars [F]. None reports the share of campaigns that earn nothing; all are agencies reporting their own work.

**Assessment.** A named figure does get cited. What does not hold is that the slot is open: our index would be the third, using asks and listed supply where CSMarketCap uses sale prices and Chinese marketplaces. Agency averages come from full-time teams; a founder with one hour a week should expect a fraction. The disagreement between the incumbents and the restated history are an opening: neither offers a reconciliation of the figures or a strict revision policy.

**Verdict: supports the mechanism, weakens our odds.** Grade C. Probability of 5 citations by month 6: **8 to 18 percent**; 30 by month 12: **3 to 10 percent**; at least one citation in a recognised outlet within 18 months: **30 to 50 percent**.

## 6. Automated chart posts and community bots drive meaningful traffic

**Evidence.** No social referral share was obtainable for any comparable site, and nothing on engagement of automated market accounts. X requires an automated-account label and penalises repeated links and near-duplicate posts; a vendor page reports a 200-dollar monthly minimum for X's interface and 0.20 dollars per link post (OpenTweet, a seller of posting tools; not confirmed on X's pages) [F].

**Assessment.** There is no evidence for this assumption. The plan's own shares (social 6 falling to 3 percent, bots 4 falling to 3) are suitably modest. A daily templated post with the same link is the pattern X penalises, and it may now cost money.

**Verdict: unsupported.** Grade D. Probability that social and bots together bring 7 percent or more of visits at month 12: **10 to 25 percent**.

## 7. A weekly newsletter is worth building early

**Evidence.** Omeda, 1.95 billion sends across 72,885 deployments, January to June 2026: median click rate for consumer and enthusiast newsletters 2.86 percent (all media 1.16 percent) [F]. Vendor data from professional publishers. No figure was found for the share of visitors who subscribe; [K] forms without overlays typically convert under 2 percent.

**Assessment.** The 3 percent click target is about the enthusiast median: fair, not easy. The arithmetic limits the value: 5,000 subscribers at 2.86 percent is about 143 clicks an issue, roughly 600 visits a month, under 1 percent of the base forecast. Reaching 5,000 needs 2 to 3 percent of all unique visitors to subscribe with no overlay. The case for the newsletter is that it is generated from existing data, not traffic.

**Verdict: keep, lower the targets.** Grade B for click rate, D for list growth. Probability of 5,000 subscribers by month 12: **8 to 18 percent**; of a 3 percent click rate: **40 to 55 percent**.

## 8. Free-to-paid conversion of 1 to 3 percent at about 6 euro; professional tier at about 24 euro

**Evidence.**

- RevenueCat, about 75,000 subscription applications: median download-to-paid conversion at day 35 is 2.18 percent for freemium and 1.5 percent for low-priced products; twelve-month retention is 17 percent on monthly plans and 44 percent on yearly [F]. Applications, not websites; vendor data, very large.
- **Pricempire's "Trader" plan is now free**: unlimited alerts, favourites, portfolios, inventory manager and 1,000 interface calls a month. Its paid plans are only the data interface at 119.90 dollars (10,000 calls a month) and 239.90 dollars [F].
- No subscriber counts were found for any comparable site. Other consumer price points remain unverified [P].

**Assessment.** The general benchmark supports 1 to 3 percent of registered users; the niche evidence contradicts it. The market leader charges only for data. Our Plus tier sells 50 alerts and unlimited portfolios, which Pricempire gives away; what remains is full history, export and no advertising. Our Pro tier at 24 euro includes 5,000 commercial requests a day, far more than Pricempire's 120-dollar plan, so it is probably underpriced. Monthly-plan retention near 20 percent after a year means subscribers need constant replacement.

**Verdict: Plus weakened; Pro and data products strengthened.** Grade B for the benchmark, C for the niche. Probability that 1 to 3 percent of registered users pay for Plus as specified: **15 to 30 percent**; that a data tier at 24 euro or more finds 20 customers by 250,000 sessions: **35 to 55 percent**.

## 9. Blended advertising revenue of 2 to 5 dollars per thousand sessions after ad-block

**Evidence.**

- Nitro (the network in MON-4), 4.17 billion sessions on 806 domains, January to July 2026: "game tools and calculators" earn 52 percent more per session than the network average; United States traffic about 57 percent more [F]. No absolute average is published. Vendor recruiting publishers.
- eyeo 2026 report, using Blockthrough traffic measurement: ad-block rates of 33 percent in the United States, 31 in Germany, 34 in Poland, 33 in Russia, 29 in Brazil, 23 in Denmark; users skew young [F]. eyeo makes Adblock Plus.
- Country mix: Pricempire 41 percent United States; CSFloat 26 percent United States, 9 Germany, 8 Poland, 5 Turkey [F].

**Assessment.** No publisher-reported absolute figure was found, so the range is still unverified. The direction is mildly favourable: tool sites out-earn the network average and a 40 percent United States share is achievable. Against that, 25 to 40 percent ad-block is the all-ages national rate; plan a young, male, desktop audience at 40 percent or more. Blocking gambling and skin-site advertisers removes the buyers most interested in this audience.

**Verdict: neither confirmed nor contradicted.** Grade C. Probability of 2 to 5 dollars net at the Nitro stage: **45 to 60 percent**; at the AdSense stage: **25 to 40 percent** (1 to 2.50 more likely).

## 10. Marketplace partnerships are a major revenue line

**Evidence.**

- DMarket's programme terms: 20 percent of DMarket's fee, not of the sale; the user must register or log in within 7 days of the click; **users who joined more than 180 days earlier do not count**; paid only into a DMarket balance; 10-dollar minimum; unclaimed earnings expire after 365 days; DMarket may end the programme without notice [F].
- SteamAnalyst states it is funded by affiliate partnerships and names 14 partners, including Skinport, SkinBaron, CS.Money and DMarket, and also Clash.gg and DatDrop, which are [K] case-opening brands [F].
- BetterFloat applies affiliate codes when a user creates a new account [F].
- No disclosed earnings were found anywhere.

**Assessment.** The model assumes a 2 percent commission on the order for 3 percent of outbound clicks. The terms read pay on new accounts only, and visitors to a comparison site mostly hold accounts already, so most clicks earn nothing. A 20 percent share of a fee of 2 to 10 percent [K] is 0.4 to 2 percent of the trade. The base case of 3.84 dollars per thousand sessions is too high; the low case of 0.27 is closer for an open programme. Featured-placement fees remain pure estimate.

**Verdict: the line exists; the base case is overstated.** Grade A for terms, D for earnings; C overall. Probability that marketplace money is 25 percent or more of revenue at 250,000 sessions: **35 to 55 percent**; that affiliate revenue reaches the base case: **10 to 25 percent**.

## 11. Refusing gambling money does not make the business unviable

**Evidence.**

- Valve's tournament licence (December 2025, clause 2.4.e) bars sponsors that rely on Valve's game economies, naming case-opening sites **and skin trading sites**, key resellers and companies that interact with player inventories; all tiers had to comply by July 2026, and ESL's rulebook followed [F, Dot Esports].
- United Kingdom government evidence review (September 2025; 24 studies, 54 sites): skins gambling already meets the legal definition of gambling and the gap is enforcement; 45 percent of users are 18 to 24 [F].
- Incumbents take the money: Pricempire describes itself as comparing gambling sites [F]; SteamAnalyst's partners include case-opening brands [F]. No revenue share was found.

**Assessment.** With fixed costs of 25 to 60 euro a month the business cannot be made unviable in the narrow sense, and the enforcement direction supports the decision. Two cautions: the forgone share is unknown and probably large; and Valve's rule puts trading sites, our intended partners, in the same category as gambling.

**Verdict: supports.** Grade B for the trend, D for revenue share. Probability the business covers its costs without gambling money: **90 to 97 percent**; that the refusal costs less than half of potential revenue: **35 to 55 percent**.

## 12. Neutrality is valued by users

**Evidence.** Pricempire's 50 Trustpilot reviews complain about speed, bugs and stale availability; none mentions biased ranking; one objects to gambling links [F]. SteamAnalyst states that partners cannot pay for placement [F], which suggests the question is asked. Bloomberg cited Pricempire despite its gambling links [P]. Reddit threads could not be read.

**Assessment.** No evidence that neutrality drives user choice: users complain about speed and accuracy, and journalists did not require it. It may matter to regulators, academics and advertising networks, but "the main advantage" is not supported.

**Verdict: weak.** Grade D. Probability neutrality measurably affects user choice: **15 to 30 percent**; that it helps with press and partners: **40 to 60 percent**.

---

## 13. What the plan has not considered

1. **The market is contracting.** Pricempire valued the market at 5.19 billion dollars on 23 November 2026, 41 percent below a year earlier and half its October 2025 record; CSMarketCap's figure (4.76 billion) is below the October 2025 crash low, with every category index negative over 30 days [F]. The playbook's reference to "2026 record highs" describes March, not now.
2. **The player base is falling.** Counter-Strike 2 averaged 758,821 players in November 2026 (Steamcharts, as reported by steamdb.com): nine monthly declines in a row, the longest on record, 30 percent below February [F]. Other outlets report the same run [title only]. Peak players still exceed 1.3 million.
3. **Interest in price data has not fallen with it, so far.** Semrush estimates Pricempire rose from 589,000 to 759,000 visits between September and November 2026 [F]. Falling prices bring attention as well as exits.
4. **Valve is pulling activity back to Steam.** The trade-up change and the sponsor rule against trading sites point the same way; a Tampere University commentary calls the trade-up change a commercial move to return transactions to Steam [F]. This threatens third-party marketplaces, and so our affiliate line and extension.
5. **CSMarketCap** is missing from the competitor report.
6. **In our favour:** a shrinking single-game market strengthens the multi-game positioning (POS-6); an incumbent charges 120 to 240 dollars a month for data; tool sites earn above the network average.

---

## (a) Verdict table

| # | Assumption | Grade | Probability | Verdict |
|---|---|---|---|---|
| 1 | Retention, not search, produces most visits | B share, D cause | 20 to 40% | Change the metric; test |
| 2 | Alerts are the strongest retention feature | C | 35 to 55% | Test before building all channels |
| 3 | Inventory tracking drives daily returns and sign-ups | C to D | Sign-ups 55 to 75%; daily 15 to 30% | Keep for sign-ups; test return |
| 4 | Extension gives a large daily base | C | 8 to 20% for 20,000 installs | Change: defer, gate on demand |
| 5 | Named index earns citations and links | C | 30 to 50% for one citation in 18 months | Change targets and angle |
| 6 | Automated posts and bots drive traffic | D | 10 to 25% | Test cheaply; no X spend |
| 7 | Newsletter worth building early | B and D | 8 to 18% for 5,000 subscribers | Keep, lower targets |
| 8 | 1 to 3% pay about 6 euro; Pro at 24 euro | B and C | Plus 15 to 30%; data tier 35 to 55% | Change tiers; test price |
| 9 | Advertising 2 to 5 dollars per thousand sessions | C | 45 to 60% at Nitro stage | Keep range; plan on the low half |
| 10 | Marketplace money is a major line | C | 35 to 55%; base case 10 to 25% | Change the model; test |
| 11 | No gambling money is viable | B | 90 to 97% | Keep |
| 12 | Neutrality is valued by users | D | 15 to 30% | Test; stop calling it the main advantage |

## (b) Cheapest experiments for assumptions graded C or D

| # | Experiment | Measurement | Size or duration | Pass | Fail |
|---|---|---|---|---|---|
| 1 | Tag every own link; report returning users, not "direct" | Share of weekly visits from users seen in an earlier week | 8 weeks after phase 1 | 25% | Under 12% |
| 2 | Email-only alert form on item pages, shown to a random half | Sign-up rate; click rate on fired alerts; 30-day return, exposed against unexposed | 4,000 visitors per arm | 2% sign up, 15% click, return 20% higher | Under 0.7%, under 5%, or no difference |
| 3 | "Paste your profile URL" value page, no account | Completion; return within 7 days; share of public inventories | 2,000 hub visitors | 5% complete; 25% return | Under 2%; under 10% |
| 4 | "Get the extension" button leading to a waiting list | Sign-ups per item-page visitor and per account | 30 days, 3,000 visitors | 3% of visitors or 15% of accounts | Under 1% and under 5% |
| 5 | A note reconciling the published market figures, sent to 30 named reporters at the next market move | Citations and new referring domains in 30 days | One event | 1 citation or 5 domains | No replies |
| 6 | Daily chart post on Bluesky, Telegram and one Discord server | Tagged visits per post | 60 days | Median 20 | Under 5 |
| 7 | Inline sign-up box on index and movers pages | Sign-ups per unique visitor; click rate over 6 issues | 5,000 visitors | 1%; 2.5% clicks | Under 0.3%; under 1.2% |
| 8 | Pricing page with "Notify me" buttons before billing exists; two price pairs to random halves | Clicks on Plus and Pro per registered account | 500 accounts | 4% click Plus; 5 Pro enquiries | Under 1.5%; none |
| 9 | AdSense on one page type | Net revenue per thousand sessions; ad-block share | 30 days, 20,000 sessions | 2 dollars | Under 1 dollar |
| 10 | Log outbound clicks; join two open programmes; ask three marketplaces for written terms | Click rate; share credited as new users; revenue per thousand sessions | 60 days, 2,000 clicks | 5% and 1 dollar | Under 2% or under 0.25 dollars |
| 12 | Neutrality line beside the sign-up prompt for a random half; one-question survey | Sign-up difference; share naming independence | 4,000 per arm; 200 answers | 15% relative lift or 20% of answers | No lift and under 5% |

## (c) Recommended changes to the plan and the build order

1. **Hedge the single-game bet (section 13).** Track monthly average players and both published market values. Bring one non-Counter-Strike economy forward from phase 4 to directly after phase 1.
2. **Run experiments 2, 3 and 7 on phase 1 pages before phase 2** and build the loop that passes first. Ship alerts by email only; add other channels only if the email test passes (section 2).
3. **Redesign the tiers (section 8).** Stop gating alert and portfolio counts. Sell Plus on history, export and no advertising, or drop it. Raise the commercial data price toward the incumbent's and bring the data tier forward: it is the only paid product with a proven price in this niche.
4. **Rewrite the affiliate model on new-user attribution (section 10).** Use the low case as the base until two months of click logs exist; get written terms before counting featured-placement income.
5. **Plan on the low half of the revenue model** (between the low case of 3 to 5 dollars and the base case of 14 to 19 per thousand sessions) until experiments 8 to 10 report. This is judgement.
6. **Move the extension out of the "three levers" and behind a demand test (section 4).** No affiliate-tagged links in it.
7. **Reposition the index against two incumbents (section 5).** Lead with a fixed revision policy and a public reconciliation of the differing figures. Cut citation targets to 1 by month 6 and 5 by month 12.
8. **Replace "direct share" with returning-user measures (section 1).**
9. **Keep the newsletter, automated, with a target of 1,500 to 2,500 subscribers at month 12 (section 7).**
10. **Post automatically only where it is free (section 6);** confirm X's fees on its own pages first.
11. **Keep POS-5 (section 11);** stop calling neutrality the main advantage until experiment 12 reports (section 12).

---

## Sources

Fetched (content read in this session; several were stored copies a few days old):

1. https://www.semrush.com/website/pricempire.com/overview/
2. https://www.semrush.com/website/csfloat.com/overview
3. https://searchengineland.com/60-direct-traffic-actually-seo-195415
4. https://steamdb.com/en/cs2/cs2-skin-market-below-crash-bottom (Steam Dashboard; not SteamDB)
5. https://steamdb.com/en/cs2/cs2-november-2026-lowest-average
6. https://gamertweak.com/one-year-after-valves-trade-up-update-where-the-cs2-skin-market-stands-now/
7. https://www.pushwoosh.com/blog/push-notification-benchmarks.md
8. https://pushpushgo.com/blog/31-stats-about-web-push
9. https://www.airship.com/newsroom/urban-airships-mobile-app-retention-study-for-key-industry-verticals/
10. https://chromewebstore.google.com/detail/betterfloat/bphfhlfhnohppnleaehnlfigkkccpglk
11. https://developer.chrome.com/blog/cws-policy-update-affiliate-ads-2025
12. https://www.buzzstream.com/blog/state-of-digital-pr-2025/
13. https://www.rebootonline.com/digital-pr-statistics
14. https://digitaloft.co.uk/insights/digital-pr-link-building-statistics
15. https://www.revenuecat.com/state-of-subscription-apps-2025
16. https://eyeo.com/wp-content/uploads/2026/05/eyeo_2026-ad-blocking-report.pdf
17. https://ppc.land/browser-games-generate-9-7-of-nitro-network-earnings-on-4-1-of-sessions/
18. https://www.omeda.com/blog/newsletter-benchmarks-media/
19. https://pricempire.com/subscribe
20. https://dmarket.com/terms-of-use/affiliate-program
21. https://www.steamanalyst.com/affiliate-disclosure
22. https://dotesports.com/counter-strike/guides/cs2-skin-sponsorship-ban
23. https://www.gov.uk/government/publications/a-rapid-evidence-review-of-skins-gambling/a-rapid-evidence-review-of-skins-gambling (first 100,000 characters)
24. https://streamscharts.com/news/why-cs2-and-betting-brands-are-so-deeply-linked
25. https://fi.trustpilot.com/review/pricempire.com
26. https://csmarketcap.com/indexes
27. https://blogs.tuni.fi/playlab/game-related-media/how-valve-is-trying-to-re-shape-the-counter-strike-skin-ecosystem/
28. https://opentweet.io/x-automation-rules

Attempted, not read: https://nl.semrush.com/website/csgoskins.gg/overview (failed).

Seen only as search result titles (not opened; no snippets were returned):

- https://www.strafe.com/news/read/cs2-average-player-count-hits-two-year-low-is-the-game-slowly-dying/
- https://pley.gg/cs2/cs2-heads-for-a-ninth-straight-monthly-player-drop-as-the-major-begins/
- https://www.talkesport.com/news/cs2/cs2-player-count-decline-2026/
- https://windowsreport.com/cs2-skin-market-record-high/
- https://www.gamesradar.com/games/valve-cant-stop-winning-new-steam-update-revamps-community-market-with-bigger-better-listings-and-more-much-to-counter-strike-2-fans-delight/
- https://chromewebstore.google.com/detail/skinbid-x-pricempire/hdejnkcnfhbcmfabbplkejhiefabggfl
- https://developer.chrome.com/docs/webstore/program-policies/affiliate-ads-faq
- https://help.x.com/en/rules-and-policies/x-automation
- https://www.playwire.com/2026-state-of-publisher-ad-revenue-report
- https://www.buzzstream.com/blog/digital-pr-statistics/
- https://www.emarketer.com/insights/ad-blocking/
- https://dmarket.com/affiliate-program

From earlier research reports 05 and 06 (marked [P]): Bloomberg and Tom's Hardware citations of October 2025; Chrome Web Store counts for CSFloat Market Checker, Steam Inventory Helper and CS2 Trader.

Background knowledge, not checked in this session (marked [K]): the investor-attention study; marketplace fee ranges; newsletter form conversion; the nature of Clash.gg and DatDrop.
