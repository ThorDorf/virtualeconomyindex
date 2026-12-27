#!/usr/bin/env python3
"""Counts what happened to the price of every item that left the Armory of Counter-Strike 2.

Writes site/src/VirtualEconomyIndex.Web/Pages/LeftTheArmory/left-the-armory.json. Prices are the daily median sale prices
inside the public listing pages of the Steam Community Market. The skins that stayed, for comparison, are read from the sale
history of CSFloat, one short answer each, because Steam answers 429 after about 115 pages. A skin counts in
Field-Tested, or in the next wear of WEARS that it has.

When items leave: add them to DEPARTURES with the day from Valve's notes, then run it again with an empty folder.
It reads one page every 12 seconds, so about 25 minutes; a page that is already in the folder is not read again.

    python3 infrastructure/left_the_armory.py FOLDER LAST-DAY          for example /tmp/armory 2026-12-23
"""

import json
import re
import sys
import time
import unicodedata
import urllib.parse
import urllib.request
from collections import defaultdict
from datetime import UTC, date, datetime, timedelta
from pathlib import Path
from statistics import median

TARGET = Path(__file__).resolve().parent.parent / "site/src/VirtualEconomyIndex.Web/Pages/LeftTheArmory/left-the-armory.json"
CATALOGUE = "https://raw.githubusercontent.com/ByMykel/CSGO-API/main/public/api/en/"
LISTING = "https://steamcommunity.com/market/listings/730/"
SALES = "https://csfloat.com/api/v1/history/"
SECONDS_BETWEEN_PAGES = 12
SECONDS_BETWEEN_SALES = 1
WEARS = ("Field-Tested", "Factory New", "Minimal Wear", "Well-Worn", "Battle-Scarred")

# The day, whether Valve named it, and the collections, sticker packs or single items that left.
# Sources: Valve's release notes of these days. Not in the notes: the XM1014 (announced by lis-skins on X, 15 July 2025),
# the M4A1-S (Hotspawn, 8 November 2025) and the AK-47 (TalkEsport, 1 July 2026).
DEPARTURES = [
    ("2025-01-15", True, ["Desert Eagle | Heat Treated"]),
    ("2025-07-16", False, ["XM1014 | Solitude"]),
    ("2025-10-01", True, ["The Graphic Design Collection", "Character Craft Sticker Pack", "Gallery Case"]),
    ("2025-11-10", False, ["M4A1-S | Solitude"]),
    ("2026-07-01", True, ["AK-47 | Aphrodite"]),
    ("2026-07-08", True, ["The Train 2025 Collection", "The Sport & Field Collection", "Sugarface 2 Sticker Collection", "Elemental Craft Sticker Pack"]),
]

# In the Armory all the time, for comparison.
STAYED = "The Overpass 2024 Collection"

DAYS_SHOWN_BEFORE = 91
LEAST_SALES = 5


def read(address):
    request = urllib.request.Request(address, headers={"User-Agent": "Mozilla/5.0"})
    with urllib.request.urlopen(request, timeout=60) as response:
        return response.read().decode("utf-8", "replace")


def members(folder):
    """Name, picture and wear of the items of every collection and pack; a single item, such as a case, stands for itself."""
    found, single = defaultdict(dict), {}
    for kind in ("skins", "stickers", "crates"):
        file = folder / (kind + ".json")
        if not file.exists():
            file.write_text(read(CATALOGUE + kind + ".json"), encoding="utf-8")
        for item in json.loads(file.read_text(encoding="utf-8")):
            wears = [wear["name"] for wear in item.get("wears") or []]
            details = (item["image"], next((wear for wear in WEARS if wear in wears), None))
            single[item["name"]] = {item["name"]: details}
            for group in item.get("collections", []) + item.get("crates", []):
                found[group["name"]][item["name"]] = details
    return found | single


def slug_of(name):
    plain = unicodedata.normalize("NFKD", name).encode("ascii", "ignore").decode().lower().replace("'", "")
    return re.sub(r"[^a-z0-9]+", "-", plain).strip("-")


def history(folder, name, wear):
    """The sales of every day, by day."""
    market_name = f"{name} ({wear})" if wear else name
    file = folder / (slug_of(name) + ".html")
    if not file.exists():
        page = read(LISTING + urllib.parse.quote(market_name))
        time.sleep(SECONDS_BETWEEN_PAGES)
        file.write_text(page, encoding="utf-8")
    page = file.read_text(encoding="utf-8")
    start = page.index('"queryData":') + len('"queryData":')
    for query in json.loads(json.JSONDecoder().raw_decode(page[start:])[0])["queries"]:
        key, data = query["queryKey"], query["state"].get("data")
        if len(key) == 4 and key[1] == "pricehistory" and key[3] == market_name and data:
            if data["ecurrency"] != 1:
                raise ValueError(f"{market_name} is not in United States dollars.")
            days = defaultdict(list)
            for point in data["prices"]:
                days[datetime.fromtimestamp(point["time"], UTC).date()].append((point["price_median"], point["purchases"]))
            return days
    raise ValueError(f"The page of {market_name} has no prices.")


def stayed_history(folder, name, wear):
    file = folder / (slug_of(name) + ".csfloat.json")
    if not file.exists():
        file.write_text(read(SALES + urllib.parse.quote(f"{name} ({wear})") + "/graph"), encoding="utf-8")
        time.sleep(SECONDS_BETWEEN_SALES)
    return {date.fromisoformat(point["day"][:10]): [(point["avg_price"] / 100, point["count"])] for point in json.loads(file.read_text(encoding="utf-8"))}


def change_since(days, left, last_day):
    leaving, now = price_around(days, left - timedelta(1), 6, 0, last_day), price_around(days, last_day, 6, 0, last_day)
    return now / leaving - 1 if leaving and now else None


def price(days, first, last):
    """The price half of the sales from the first to the last day stayed below, and the number of sales."""
    sales = sorted(sale for day, points in days.items() if first <= day <= last for sale in points)
    total, seen = sum(count for _, count in sales), 0
    for amount, count in sales:
        seen += count
        if seen * 2 >= total:
            return round(amount, 2), total
    return None, 0


def price_around(days, middle, before, after, last_day):
    """A week of sales, or up to four where fewer than LEAST_SALES were sold."""
    for extra in (0, 7, 14, 21):
        first = middle - timedelta(before + (extra if after == 0 else extra // 2))
        last = middle + timedelta(after + (0 if after == 0 else extra - extra // 2))
        amount, count = price(days, first, min(last, last_day))
        if count >= LEAST_SALES:
            return amount
    return None


def count_item(folder, name, picture, wear, left, last_day):
    days = history(folder, name, wear)
    first = left - timedelta(DAYS_SHOWN_BEFORE)
    weeks, last_known = [], None
    for number in range((last_day - first).days // 7):
        end = last_day - timedelta(7 * ((last_day - first).days // 7 - 1 - number))
        last_known = price(days, end - timedelta(6), end)[0] or last_known
        weeks.append(last_known)
    empty = next(index for index, value in enumerate(weeks) if value is not None)
    weeks = weeks[empty:]
    later = {number: price_around(days, left + timedelta(number), 3, 3, last_day) if left + timedelta(number + 3) <= last_day else None for number in (30, 90)}
    return {
        "slug": slug_of(name),
        "name": name.removeprefix("Sticker | "),
        "wear": wear,
        "picture": picture,
        "leaving": price_around(days, left - timedelta(1), 6, 0, last_day),
        "after30Days": later[30],
        "after90Days": later[90],
        "now": price_around(days, last_day, 6, 0, last_day),
        "firstWeek": (last_day - timedelta(7 * (len(weeks) - 1))).isoformat(),
        "weeks": weeks,
    }


def main():
    folder, last_day = Path(sys.argv[1]), date.fromisoformat(sys.argv[2])
    folder.mkdir(parents=True, exist_ok=True)
    found = members(folder)
    stayed = [stayed_history(folder, name, wear) for name, (_, wear) in found[STAYED].items()]
    departures = []
    for day, is_certain, groups in DEPARTURES:
        left = date.fromisoformat(day)
        names = {name: details for group in groups for name, details in found[group].items()}
        items = [count_item(folder, name, *details, left, last_day) for name, details in names.items()]
        for item in [item for item in items if not item["leaving"] or not item["now"]]:
            print("Too few sales, left out:", item["name"])
            items.remove(item)
        items.sort(key=lambda item: item["now"] / item["leaving"], reverse=True)
        changes = [item["now"] / item["leaving"] - 1 for item in items]
        others = [change for days in stayed if (change := change_since(days, left, last_day)) is not None]
        print(f"{day}: {sum(change < 0 for change in changes)} of {len(changes)} cost less, middle {median(changes):+.0%}; {STAYED}: {sum(change < 0 for change in others)} of {len(others)}, middle {median(others):+.0%}")
        departures.append({"day": day, "isCertain": is_certain, "groups": groups, "middleChange": round(median(changes) * 100), "stayedChange": round(median(others) * 100), "items": items})
    TARGET.parent.mkdir(exist_ok=True)
    lines = ",\n".join(json.dumps(departure, ensure_ascii=False).replace('{"slug"', '\n{"slug"') for departure in departures)
    TARGET.write_text(f'{{"lastDay": "{last_day}", "departures": [\n{lines}\n]}}\n', encoding="utf-8")


if __name__ == "__main__":
    main()
