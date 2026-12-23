# GRO-008 Telegram channel, addition: a bot that answers prices

- Pull request: none, handed over as a commit because GitHub Actions is off
- Finished: 2026-12-23
- Provides: feature:TelegramPriceBot
- Deviations from the task: not in the backlog; the owner asked on 2026-12-23 for traffic from places that already have people. The bot that posts in our channel also answers `/price item` in groups and private chats, and gives a list of prices while a person types behind its name in any chat. It uses the token of the channel; the secret of the webhook is made from it. On whenever that token is entered (`Distribution:TelegramBot:Enabled`).
- Verified facts: `setWebhook` takes a `secret_token` that comes back in the header X-Telegram-Bot-Api-Secret-Token, and an answer to an update may itself be a call of the Bot API (Telegram Bot API, 2026-12-23)
- Follow-up needed: the owner switches on inline mode once with `/setinline` at @BotFather
