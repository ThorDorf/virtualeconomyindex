#!/usr/bin/env python3
"""Renews the item list of Albion Online (EXP-053) after an update of the game.

The prices come with identifiers only. Names, tiers and categories come from the game files that the Albion Online Data Project
publishes (https://github.com/ao-data/ao-bin-dumps: formatted/items.txt and items.json). Only items that somebody sold or offered
in the last half year are kept, because most identifiers of the game are never traded.

Usage: python3 infrastructure/albion_online_items.py <folder with items.txt and items.json>
"""

import collections
import datetime
import json
import pathlib
import re
import sys
import time
import urllib.error
import urllib.parse
import urllib.request

ROOT = pathlib.Path(__file__).resolve().parent.parent
FOLDER = ROOT / "site/src/VirtualEconomyIndex.Ingestion"
TARGET = FOLDER / "Connectors/AlbionOnlineData/AlbionOnlineItems.json"
SETTINGS = FOLDER / "Configuration/Ingestion.AlbionOnlineData.json"

# The categories in the order of the site, with the shop categories of the game they hold.
WEAPONS = {
    "sword": "Swords", "axe": "Axes", "mace": "Maces", "hammer": "Hammers", "knuckles": "War gloves",
    "crossbow": "Crossbows", "bow": "Bows", "dagger": "Daggers", "spear": "Spears", "quarterstaff": "Quarterstaffs",
    "shapeshifterstaff": "Shapeshifter staffs", "naturestaff": "Nature staffs", "firestaff": "Fire staffs",
    "holystaff": "Holy staffs", "arcanestaff": "Arcane staffs", "froststaff": "Frost staffs", "cursestaff": "Cursed staffs",
}
CATEGORIES = [
    *WEAPONS.values(), "Off-hands", "Cloth armor", "Leather armor", "Plate armor", "Bags", "Capes", "Mounts", "Resources",
    "Refined materials", "Artifacts", "Runes, souls and relics", "Gathering gear", "Food", "Potions", "Fish", "Farming",
    "Tomes of insight", "Laborers", "Furniture", "Vanity", "Treasures, maps and other",
]


def find_category(identifier: str, category: str, subcategory: str) -> str:
    """The category of the site for an item, from its identifier and its place in the shop of the game."""
    if "_MOUNT_" in identifier:
        return "Mounts"
    if "FURNITUREITEM" in identifier:
        return "Furniture"
    if "_JOURNAL_" in identifier or "_LABOURER_" in identifier:
        return "Laborers"
    if "_ARTEFACT_2H_SHAPESHIFTER" in identifier:
        return "Artifacts"
    if "_2H_SHAPESHIFTER" in identifier:
        return "Shapeshifter staffs"
    if "_2H_KNUCKLES" in identifier and "_ARTEFACT_" not in identifier:
        return "War gloves"
    if "_2H_TOOL_" in identifier and "SIEGEHAMMER" not in identifier or "_GATHERER_" in identifier:
        return "Gathering gear"
    if category == "weapons":
        return WEAPONS[subcategory]
    if category in ("armors", "head", "shoes"):
        return subcategory.split("_")[0].capitalize() + " armor"
    if category == "artefacts":
        return "Runes, souls and relics" if subcategory in ("fragments", "favor") else "Artifacts"
    if category == "crafting":
        return {"resources": "Resources", "refinedresources": "Refined materials", "fish": "Fish"}.get(subcategory, "Treasures, maps and other")
    if category == "consumables":
        return {"food": "Food", "potions": "Potions", "tomes": "Tomes of insight"}.get(subcategory, "Treasures, maps and other")
    if identifier.startswith("T1_FISHINGBAIT") or "_FISH_" in identifier:
        return "Fish"
    return {
        "offhands": "Off-hands", "bags": "Bags", "capes": "Capes", "farming": "Farming", "vanity": "Vanity", "gathering": "Gathering gear",
    }.get(category, "Treasures, maps and other")


def read_names(folder: pathlib.Path) -> dict[str, str]:
    rows = (re.match(r"\s*\d+: (\S+)\s*: (.+)$", line) for line in (folder / "items.txt").read_text(encoding="utf-8").splitlines())
    return {row[1]: row[2].strip() for row in rows if row and row[2].strip()}


def read_places(folder: pathlib.Path) -> dict[str, tuple[str, str, str]]:
    places = {}
    for name, entries in json.loads((folder / "items.json").read_text(encoding="utf-8"))["items"].items():
        if name.startswith("@") or name == "shopcategories":
            continue
        for entry in entries if isinstance(entries, list) else [entries]:
            places[entry["@uniquename"]] = (entry.get("@shopcategory", ""), entry.get("@shopsubcategory1", ""), entry.get("@tier", ""))
    return places


def read_traded(identifiers: list[str]) -> set[str]:
    """The identifiers with a trade in the last half year or an offer now, in normal quality."""
    settings = json.loads(SETTINGS.read_text(encoding="utf-8"))
    data = settings["AlbionOnlineData"]
    address = settings["Connectors"][data["RequestConnectorName"]]["BaseAddress"]
    cities = ",".join(urllib.parse.quote(city) for city in data["Cities"].values())
    today = datetime.datetime.now(datetime.timezone.utc).date()
    groups, group = [], []
    for identifier in identifiers:
        if sum(len(entry) + 3 for entry in group) + len(identifier) > data["MaximumIdentifierCharacters"]:
            groups.append(group)
            group = []
        group.append(identifier)
    groups.append(group)

    def ask(path: str) -> list[dict]:
        request = urllib.request.Request(address + path, headers={"User-Agent": "Mozilla/5.0 (compatible; VirtualEconomyIndex)"})
        while True:
            time.sleep(1.1)  # The source allows 180 requests a minute and 300 in five minutes.
            try:
                with urllib.request.urlopen(request, timeout=120) as response:
                    return json.load(response)
            except urllib.error.HTTPError as error:
                if error.code != 429:
                    raise
            print("The source asks for a pause of a minute.")
            time.sleep(60)

    def ask_group(group: list[str]) -> set[str]:
        names = ",".join(urllib.parse.quote(entry) for entry in group)
        trades = ask(data["TradesPath"].format(names, cities, today - datetime.timedelta(days=180), today))
        offers = ask(data["PricesPath"].format(names, cities))
        return {row["item_id"] for row in trades if row["data"]} | {row["item_id"] for row in offers if row["sell_price_min"] > 0}

    return set().union(*map(ask_group, groups))


def main() -> None:
    folder = pathlib.Path(sys.argv[1])
    names = read_names(folder)
    places = read_places(folder)
    versions = collections.defaultdict(list)
    for identifier in read_traded(sorted(names)):
        base, _, enchantment = identifier.partition("@")
        versions[base].append(int(enchantment or 0))

    items = []
    for base, enchantments in versions.items():
        category, subcategory, tier = places.get(base, ("", "", ""))
        enchantments.sort()
        first = f"{base}@{enchantments[0]}" if enchantments[0] else base
        items.append({
            "identifier": base,
            "name": names[first],
            "category": find_category(base, category, subcategory),
            "tier": int(tier) if tier and re.match(r"T\d_", base) else None,
            "enchantments": enchantments,
        })

    items.sort(key=lambda item: (CATEGORIES.index(item["category"]), item["tier"] or 0, item["name"], item["identifier"]))
    TARGET.write_text("[\n" + ",\n".join(json.dumps(item, ensure_ascii=False) for item in items) + "\n]\n", encoding="utf-8")
    print(len(items), "items,", sum(len(item["enchantments"]) for item in items), "versions")
    for category, count in collections.Counter(item["category"] for item in items).items():
        print(f"{count:5} {category}")


if __name__ == "__main__":
    main()
