# 00. Owner guide

This is the only document the owner needs to follow. It lists, in order, everything you do yourself, and marks with **▶ Start agents** the moments to hand work packages to agents. Everything else in this folder is for the agents.

Everything runs on your simply.com Standard Suite. There is no other server to buy or manage.

## How it works, in one paragraph

The arbitrage application is a website on `arbitrage.virtualeconomyindex.com`, published by FTP like the main site, but by a button in GitHub instead of from Visual Studio. A website on shared hosting only runs while someone opens a page, so the trading loop is driven by simply.com's scheduler: every few minutes it opens a secret address on the subdomain, the application does about 50 seconds of work (read a few prices, check orders, place or adjust orders) and stops, and the next call carries on. Its database is an empty MySQL database on the same plan.

## How to hand a work package to an agent

1. Start a new Claude Code session on the repository `ThorDorf/virtualeconomyindex`.
2. Pick the model by the package's complexity in [10-work-packages.md](10-work-packages.md): **Low** or **Medium** can use a fast, inexpensive model. **High** packages move money or touch the Steam account: use the strongest model, and read the pull request before merging.
3. Paste this, with the package id filled in:

   > Read `arbitrage/docs/README.md`, then implement work package **<id>** from `arbitrage/docs/10-work-packages.md` exactly as written. Follow the rules in the README. Open a pull request titled as the package says. Do not start any other package. If anything is unclear or contradicts another document, stop and ask.

4. When the pull request's checks are green and its description ticks every acceptance criterion, merge it. Then start the next package.

Packages in one lane run one after another (each waits for the previous merge). Two lanes can run at the same time with two agents.

## Stage 1. Preparation, before any agent starts (about 1 hour)

**1.1 Make the leaked legacy passwords useless.** The old repository contains passwords and a Steam session in its history. Do the checklist "Step 0" in [07-security-and-secrets.md](07-security-and-secrets.md). The old site keeps working; it only needs the new passwords.

**1.2 Create the subdomain.** simply.com Control Panel → Website → Subdomains → add `arbitrage`. Write down the folder name it creates. (If you want another name than `arbitrage`, choose it now; it is decision O3.)

**1.3 Create the empty database.** Control Panel → MySQL → create a new database. Write down the server name, database name, user name and password. Build this line from them, it is the "connection string":

```
Server=<server name>;Port=3306;Database=<database name>;User ID=<user name>;Password=<password>;SslMode=Required;
```

**1.4 Find the FTP details.** Control Panel → FTP: host name, user name, password. You already use these for publishing.

**1.5 Make two random keys.** Use a password manager to generate two random strings of 40 letters and digits (no symbols). One is the **tick key** (it protects the scheduler address), the other is the **setup code** (used once, to create your login).

**1.6 Put the seven values into GitHub.** On github.com, open the repository → Settings → Secrets and variables → Actions → **New repository secret**, once for each:

| Name | Value |
|---|---|
| `ARBITRAGE_FTP_HOST` | FTP host from 1.4 |
| `ARBITRAGE_FTP_USER` | FTP user from 1.4 |
| `ARBITRAGE_FTP_PASSWORD` | FTP password from 1.4 |
| `ARBITRAGE_FTP_FOLDER` | the subdomain folder from 1.2 |
| `ARBITRAGE_DATABASE_CONNECTION_STRING` | the line from 1.3 |
| `ARBITRAGE_TICK_KEY` | tick key from 1.5 |
| `ARBITRAGE_SETUP_CODE` | setup code from 1.5 |

GitHub never shows these values again, and agents never see them.

## Stage 2. Foundation

**▶ Start agents.** One lane: **A1 → A2 → A3 → A4 → A5**, then **I1**.

Nothing for you to do until I1 is merged, apart from merging.

## Stage 3. First deployment (10 minutes)

**3.1** On github.com: Actions → **Arbitrage deploy** → Run workflow. Wait for the green tick (a few minutes).

**3.2** Open `https://arbitrage.virtualeconomyindex.com`. You should see a plain "hello" page. Check that the main site still works.

**3.3** Open `https://arbitrage.virtualeconomyindex.com/internal/diagnostics?key=<tick key>`. Copy the text it shows into the project chat. Claude records the results (checks V19, V21 and V22) and tells you if anything blocks the plan.

If the deployment fails or the page does not load, paste the error into the project chat and stop here.

## Stage 4. Core logic (the longest stage, no action from you)

**▶ Start agents.** Two lanes at the same time:

- Lane 1: **B1 → B2 → B3 → B4 → B5 → B6 → B7 → B8**, then **D1 → D2 → D6 → D7 → D8**.
- Lane 2: **C1 → C2**, wait until B8 is merged, then **C3 → C4 → C5 → C6**, then **H1 → H2 → H3 → H4 → H5 → H6**.

(H6 also needs D4 from stage 5. If lane 2 reaches H6 first, let it wait.)

## Stage 5. Account checks and Steam login (about 1 hour, with Claude)

**5.1** Create a CSFloat API key: csfloat.com → your profile → Developer tab. Keep it in your password manager. You enter it in the application at stage 6, never in GitHub or a chat.

**5.2** In the project chat, ask: "Run the remaining checks V7 and V8 with my browser." Be logged in to Steam and CSFloat in that browser. Claude does the checks and records them.

**5.3** Decide O6 in [01-scope-and-decisions.md](01-scope-and-decisions.md): the application needs your Steam Guard secrets. Copying them from your current authenticator causes no trading hold; moving the authenticator causes a 2-day hold; removing it causes 15 days. Ask Claude for help with whichever you choose.

**▶ Start agents.** One lane: **D3 → D4 → D5 → D9**.

## Stage 6. Switch on in watch-only mode (about 30 minutes)

**▶ Start agents.** When stage 4 and stage 5 lanes are done: one lane **E1 → E2 → I2**.

Then:

**6.1 Deploy** (Actions → Arbitrage deploy → Run workflow).

**6.2 Create your login.** Open `https://arbitrage.virtualeconomyindex.com/Setup`. It creates the database tables, then asks for the setup code, a user name and a password, and shows a QR code. Scan it with your authenticator app (the same kind of app as for other two-factor logins). From now on you log in with password plus the 6-digit code. The setup page then switches itself off.

**6.3 Enter credentials.** In the application: Credentials page. Enter the CSFloat API key, and the Steam details agreed in stage 5. Optionally create a mailbox at simply.com for alerts and enter its details on the same page.

**6.4 Start the scheduler.** simply.com Control Panel → Website → Cronjobs → add the address `https://arbitrage.virtualeconomyindex.com/internal/tick?key=<tick key>` with the shortest interval offered (5 minutes or less is good). Write the interval into the project chat (check V20).

**6.5 Add an uptime monitor.** Create a free account at an uptime monitoring service and add `https://arbitrage.virtualeconomyindex.com/health`, checked every 5 minutes, alerting your e-mail. It tells you if the scheduler or the application stops.

**6.6 Check after one hour.** The Overview page shows recent prices and balances, and the mode is **Observe**. In this mode the application only reads; it cannot place or change anything.

## Stage 7. Bookkeeping (agents), then 3 days of watching

**▶ Start agents.** One lane: **F1 → F2 → F3 → F4 → F5 → F6 → F7 → F8**.

When F8 is merged:

**7.1 Deploy.** If the Overview page says "database update needed", press **Apply database update**. (Do this after every deployment that asks for it.)

**7.2** On the Inventory page, press **Seed inventory**. It records the cases you hold on Steam.

**7.3** Watch for 3 days. Once a day, open the Overview and Reconciliation pages. There must be no red (Critical) items. Yellow and grey items caused by the old system's trades are expected while it still runs. Paste anything unclear into the project chat.

## Stage 8. Dry run (agents), then 7 days of watching

**▶ Start agents.** One lane: **G0 → G2 → G1 → G3 → G4 → G5**.

When G5 is merged:

**8.1 Deploy.**

**8.2** On the Cases page, give the trading cases their roles (the brief's current allocation: Fracture outbound; Hydra, Gamma, eSports 2014 Summer, Shadow, eSports 2013 Winter, Breakout inbound) and set each target to the number you hold.

**8.3** Decide O5: who sends the Steam trade when a case sells on CSFloat. Recommended for now: you, with the CSFloat extension or app, when the application e-mails you.

**8.4** On the Settings page, set the mode to **DryRun**. The application now plans orders and records them, but still sends nothing.

**8.5** After 7 days, ask in the project chat: "Review the dry-run report." Claude compares what the application would have done with what the markets did.

## Stage 9. Live with small limits, and switching off the old system

**▶ Start agents.** **I3** (the go-live checklist).

Then follow that checklist. In short:

1. In the old application, switch trading off on its Settings page, and remove its scheduled call at simply.com.
2. Cancel the old system's open Steam buy orders and CSFloat listings by hand.
3. In the new application: Inventory page → **Resynchronize inventory**; check the numbers against Steam.
4. Settings → mode **Live**. The default limits are a few dollars per order.
5. Watch daily for 14 days. Raise limits a step at a time only when the Reconciliation page stays clean.
6. Then take the old site offline and archive the old repository.

## Monthly, once live

- Export the arbitrage database from the Control Panel's database tool and keep the file offline.
- The first time only: download the folder `App_Data/keys` from the subdomain folder by FTP and keep it offline, separate from the database exports. Without it the stored credentials cannot be read after a disaster and must be entered again.
