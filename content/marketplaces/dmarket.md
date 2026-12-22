---
title: "DMarket: fees, prices and review"
working-title: "DMarket: fees, prices and review"
slug: "dmarket"
description: "DMarket fees, price levels and data notes for Counter-Strike 2 items, stated as neutral facts. Every figure shows its source and observation time."
type: marketplace
status: published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-22
machine-assisted: true
marketplace: dmarket
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

DMarket is an online marketplace where Counter-Strike 2 items are listed and sold. This page sets out what the marketplace charges and how its prices sit against the reference price on this site. It offers no verdict on which marketplace to use.

## What it is

DMarket is an online marketplace for Counter-Strike 2 items.

The marketplace publishes a programming interface, and this site reads its prices through that interface only.

Sources: DMarket API reference, https://docs.dmarket.com/v1/swagger.html (read on 16 December 2026).

## What it costs

Every fee below is filled in by the site from its own configuration. The check date shows when the fees were last confirmed.

- Seller fee: {{fee:dmarket:seller}}
- Buyer fee: {{fee:dmarket:buyer}}
- Deposit fee: {{fee:dmarket:deposit}}
- Withdrawal fee: {{fee:dmarket:withdrawal}}
- Fees last checked: {{fee-checked:dmarket}}

A fee we have not confirmed on the marketplace's own fee page is shown as 'fee not confirmed'.

The seller fee is variable, and the rule that sets it has not yet been confirmed on the marketplace's own fee page. Comparison tables on this site add the buyer fee to the listed ask to give the total buyer price, so the total price includes the buyer fee wherever that fee is confirmed.

## How its prices compare

The table below shows, for each marketplace, how many items have a price there and how many of them have their lowest price there.

{{table:marketplace-price-levels}}

A larger share means that more items are cheapest on that marketplace. It says nothing about one item: open the page of the item to see its price on every marketplace.

## Things to know

- Every price on this page is an observation the site made, and the time of each observation is shown beside it.
- Prices are shown with the name of their source only. The site never copies the marketplace's own descriptions or reviews.

## Questions and answers

### What does it cost to sell on DMarket?

The seller fee is shown in the fee list above, filled in from the site's configuration with the date it was last checked. Because the seller fee is variable, read the figure as the one the site has confirmed, not as a fixed rate for every item. If a fee is not confirmed, the page says so.

### How do its prices compare with other marketplaces?

The table above shows how often DMarket has the lowest price. Prices differ by item and by day, so compare the item you want.

### Where do the numbers on this page come from?

Every number on this page is a short code that the site fills in from its own price observations when the page is built. The site collects prices through the public interfaces of each marketplace, within the limits those marketplaces publish. The reference price is the median of the lowest asks across marketplaces with a current price, and the [methodology pages](/methodology/) explain each measure.
