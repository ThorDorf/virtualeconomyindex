---
title: "Data Sources and Attribution"  # H1 of the page
slug: "data-sources"
description: "Where every price on virtualeconomyindex.com comes from, how our crawler behaves, who we credit, and how to ask us to remove data."  # 120 to 155 characters
type: methodology
status: draft
# Publication requires owner:legal-review (task CNT-009).
game: all
author: editorial-team
reviewer: ""
reviewed: ""
published: ""
updated: ""
machine-assisted: true
metric: data-sources
changelog:
  - date: 2026-12-18
    change: "First draft, awaiting legal review."
related-tools: []
related-items: []
related-terms: []
disclosure: none
---

This page names every source behind the numbers on virtualeconomyindex.com, explains how we collect from them, credits the projects we build on and tells you how to ask us to remove data. Every number on the site shows its source and the time it was observed, and the table below is the full list.

## Where prices come from

We collect prices, quantities and observation times from the marketplaces and data sets listed here. We store nothing else about a listing: no seller names, no Steam identifiers, no avatars and no trade links. Each row names the source, what we take from it, how often we ask, the text we use to credit it, a link to the source and the date we last read its terms. The table is filled from the site's own configuration, so it always matches what the crawler really does. A source that is switched off disappears from the pages that show prices, and the table says so.

{{table:data-sources}}

## How we collect

Our rules for sources are short. We use only documented public endpoints, and only within the limits the source publishes. Our own pace is always slower than the limit. We do not scrape websites that have no interface for programs, we do not use any endpoint that needs a login we are not entitled to automate, and we do not collect from Buff163 or YouPin. Steam Community Market prices come from public endpoints at a low request rate, and we treat them as the first thing to switch off if the source complains.

Our crawler does these things:

- It identifies itself on every request with this User-Agent header: `{{user-agent}}`. The address in it reaches a person.
- It sends all requests from one server address. It does not rotate addresses or use proxies.
- It stops when a source answers that we are asking too often or are not allowed, waits at least as long as the source asks, and waits longer each time the answer repeats.
- It keeps its own copy of the catalogue, so our pages never depend on a third party being reachable.

Our crawler does not do these things: it does not try to get around a block, it does not collect personal data, and it does not copy a source's descriptions, photographs, screenshots or reviews. We never hand a third party's raw price list to anyone else; the data we offer is our own derived data, such as indexes, spreads and history of our aggregates.

Every source has its own switch for requests and a second switch for showing its data. We can turn either off without changing any other source.

## Credits

- **Item catalogue.** Names, collections, containers and their contents come from the ByMykel CSGO-API data set, published under the MIT licence. The licence covers the maintainer's code and compilation. The names, descriptions and images inside it remain the property of Valve Corporation. [[VERIFY: copyright line and notice text from the LICENSE file of the ByMykel CSGO-API repository, not read when this draft was written]]
- **Exchange rates.** Converted prices use the euro foreign exchange reference rates of the European Central Bank. Attribution: "Exchange rates: European Central Bank euro foreign exchange reference rates." The bank publishes these rates for information only, so a converted price is indicative. [[VERIFY: reuse wording on the bank's Disclaimer and Copyright page; the stored copy read on 2026-12-18 asks only that the bank is cited as source and that any change to the figures is stated]]
- **Interactive charts.** Charts are drawn with TradingView Lightweight Charts, used under the Apache License 2.0, with its attribution kept. [[VERIFY: exact notice text TradingView requires on the page]]

## Trademarks

virtualeconomyindex.com is an independent price index. It is not affiliated with, endorsed by or sponsored by Valve Corporation or any marketplace listed. Steam and Counter-Strike are trademarks or registered trademarks of Valve Corporation. All other trademarks belong to their owners. Prices come from the sources named beside them, may be delayed and are for information only.

## Removal requests

**Who can ask.** A source whose data we show, a rights holder who believes we show something we should not, or a person whose personal data appears on the site.

**How to ask.** Write to contact@virtualeconomyindex.com, or use the form on the [contact page](/contact/). Please include:

1. who you are, and for whom you are writing;
2. what you want removed;
3. the URL of each page concerned;
4. the reason.

**What we commit to.**

- We acknowledge your message within one working day.
- When a credible request comes from the source itself, we switch off the display of that source's data within 24 hours, before any discussion. If you also ask us to stop collecting, we switch off the requests too.
- We keep a record of each request.
- Once the data is off, we may write back to ask whether you want previously collected prices removed from our historical statistics, and whether there is a way of listing the source that would suit you.

**Personal data.** A request about personal data is handled as a privacy request. Write to contact@virtualeconomyindex.com instead; the process is described in our [privacy policy](/legal/privacy/).

[[OWNER: confirm that the removal log and the 24-hour commitment match how the owner will run requests in practice]]
