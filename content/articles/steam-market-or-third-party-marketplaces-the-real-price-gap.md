---
title: "Steam Market or third-party marketplaces: the real price gap"
working-title: "Steam Market or third-party marketplaces: what is the real price difference?"
slug: "steam-market-or-third-party-marketplaces-the-real-price-gap"
description: "Why are CS2 skins cheaper on third-party sites than on the Steam Market? See how the price gap is measured, what causes it and what fees do to it."
type: article
status: published
game: cs2
author: editorial-team
reviewer: ""
reviewed: ""
published: 2026-12-19
updated: 2026-12-19
machine-assisted: true
takeaways:
  - "Most third-party marketplaces list Counter-Strike 2 skins below the Steam Community Market, because Steam sales pay into the Steam Wallet, which cannot be withdrawn, and buyers on other sites pay for the ability to cash out."
  - "Compare the total the buyer pays with the amount the seller receives after fees, not the headline price, and compare on the same date."
  - "The size of the gap changes with the marketplace, the item and the day, so every figure here is a dated live table and not a typed number."
related-tools:
  - profit-calculator
related-items: []
related-terms:
  - steam-wallet
  - reference-price
  - steam-market-fee
sources:
  - title: "Steam Support: Community Market FAQ"
    url: "https://help.steampowered.com/faqs/view/61F0-72B7-9A18-C70B"
  - title: "Steam Subscriber Agreement"
    url: "https://store.steampowered.com/subscriber_agreement/"
  - title: "Virtual Economy Index: reference price methodology"
    url: "https://virtualeconomyindex.com/methodology/reference-price/"
  - title: "Virtual Economy Index: marketplace fees methodology"
    url: "https://virtualeconomyindex.com/methodology/marketplace-fees/"
disclosure: none
---

Most third-party marketplaces list Counter-Strike 2 (CS2) skins below the Steam Community Market. Steam pays sellers in Steam Wallet balance, which cannot be withdrawn as money, so skins that can be cashed out elsewhere are priced against that difference. The table below shows the gap by marketplace.

## How large is the price difference today?

The gap depends on which marketplace you look at and which item you ask about. A single average would hide that, so we show two views.

The first view compares marketplaces as a whole. For each marketplace we set the prices of the items it lists against our [reference price](/methodology/reference-price/), which is the median of the lowest asks across marketplaces, and average the difference. A marketplace with a low price level lists items below the reference price on average. A marketplace with a high price level lists them above it.

{{table:marketplace-price-levels}}

The table above shows the average price level of each tracked marketplace against the reference price, as of {{as-of}}.

An average has limits. It mixes cheap items with expensive ones, common items with rare ones and busy listings with thin ones. It tells you where a marketplace sits in general, and it does not tell you what your own item costs there.

The second view takes one item. The table below puts the listings for the AK-47 | Redline side by side and orders them by the total a buyer pays, lowest first.

{{table:marketplace-comparison:ak-47-redline}}

The table above shows what the [AK-47 | Redline](/cs2/items/ak-47-redline/) costs a buyer on each marketplace that lists it, as of {{as-of}}.

Read the order of that table as a statement about one item at one moment. On another day, or for another item, the order can differ. The [marketplaces overview](/marketplaces/) lets you open every tracked marketplace and see its fees and price level next to the others.

## Why are prices lower outside Steam?

There is no single cause. Several things push in the same direction.

**The Steam Wallet cannot be cashed out.** When an item sells on the [Steam Community Market](/marketplaces/steam-community-market/), the seller is paid in [Steam Wallet](/glossary/steam-wallet/) balance. That balance can be spent on Steam, but Steam does not pay it out to a bank account or card. The Steam Support Community Market FAQ and the Steam Subscriber Agreement describe how wallet funds work.

**A seller who wants money must go elsewhere.** If you want real money, you list the item on a marketplace that pays out. Sellers compete there for buyers, and that competition can lower asking prices.

**The listings differ.** A third-party listing may be a peer-to-peer sale that needs a Steam trade, a sale from a site's own stock or a bid in an order book. Each has its own speed, and a faster sale is often priced lower. Steam's listings are simple to buy, and that convenience can show up in the price.

**The fees differ.** Each marketplace takes its fee from a different side of the sale, and some add a withdrawal fee. A seller who knows they will pay a withdrawal fee may ask for a price that covers it, or may accept a lower one to sell sooner. The next section looks at that.

None of this makes one side right and the other wrong. It explains why the same skin can have different prices on the same day.

## What do fees do to the comparison?

Fees change the answer more than most people expect, because the buyer and the seller see different numbers.

On the Steam Community Market, the price a buyer pays includes Steam's fee and the game's fee. The seller receives less than the buyer pays, and what they receive is wallet balance. The [Steam Market fee](/glossary/steam-market-fee/) is calculated by a fixed rule, and our article on Steam Market fees explains how it works for sellers.

On a third-party marketplace, the fee structure belongs to that marketplace. It can charge the seller, the buyer or both, and it can add a fee for depositing money or for withdrawing it. You can see the configured fee of each marketplace and the date it was last checked in the fee table on the [marketplaces overview](/marketplaces/).

Three questions help you compare fairly:

1. **What does the buyer pay in total?** This includes any fee added on top of the listed price. It is the number that decides whether a buyer chooses one marketplace over another.
2. **What does the seller receive?** This is the sale price after the seller fee. It is the number that decides whether a seller lists there.
3. **What does the seller keep after cashing out?** If the proceeds are a balance, a withdrawal fee may apply before the money reaches a bank account. If the proceeds are Steam Wallet balance, they cannot be withdrawn at all.

A third-party price that looks lower for the buyer can still pay the seller as much, because the fee structure is different. That is why a headline price comparison can mislead. Compare the total the buyer pays with the amount the seller receives, and do it for the same item on the same date.

The [profit calculator](/cs2/tools/profit-calculator/) does this arithmetic for a sale you choose. It takes the price, applies the configured fee of the marketplace and shows the result, with the withdrawal fee included if you switch it on.

## When does the Steam Market make sense?

The Steam Community Market is not the wrong choice. It suits some situations better than a third-party marketplace.

- **You want to spend the money on Steam.** If your goal is a game, another skin or any other Steam purchase, wallet balance is exactly what you need, and nothing is lost to a withdrawal step.
- **You value simplicity.** The item stays in your Steam inventory until it sells, and you do not need an account on another site.
- **You hold wallet balance.** The Steam Market lets you use it directly.

A third-party marketplace tends to suit the opposite case. If you want to turn skins into money you can spend anywhere, you need a marketplace that pays out, and the lower prices on the buyer's side are the cost of that option. Our guide to where to sell skins for real money sets out the types of marketplace.

Neither choice is financial advice. The right one depends on your item, your country, your payment method and what you want to do with the money.

## How is the comparison calculated?

Every figure in this article comes from the site's own data at the time the page is built, and each block carries its observation time.

For the price level table, the steps are these:

1. For each item a marketplace lists, we take its lowest ask.
2. We compare it with the reference price of the same item. The [reference price methodology](/methodology/reference-price/) page gives the formula, and Steam counts as one marketplace in it.
3. We average the differences for each marketplace and show the result as its price level.

The single item table lists the lowest ask on each marketplace, ordered by the total a buyer pays. A marketplace appears only when we hold a current price for the item there.

Some limits apply:

- **Prices are observations, not offers.** An item can sell, or a listing can change, before you reach the marketplace.
- **Fees change.** We store each fee as configuration and show when it was last checked. Check the marketplace's own page before you sell.
- **We describe, we do not predict.** Nothing in this article says where prices are going.

This is information, not financial advice.

## Sources

- Steam Support, Community Market FAQ: how the Steam Community Market works and where the proceeds go. Primary source for the statement that Steam Community Market proceeds are paid into the Steam Wallet.
- Steam Subscriber Agreement: the terms that apply to Steam Wallet funds and to items in a Steam account.
- Virtual Economy Index, reference price methodology: how the reference price of an item is calculated.
- Virtual Economy Index, marketplace fees methodology: how each fee is read from the marketplace's own page, stored in configuration and dated.
- Every price level, comparison and fee in this article comes from the site's own data and is shown with its observation time.
