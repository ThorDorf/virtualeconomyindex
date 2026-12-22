# Publish settings

Files that turn the output of `dotnet publish` into what the simply.com suite runs (decisions HOST-1, HOST-4 and HOST-5; `docs/06-architecture.md` sections 9.2 to 9.5). The publish workflow `.github/workflows/deploy.yml` uses them on every merge to `main`.

| File | Purpose |
|---|---|
| `production.environment` | Values that are not secret, one `NAME=value` per line. Each line becomes an environment variable in `web.config`; `DATABASE_HOST` and `DATABASE_NAME` also build the connection string. Secrets never go in this file. |
| `complete_web_config.py` | Completes the published `web.config`: `hostingModel="inprocess"`, the `www` to apex redirect with status 301, and the environment variables (`ConnectionStrings__VirtualEconomyIndex`, `Owner__Key`, every line of `production.environment`, every GitHub secret whose name contains `__` except names starting with `ARBITRAGE_`). Prints names, never values. |
| `app_offline.htm` | On the server while files are swapped: IIS stops the application while it is present and shows this page. |
| `deploy_swap.py` | Writes the FTP renames that move the new files from `App_Data/deploy-incoming/` into place and keep the replaced ones in `App_Data/deploy-previous/`, and the renames that put them back after a failed health check. |
| `lftp_session.sh` | Runs such command files in the site folder over FTP with TLS. |
| `health_check.py` | Waits until `/health` answers 200; gives up early when the application does not start. |

## Running the script

```
DATABASE_USER=... DATABASE_PASSWORD=... OWNER_KEY=... ALL_SECRETS='{}' \
  python3 infrastructure/publish/complete_web_config.py publish/web.config
```

`ALL_SECRETS` is a JSON object of secret names and values (the workflow passes `toJSON(secrets)`); add any `NAME__WITH__DOUBLE__UNDERSCORES` key there. The script exits 1 and names any missing variable. Tests: `python3 -m unittest infrastructure/tests/test_complete_web_config.py`.

## Publishing by hand from Visual Studio (when GitHub Actions is down)

1. In the simply.com control panel, look up the FTP (or Web Deploy) login details of the suite.
2. In Visual Studio, right-click `VirtualEconomyIndex.Web`, choose Publish, and create an FTP or Web Deploy profile with those details and the site folder of `virtualeconomyindex.com`.
3. In the profile settings choose Configuration `Release`, Deployment Mode "Self-contained" and Target Runtime `win-x86`.
4. Complete `web.config` with the environment variables and the redirect rule, either way:
   - publish to a local folder first, run the script above on its `web.config`, then upload the folder by FTP; or
   - publish directly, then edit `web.config` on the suite and add the variables by hand.
5. Never delete or overwrite `App_Data/` or the arbitrage subdomain folder on the suite.
6. Open `https://virtualeconomyindex.com/health` and check that it answers.

Never commit a `web.config` with secrets in it.
