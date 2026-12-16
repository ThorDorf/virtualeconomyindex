# Owner guide: what you do, and when to start agents

This is the only page you need to follow. It goes in stages. Each stage says what **you** do (in the simply.com control panel, GitHub, or a chat with Claude) and when to **start agents**. You never need a server, SSH, Docker or a command line.

**How it works in one paragraph.** Everything runs on your simply.com Standard Suite. Agents write the code in GitHub. Every time a pull request is merged into `main`, GitHub publishes the site to simply.com by FTP, exactly like "Publish" in Visual Studio, only automatic. Shared hosting cannot keep a program running in the background, so simply.com's cron opens one secret web address every 5 minutes, and the site does a short piece of background work each time (fetching prices, the daily index, the sitemap). That means prices are 5 to 15 minutes fresh, not live to the second, which is fine for this site. If that ever becomes too slow, the upgrade is a small separate server, and only then.

The CS Arbitrage application lives in the same suite, on its own subdomain, with its own guide: `arbitrage/docs/00-owner-guide.md`. Both guides use the same passwords step (stage 1).

Details for each owner step are in `docs/tasks/OWN-owner-actions.md`.

## Stage 0. Merge the plans (5 minutes)

- [ ] Merge the site planning pull request (PR 4, "Plan hosting on simply.com with FTP publish") in GitHub. Until it is on `main`, agents work from the old server plan.

## Stage 1. Prepare simply.com and GitHub (about 30 minutes)

You can do this before or while the first agents work; the first publish (stage 2) waits for it.

- [ ] **OWN-004** In the simply.com control panel: check the suite says **ASP** (if it says PHP, ask support to switch it first), switch on HTTPS (Let's Encrypt) for `virtualeconomyindex.com` and `www`, and change the FTP password and the MySQL password. Note the FTP host, FTP user, MySQL user and the new passwords in your password manager. 15 minutes.
- [ ] **OWN-036** In GitHub (repository, Settings, Secrets and variables, Actions), add six secrets: `FTP_HOST`, `FTP_USER`, `FTP_PASSWORD`, `DATABASE_USER`, `DATABASE_PASSWORD`, and `OWNER_KEY` (a long password you make up, letters and digits only). 10 minutes.

### ▶ Start agents now: the foundation (right after stage 0, you do not need to wait for stage 1)

Paste this into the project chat with Claude:

> In the virtualeconomyindex repository, act as orchestrator following docs/12-agent-runbook.md section 4. Phase 0. First run the critical path one task at a time with the senior model: FND-001, FND-005, FND-009, FND-012, FND-006, FND-014, FND-016, then OPS-001, OPS-010, OPS-021. In parallel, run batches of up to 8 other ready phase 0 tasks. Merge each pull request when its checks are green. Stop and tell me when OPS-022 needs me.

What happens: about 1 to 2 days of agent work. You do not need to watch. Claude reports which tasks merged.

## Stage 2. First publish (10 minutes, when Claude says "OPS-022 needs you")

- [ ] Make sure stage 1 is done.
- [ ] Claude runs the first publish. Then open `https://virtualeconomyindex.com/owner/hosting-probe?key=<your OWNER_KEY>` in your browser and paste what it shows into the OPS-022 pull request (it contains no passwords). This checks the hosting can do what the plan needs.
- [ ] Check that `https://virtualeconomyindex.com` shows a placeholder page.

### ▶ Start agents now: everything else in phase 0

Paste into the project chat:

> Continue as orchestrator for phase 0 of virtualeconomyindex (docs/12-agent-runbook.md section 4). Run batches of up to 8 ready tasks until phase 0 is done. Tell me after each batch, and tell me when an owner step is ready.

## Stage 3. When the site is live (week 1, about 1 hour in total)

- [ ] **OWN-005** simply.com control panel, Cron jobs (URL): add `https://virtualeconomyindex.com/jobs/run?key=<your OWNER_KEY>` every 5 minutes. Open it once in your browser: you should see a few lines of text. 5 minutes.
- [ ] **OWN-014** Google Search Console: add the domain, put the TXT record it shows into the simply.com DNS panel, press Verify. Submit `/sitemap.xml` when Claude says it exists. 15 minutes.
- [ ] **OWN-012** Send the permission email (template 7.1 in `docs/08-data-sources-and-compliance.md`) to Skinport and White.market from your simply.com mailbox. 30 minutes. Launch does not wait for replies.

Phase 0 is done when Claude says so (about 2 weeks): item pages, the Steam fee calculator and price archiving are live.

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
2. Whether the Steam Community Market crawl stays on (grey area, DATA-4; it has a switch).
3. Prices and the split between Free, Plus and Pro (MON-1, MON-2) before phase 3.
