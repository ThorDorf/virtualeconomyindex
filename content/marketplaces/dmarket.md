---
title: "DMarket: fees, prices and review"
working-title: "DMarket: fees, prices and review"
slug: "dmarket"
description: "DMarket fees, price levels and data notes for Counter-Strike 2 items, stated as neutral facts. Every figure shows its source and observation time."
type: marketplace
status: draft
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-18
updated: 2026-12-18
machine-assisted: true
marketplace: dmarket
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

DMarket is an online marketplace where Counter-Strike 2 items are listed and sold. This page sets out what the marketplace charges, how its prices sit against the reference price on this site, and which facts we have not yet confirmed. It offers no verdict on which marketplace to use.

## What it is

DMarket is an online marketplace for Counter-Strike 2 items. Its type in the vocabulary of this site (Steam, peer to peer, bot or order book) is [[VERIFY: marketplace type]]. Its operator company, the country it is based in and its founding year are [[VERIFY: operator, country, founded]].

The marketplace publishes a programming interface, and this site reads its prices through that interface only. The interface requires every request to carry a signature and a timestamp that is no more than two minutes old, so the site's server clock must be kept in step.

Sources: DMarket API reference, https://docs.dmarket.com/v1/swagger.html (read on 2026-12-16 for this site's compliance review).

## Fees

Every fee below is filled in by the site from its own configuration. The check date shows when the fees were last confirmed.

- Seller fee: {{fee:dmarket:seller}}
- Buyer fee: {{fee:dmarket:buyer}}
- Deposit fee: {{fee:dmarket:deposit}}
- Withdrawal fee: {{fee:dmarket:withdrawal}}
- Fees last checked: {{fee-checked:dmarket}}

A fee we have not confirmed on the marketplace's own fee page is shown as 'fee not confirmed'.

The seller fee is variable, and the rule that sets it has not yet been confirmed on the marketplace's own fee page. Comparison tables on this site add the buyer fee to the listed ask to give the total buyer price, so the total price includes the buyer fee wherever that fee is confirmed.

## Payment and cash-out

[[VERIFY: payment and cash-out methods]]

## How its prices compare

The table below gives the average price level of DMarket against the reference price, which is the median of the lowest asks across marketplaces with a current price. The page also draws a price level chart over 90 days from the same observations, so you can see how the level has moved rather than only where it stands today.

{{table:marketplace-price-levels}}

A price level above the reference price means DMarket's listings were, on average, dearer than the reference price on the days shown. A price level below it means they were cheaper. Neither result says whether a particular item is a good purchase.

## Things to know

- Every price on this page is an observation the site made, and the time of each observation is shown beside it.
- The site uses the marketplace's programming interface at a low request rate and keeps a record of every connection problem.
- The terms for displaying the marketplace's prices have not yet been checked. Until they are, the site shows the price and the name of its source only, and never a copy of the marketplace's own descriptions or reviews.

## Questions and answers

### What does it cost to sell on DMarket?

The seller fee is shown in the fee list above, filled in from the site's configuration with the date it was last checked. Because the seller fee is variable, read the figure as the one the site has confirmed, not as a fixed rate for every item. If a fee is not confirmed, the page says so.

### How do its prices compare with other marketplaces?

The table in the price section gives the average price level of DMarket against the reference price. Each figure is set beside its observation time, and the reference price is described on the [methodology pages](/methodology/).

### Where do the numbers on this page come from?

Every number on this page is a short code that the site fills in from its own price observations when the page is built. The site collects prices through the public interfaces of each marketplace, within the limits those marketplaces publish. The reference price is the median of the lowest asks across marketplaces with a current price, and the [methodology pages](/methodology/) explain each measure.
