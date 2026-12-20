# Owner guide: what you do, and when to start agents

This is the only page you need to follow. It goes in stages. Each stage says what **you** do (in the simply.com control panel, GitHub, or a chat with Claude) and when to **start agents**. You never need a server, SSH, Docker or a command line.

**How it works in one paragraph.** Everything runs on your simply.com Standard Suite. Agents write the code in GitHub. Every time a pull request is merged into `main`, GitHub publishes the site to simply.com by FTP, exactly like "Publish" in Visual Studio, only automatic. Shared hosting cannot keep a program running in the background, so simply.com's cron opens one secret web address every 5 minutes, and the site does a short piece of background work each time (fetching prices, the daily index, the sitemap). That means prices are 5 to 15 minutes fresh, not live to the second, which is fine for this site. If that ever becomes too slow, the upgrade is a small separate server, and only then.

The CS Arbitrage application lives in the same suite, on its own subdomain, with its own guide: `arbitrage/docs/00-owner-guide.md`. Both guides use the same passwords step (stage 1).

Details for each owner step are in `docs/tasks/OWN-owner-actions.md`.

## Where things stand (2026-12-20)

Stages 0 to 3 are done: the plans are merged, simply.com and the GitHub secrets are ready (OWN-004, OWN-036), the site publishes on every merge, the URL cron calls `/jobs/run` every 5 minutes (OWN-005), Search Console is verified (OWN-014) and the marketplaces have approved the use of their data (OWN-012). The hosting probe of the first publish is no longer an owner step; its results are in `docs/tasks/done/OPS-022.md`. An orchestrator thread is running phases 0 and 1 together (`docs/12-agent-runbook.md` section 4).

## Your next steps (in this order)

- [ ] If a `deploy` run in GitHub Actions shows "action required", open it and send Claude a screenshot of the yellow banner, or switch off "require approval" in Settings, Actions, General. A held run publishes nothing.
- [ ] Send Claude the operator facts: full name, legal name and form, postal address, registration number, contact email for the site, a two-sentence biography, and the response time in working days for removal requests. They replace "TO BE SUPPLIED BY THE OWNER" in the footer, the legal pages, About and the author page.
- [ ] Change the password of the contact@ mailbox if it has not been changed since the December 2026 leak.
- [ ] Read the simply.com backup policy for the MySQL database (how often, how long kept, how to restore) and tell Claude (HOST-6).
- [ ] **OWN-014 step 2** Submit `https://virtualeconomyindex.com/sitemap.xml` in Search Console when Claude says the first indexable pages are live.
- [ ] This week: **OWN-017** register the business on virk.dk, **OWN-018** book the legal review, **OWN-037** create the Battle.net developer client.
- [ ] When phase 2 starts: **OWN-023** the email provider (Resend) and **OWN-024** the Steam Web API key.

## Stage 4. Phase 1 (weeks 2 to 6)

### ▶ Start agents now: phase 1

> Act as orchestrator for phase 1 of virtualeconomyindex (docs/12-agent-runbook.md section 4). Run batches of up to 8 ready tasks until phase 1 is done. Tell me after each batch and when an owner step is ready.

- [ ] **OWN-035** One email to Scryfall about the trading card pilot. 20 minutes.
- [ ] **OWN-021** Every week, 10 minutes: open `https://virtualeconomyindex.com/owner/status/`, type your `OWNER_KEY` once (it remembers you), and look at Search Console. Tell Claude in the chat what looks wrong.
- [ ] **OWN-019** (optional) One month of a keyword tool, about 140 dollars, for real search volumes.

## Stage 5 and later. One phase at a time

Start each phase the same way: paste the phase 1 prompt with the next phase number. Claude tells you when an owner step below becomes needed; do it then, not before.

| Phase | Your step | Time | Cost |
|---|---|---|---|
| 2 | CSFloat key (OWN-009), DMarket key pair (OWN-010): each becomes a GitHub secret | 15 minutes | Free |
| 2 | Resend for sign-in and alert email (OWN-023) | 20 minutes | Free tier |
| 2 | Steam Web API key (OWN-024) | 5 minutes | Free |
| 2 | Telegram bot (OWN-011), Discord application (OWN-026), social accounts (OWN-013) | 35 minutes | Free (verify X) |
| 3 | Business registration (OWN-017), legal review (OWN-018) | A few hours | Accountant and lawyer fees |
| 3 | Payment provider (OWN-022), consent message (OWN-030), AdSense (OWN-029), affiliate programmes (OWN-020) | About 2 hours | Fees per sale only |
| 3 | Google sign-in (OWN-025), extension store accounts (OWN-028) | 35 minutes | About 5 dollars once |
| 4 and 5 | Permission messages for new economies (OWN-032, OWN-034) | 1 hour each | Free |

Every key you get later goes to the same GitHub secrets page, with the name the step gives. It reaches the site at the next publish.

## If something breaks

| You see | Do this |
|---|---|
| GitHub emails you that a publish failed | Tell Claude in the chat. The fix is usually to revert the last merge (Claude does it). |
| The site shows "Updating, back in a minute" for more than 5 minutes | Tell Claude; a publish stopped half way. |
| `/owner/status` says the last scheduled call is old | Check the cron job in the simply.com control panel (stage 3). |
| You need to publish without GitHub | Visual Studio, Publish, self-contained, Target Runtime `win-x86`, as `infrastructure/publish/README.md` describes. |

## Running cost

| Phase | Monthly cost |
|---|---|
| 0 to 2 | Only the simply.com suite you already pay for |
| 3 | The same, plus payment fees per sale |

## Decisions still open for you

1. Confirm the setup in `docs/01-decisions.md` section 0 and section 3 (simply.com only, FTP publish, background work every 5 minutes).
2. The Steam Community Market connector has a kill switch (DATA-4); history is backfilled from every public source (DATA-10).
3. Prices and the split between Free, Plus and Pro (MON-1, MON-2) before phase 3.
