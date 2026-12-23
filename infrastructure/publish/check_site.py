#!/usr/bin/env python3
"""Walks a site like a visitor and reports what a visitor would see as broken.

Run it against a build before its zip goes out, and against the live site after a publish. It follows the links of every
page it reads, starting at the home page, and reports:

- dead link: a page that does not answer 200
- unrendered markup: a component tag or a text placeholder that reached the visitor
- empty page: a page with hardly any text
- zero price: "$0.00" as a price or a market value
- far-off price: an item whose typical price is far from the middle of its own offers

Usage: check_site.py SITE_URL [--maximum-pages N] [--requests-per-second R] [--maximum-per-kind N]
Example: check_site.py https://virtualeconomyindex.com --maximum-pages 400
It exits with 1 when it found something.
"""

import argparse
import http.client
import re
import statistics
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from collections import Counter, deque
from html.parser import HTMLParser

USER_AGENT = "VirtualEconomyIndexSiteCheck/1.0"
SKIPPED_PREFIXES = ("/go/", "/share/", "/embed/", "/account/", "/api/", "/owner/", "/surprise")
MINIMUM_WORDS = 40
FAR_OFF_FACTOR = 3
SHOWN_PER_PROBLEM = 25
UNRENDERED = re.compile(r"<(?:partial|vc:[a-z-]+|item-image|affiliate-disclosure|icon)[\s/>]")
PLACEHOLDER = re.compile(r"\{\{[a-z-]+[:}]|\{[0-9]\}")
ZERO_PRICE = re.compile(r"\$0\.00(?!\d)")
ADDRESS_CHARACTERS = "%/:=&?~#+!$,;'@()*[]"
PRICE = re.compile(r"\$([\d,]+\.\d{2})\b")


class PageParser(HTMLParser):
    """The links of a page, the words of its <main>, its headline price and the first price of each marketplace row."""

    def __init__(self):
        super().__init__(convert_charrefs=True)
        self.links = []
        self.words = []
        self.headline = None
        self.offers = []
        self.main_depth = 0
        self.silent_depth = 0
        self.in_headline = False
        self.in_offers = False
        self.in_row = False

    def handle_starttag(self, tag, attributes):
        values = dict(attributes)
        classes = (values.get("class") or "").split()
        if tag == "a" and values.get("href") and "nofollow" not in (values.get("rel") or ""):
            self.links.append(values["href"])
        if tag == "main":
            self.main_depth += 1
        elif tag in ("script", "style", "template"):
            self.silent_depth += 1
        elif tag == "section" and values.get("aria-labelledby") == "item-marketplaces-heading":
            self.in_offers = True
        elif tag == "tr" and self.in_offers:
            self.in_row = True
        if "price-display__value" in classes and self.headline is None:
            self.in_headline = True

    def handle_endtag(self, tag):
        if tag == "main":
            self.main_depth -= 1
        elif tag in ("script", "style", "template"):
            self.silent_depth -= 1
        elif tag == "section":
            self.in_offers = False
        elif tag == "tr":
            self.in_row = False

    def handle_data(self, data):
        if self.silent_depth > 0:
            return
        price = PRICE.search(data)
        if self.in_headline and data.strip():
            self.headline = amount(price)
            self.in_headline = False
        if self.in_row and price:
            self.offers.append(amount(price))
            self.in_row = False
        if self.main_depth > 0:
            self.words.extend(data.split())


def amount(match):
    return float(match.group(1).replace(",", "")) if match else None


def kind_of(path):
    """Pages with the same shape: /cs2/items/ak-47-redline/ is /cs2/items/*."""
    parts = [part for part in path.split("/") if part]
    return "/".join(parts[:2]) + "/*" * max(0, len(parts) - 2)


def problems_of(html, path):
    page = PageParser()
    page.feed(html)
    problems = []
    unrendered = UNRENDERED.search(re.sub(r"<script.*?</script>|<code.*?</code>|<pre.*?</pre>", "", html, flags=re.S))
    if unrendered:
        problems.append(("unrendered markup", unrendered.group(0)))
    placeholder = PLACEHOLDER.search(" ".join(page.words))
    if placeholder:
        problems.append(("unrendered markup", placeholder.group(0)))
    if len(page.words) < MINIMUM_WORDS:
        problems.append(("empty page", f"{len(page.words)} words"))
    if ZERO_PRICE.search(" ".join(page.words)):
        problems.append(("zero price", "$0.00"))
    offers = [offer for offer in page.offers if offer]
    if "/items/" in path and page.headline and offers:
        middle = statistics.median(offers)
        if not middle / FAR_OFF_FACTOR <= page.headline <= middle * FAR_OFF_FACTOR:
            problems.append(("far-off price", f"${page.headline:,.2f}, offers around ${middle:,.2f}"))
    return problems, page.links


def fetch(address, timeout_seconds):
    request = urllib.request.Request(urllib.parse.quote(address, safe=ADDRESS_CHARACTERS), headers={"User-Agent": USER_AGENT})
    try:
        with urllib.request.urlopen(request, timeout=timeout_seconds) as response:
            is_html = response.headers.get_content_type() == "text/html"
            return response.status, response.geturl(), response.read().decode("utf-8", "replace") if is_html else None
    except urllib.error.HTTPError as error:
        return error.code, address, None
    except (OSError, ValueError, http.client.HTTPException) as error:
        return str(error), address, None


def on_site_path(site, page_address, href):
    """The path with its query of a link that stays on the site and is a page to read, else None."""
    parts = urllib.parse.urlsplit(urllib.parse.urljoin(page_address, href.strip()))
    if parts.scheme not in ("http", "https") or parts.netloc != site.netloc or parts.path.startswith(SKIPPED_PREFIXES):
        return None
    return parts.path + (f"?{parts.query}" if parts.query else "")


def walk(site_url, maximum_pages, maximum_per_kind, pause_seconds, timeout_seconds=30, read=fetch):
    """Reads pages breadth first. Every kind of page gets its turn: at most maximum_per_kind of one kind are read."""
    site = urllib.parse.urlsplit(site_url)
    queue = deque(["/"])
    linked_from = {"/": "the start"}
    per_kind = Counter()
    found = []
    pages = 0
    while queue and pages < maximum_pages:
        path = queue.popleft()
        kind = kind_of(path.split("?")[0]) + ("?" if "?" in path else "")
        if per_kind[kind] >= maximum_per_kind:
            continue
        per_kind[kind] += 1
        pages += 1
        status, address, html = read(f"{site.scheme}://{site.netloc}{path}", timeout_seconds)
        if status != 200:
            found.append(("dead link", path, f"{status}, linked from {linked_from[path]}"))
        if html is not None:
            problems, links = problems_of(html, path)
            found.extend((problem, path, detail) for problem, detail in problems)
            for href in links:
                target = on_site_path(site, address, href)
                if target is not None and target not in linked_from:
                    linked_from[target] = path
                    queue.append(target)
        time.sleep(pause_seconds)
    return pages, found


def main(arguments):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("site_url")
    parser.add_argument("--maximum-pages", type=int, default=400)
    parser.add_argument("--maximum-per-kind", type=int, default=60)
    parser.add_argument("--requests-per-second", type=float, default=4)
    options = parser.parse_args(arguments)

    pages, found = walk(options.site_url, options.maximum_pages, options.maximum_per_kind, 1 / options.requests_per_second)
    print(f"{pages} pages read, {len(found)} problems.")
    for problem, count in Counter(entry[0] for entry in found).most_common():
        print(f"\n{problem}: {count}")
        for _, path, detail in [entry for entry in found if entry[0] == problem][:SHOWN_PER_PROBLEM]:
            print(f"  {path}  ({detail})")
    return 1 if found or pages < 2 else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
