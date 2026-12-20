#!/usr/bin/env python3
"""Smoke test of the live site after a publish (deploy.yml).

Requests /health, the home page and every link in the home page's <header> and <footer> that stays on the site, and
fails when any of them does not answer 200 after the redirects. Every failing address is printed with its status, so
the workflow log names the broken page.

Usage: smoke_test.py SITE_URL [--attempts N] [--pause-seconds S] [--timeout-seconds T]
Example: smoke_test.py https://virtualeconomyindex.com
"""

import argparse
import os
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from html.parser import HTMLParser

USER_AGENT = "VirtualEconomyIndexDeploySmokeTest/1.0"


class HeaderAndFooterLinkParser(HTMLParser):
    """Collects the href of every <a> inside a <header> or <footer> element, in document order."""

    def __init__(self):
        super().__init__(convert_charrefs=True)
        self.open_regions = 0
        self.links = []

    def handle_starttag(self, tag, attributes):
        if tag in ("header", "footer"):
            self.open_regions += 1
        elif tag == "a" and self.open_regions > 0:
            href = dict(attributes).get("href")
            if href:
                self.links.append(href)

    def handle_endtag(self, tag):
        if tag in ("header", "footer") and self.open_regions > 0:
            self.open_regions -= 1


def header_and_footer_links(html):
    parser = HeaderAndFooterLinkParser()
    parser.feed(html)
    return parser.links


def addresses_to_check(site_url, home_html):
    """/health, the home page, then each distinct on-site header and footer link, without fragments."""
    site = urllib.parse.urlsplit(site_url)
    home_url = urllib.parse.urlunsplit((site.scheme, site.netloc, "/", "", ""))
    addresses = [urllib.parse.urljoin(home_url, "/health"), home_url]
    for href in header_and_footer_links(home_html):
        absolute = urllib.parse.urljoin(home_url, href.strip())
        parts = urllib.parse.urlsplit(absolute)
        if parts.scheme not in ("http", "https") or parts.netloc != site.netloc:
            continue
        address = urllib.parse.urlunsplit((parts.scheme, parts.netloc, parts.path or "/", parts.query, ""))
        if address not in addresses:
            addresses.append(address)
    return addresses


def fetch(address, timeout_seconds):
    """Returns (status, body). A status of 0 means no answer (connection error or timeout)."""
    request = urllib.request.Request(address, headers={"User-Agent": USER_AGENT})
    try:
        with urllib.request.urlopen(request, timeout=timeout_seconds) as response:
            return response.status, response.read().decode("utf-8", errors="replace")
    except urllib.error.HTTPError as error:
        return error.code, ""
    except (urllib.error.URLError, TimeoutError, ConnectionError) as error:
        print(f"  {address}: no answer ({error})")
        return 0, ""


def fetch_with_attempts(address, attempts, pause_seconds, timeout_seconds):
    status, body = 0, ""
    for attempt in range(1, attempts + 1):
        status, body = fetch(address, timeout_seconds)
        if status == 200:
            return status, body
        if attempt < attempts:
            time.sleep(pause_seconds)
    return status, body


def write_job_summary(lines):
    """Appends lines to the GitHub Actions job summary when the script runs in a workflow."""
    summary_path = os.environ.get("GITHUB_STEP_SUMMARY")
    if not summary_path:
        return
    with open(summary_path, "a", encoding="utf-8") as summary:
        summary.write("\n".join(lines) + "\n")


def main(arguments):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("site_url")
    parser.add_argument("--attempts", type=int, default=3)
    parser.add_argument("--pause-seconds", type=float, default=5)
    parser.add_argument("--timeout-seconds", type=float, default=30)
    options = parser.parse_args(arguments)

    home_url = urllib.parse.urljoin(options.site_url, "/")
    home_status, home_html = fetch_with_attempts(home_url, options.attempts, options.pause_seconds, options.timeout_seconds)
    if home_status != 200:
        message = f"SMOKE TEST FAILED: the home page {home_url} answered {home_status}."
        print(message, file=sys.stderr)
        print(f"::warning title=Smoke test::{message}")
        write_job_summary(["## Smoke test failed", "", message])
        return 1

    addresses = addresses_to_check(options.site_url, home_html)
    print(f"Checking {len(addresses)} addresses: /health, the home page and the header and footer links.")
    failures = []
    for address in addresses:
        status, _ = fetch_with_attempts(address, options.attempts, options.pause_seconds, options.timeout_seconds)
        print(f"  {status} {address}")
        if status != 200:
            failures.append((address, status))

    if failures:
        print(f"SMOKE TEST FAILED: {len(failures)} of {len(addresses)} addresses did not answer 200:", file=sys.stderr)
        summary = [f"## Smoke test failed: {len(failures)} of {len(addresses)} addresses did not answer 200", ""]
        for address, status in failures:
            line = f"{address} answered {status if status else 'nothing'}"
            print(f"  {line}", file=sys.stderr)
            print(f"::warning title=Smoke test::{line}")
            summary.append(f"- {line}")
        write_job_summary(summary)
        return 1

    print(f"Smoke test passed: all {len(addresses)} addresses answered 200.")
    write_job_summary([f"## Smoke test passed: all {len(addresses)} addresses answered 200"])
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
