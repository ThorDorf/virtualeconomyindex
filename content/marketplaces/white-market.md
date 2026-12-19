---
title: "White.market: fees, prices and review"  # H1 of the page, 30 to 60 characters
working-title: ""  # optional: full title of specification section 9.3 when title is shortened
slug: "white-market"  # lowercase, hyphenated, equals the file name, never changes after publication
description: "White.market is a marketplace for Counter-Strike 2 items. This page sets out its fees, how its prices compare and where the figures come from."  # 120 to 155 characters
type: marketplace  # content type of this template
status: draft  # draft until the review pass (CNT-066) sets published
game: cs2  # cs2 or all
author: editorial-team  # slug of a file in content/authors/
reviewer: ""  # slug of a file in content/authors/, differs from author for machine-drafted text; filled by the review pass
reviewed: ""  # YYYY-MM-DD of the review pass; required before status published
published: 2026-12-18  # YYYY-MM-DD of first publication
updated: 2026-12-18  # YYYY-MM-DD, changes only on a material change
machine-assisted: true  # true for machine-drafted text, otherwise false
marketplace: white-market  # slug matching the database
related-tools: []  # optional list of tool slugs, unknown slug fails the build
related-items: []  # optional list of item slugs, unknown slug fails the build
related-terms: []  # optional list of glossary slugs, unknown slug fails the build
disclosure: none  # affiliate when the text contains a marketplace-link short code, otherwise none
---

White.market is a marketplace where people buy and sell Counter-Strike 2 items from each other. This page describes how it works, what it charges, and how the prices it shows compare with those on the other marketplaces that the index tracks.

## What it is

White.market is a peer-to-peer marketplace with an order book. Sellers list items at their own asking prices, and buyers can either buy a listing or place a limit order at a price they choose. The operating company is white.market Limited, as named on the marketplace's home page. Its country and founding year are not stated there. [[VERIFY: operator country and founded]]

Sources: white.market home page, read 17 December 2026 (https://white.market/).

The site reads the public price export that White.market publishes and does not hold any items, money or accounts on White.market's behalf. Every price on this page is the lowest current ask that White.market shows for an item, with the time it was observed.

## Fees

White.market charges sellers a commission on each sale. The current rates are shown here from the site's own fee data:

- Seller fee: {{fee:white-market:seller}}
- Buyer fee: {{fee:white-market:buyer}}
- Deposit fee: {{fee:white-market:deposit}}
- Withdrawal fee: {{fee:white-market:withdrawal}}

The fees were last checked on {{fee-checked:white-market}}. A fee we have not confirmed on the marketplace's own fee page is shown as "fee not confirmed". The site does not add its own charge to any of these fees.

A seller receives the sale price minus the seller fee. A buyer pays the listed price plus any buyer fee. The profit calculator shows the amount a seller would receive for a given price, with the fee shown beside each figure.

## Payment and cash-out

White.market's home page lists bank card and cryptocurrency (USDT, BTC, ETH and WBT) as ways to add funds, and skins as a way to deposit items. It lists bank card, national currencies and the same cryptocurrencies as ways to cash out. The home page was read on 17 December 2026 and is the source for both lists; the marketplace's own fee and payment pages were not read for this text.

## How its prices compare

The table below sets the typical price level on White.market against the reference price of each item, which is the median of the lowest asks across the marketplaces with a current price. The price level chart on this page shows the same comparison over the last 90 days.

{{table:marketplace-price-levels}}

A price level above the reference price means White.market's listings for the items it sells are, on average, dearer than the median; a level below means they are cheaper. The level depends on which items each marketplace lists at a given moment, so a single day can move it without any change in the market as a whole.

## Things to know

- White.market offers limit orders, which let a buyer set the price they want to pay for an item, including an item that no one has listed yet. The home page is the source for this.
- The site reads the lowest price and the number of listings for each item from White.market's public price export, at intervals set by the site's configuration. Each price is shown with the time it was observed.
- A price shown for an item is the price for the listed variant. Other variants of the same skin are listed on their own item pages.

## Questions and answers

### What does it cost to sell on White.market?

The seller fee is {{fee:white-market:seller}}, and the site last checked it on {{fee-checked:white-market}}. Deposit and withdrawal fees are listed in the fee section above. Any fee not confirmed on the marketplace's own fee page is shown as "fee not confirmed".

### How do its prices compare with other marketplaces?

White.market is one of the marketplaces the index reads. Its typical price level is shown in the table in the section on how its prices compare. The comparison covers only the items that each marketplace lists at the time, so the result can differ from one day to the next.

### Where do the numbers on this page come from?

Every figure on this page is filled in from the site's own data when the page is built. The data comes from White.market's public price export, and each figure is shown with its observation time. Fee figures carry the date on which they were last checked. The method behind the reference price is described on the methodology pages.
