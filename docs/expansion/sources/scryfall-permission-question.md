# Scryfall permission question (second-vertical pilot)

Task: EXP-041, 2026-12-18. Sent by the owner in OWN-035, from `partnerships@virtualeconomyindex.com` (`docs/08-data-sources-and-compliance.md` section 7). The record `docs/expansion/sources/scryfall.md` marked points 1, 2, 6 and 7 of `docs/08` section 4.1 "not answered", so the message asks those four and nothing else (attribution needs no question: Scryfall asks for no wording, record point 9). It is template 7.2 of `docs/08` section 7, adapted as section 4.1 says: daily bulk file only, attribution and a link on every page, pages free, and "if the answer is no, we will not use it".

Where to send it: Scryfall's pages give no email address. Its privacy page links to a contact form labelled "Send Scryfall a question" (`https://scryfall.com/docs/privacy`, read 2026-12-18 through a stored copy). Use that form, and keep the reply.

| Question | Point of `docs/08` section 4.1 | Record section |
|---|---|---|
| 1 | 1. Display on a site that will carry advertising | Point 1 |
| 2 | 2. What counts as a paywall | Point 2 |
| 3 | 6. Prices that come from TCGplayer and Cardmarket | Point 6 |
| 4 | 7. Permanent history and our own indexes | Point 7 |

Text in square brackets is filled in by the owner.

---

> Subject: Using Scryfall's daily bulk prices on virtualeconomyindex.com
>
> Hello,
>
> I run virtualeconomyindex.com, an independent index of virtual item prices across games. I would like to add a small pilot of 300 to 500 Magic: The Gathering card pages using Scryfall's daily bulk data, and I want to ask before I show anything.
>
> Planned use: the daily `default_cards` bulk file only, never the search or card endpoints. We read `https://api.scryfall.com/bulk-data` at most once every 3 hours and download the file only when it has changed, from one server, with the User-Agent "VirtualEconomyIndexBot/1.0" and a contact address. We read only the United States dollar price, not the euro price, images or other fields beyond card identification.
>
> Every page that shows a price credits Scryfall and links to scryfall.com, and shows the date of the price. The pages are free to everyone, with no account needed. Each page adds our own price history and calculations; it never only restates your price.
>
> My questions:
> 1. The site does not show advertising today, but will in future, as will these card pages. Is it acceptable to show prices from your bulk data on pages of a site that carries advertising?
> 2. The site will also have a paid tier for our own features, such as price alerts, longer history and data exports. Card pages and every price on them stay free. Would it count as paywalling Scryfall data if paid features covered card pages, for example an alert on a card's price, history older than 90 days, or an export of our own history for a card? If so, we will keep card pages out of every paid feature.
> 3. Your dollar prices are TCGplayer's market price. Does your permission to use bulk prices cover showing them on our pages, or do you ask that we obtain permission from TCGplayer as well?
> 4. We would keep the daily dollar price from each file as a permanent history, show that history on the card pages, and use it to compute our own statistics and indexes. We would never pass on your files or a copy of the raw prices. Is that acceptable?
>
> If the answer is no, we will not use the data. Thank you for maintaining Scryfall.
>
> [Owner name], virtualeconomyindex.com, Denmark
> [contact]
