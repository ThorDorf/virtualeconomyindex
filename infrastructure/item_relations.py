#!/usr/bin/env python3
"""Works out which items of a game belong together, for the related items of the item pages.

Kinds come from the data of the games themselves (the item categories in the files of Old School RuneScape, the Grand Exchange
categories of RuneScape 3, the market groups and blueprints of EVE Online, the item types and recipes of Guild Wars 2). The two
RuneScape games also use the categories and recipes that their wikis list, as facts only: no text of a wiki is stored.
Counter-Strike 2 and Rust need no source, their item names tell the kind.

Renew a file when a game has many new items; an item the file does not know has related items by name, category and price.

Usage: python3 infrastructure/item_relations.py <catalogue.tsv> <folder for downloads> [game ...]

The catalogue has a line per item: game, source key, name and price ("NULL" without one), from
    select g.slug, i.source_key, i.name, p.price from items i join games g on g.identifier = i.game_identifier
    left join reference_prices p on p.variant_identifier = i.default_variant_identifier
A file that is already in the folder is not downloaded again; delete it to renew it.
"""

import collections
import concurrent.futures
import dataclasses
import json
import math
import pathlib
import re
import subprocess
import sys
import zipfile

ROOT = pathlib.Path(__file__).resolve().parent.parent
TARGET = ROOT / "site/src/VirtualEconomyIndex.Data/Queries/Catalogue/ItemPageQuery/ItemRelations"
CLIENT_NAME = "item-relations"

# The page shows six; the others fill in for items whose page is hidden.
STORED_ITEMS = 8
SHOWN_ITEMS = 6

# How much a shared property counts, times how rare it is.
PROPERTY_WEIGHTS = {"kind": 1.6, "slot": 0.7, "last word": 0.7, "use": 0.5, "topic": 0.55, "first word": 0.55}
COMMON_PROPERTY_SHARE = 0.12
MINIMUM_LIKENESS = 3
PRICE_WEIGHT = 0.7
MAXIMUM_PRICE_DISTANCE = 8
VOLUME_WEIGHT = 0.5
SAME_SUFFIX_BONUS = 1.5

# A material that goes into more things than this, such as a nature rune, says nothing about any of them.
COMMON_MATERIAL_USES = 60

# Categories of the wikis about their own pages or about how an item is stored, not about what it is.
MEANINGLESS_CATEGORIES = re.compile(
    r"Content released|Grand Exchange|Members|Free-to-play|Items|Tradeable|Untradeable|Noteable|Stackable|Equipable|Bankable|Dyeable"
    r"|Disassembl|Alch|Pages|Articles|Needs|Recipes|Collection|Quest items|Discontinued|Sherlock|Falo|Charlie"
    r"|.*(?:[Cc]lue|challenge$|skill$|infobox)")


@dataclasses.dataclass
class Item:
    key: str
    name: str
    price: float | None
    family: str = ""  # Items of one family, such as the doses of a potion, are one thing.
    volume: float = 0
    properties: set[tuple[str, str]] = dataclasses.field(default_factory=set)

    @property
    def base(self) -> str:
        return re.sub(r"\s*\([^)]*\)$", "", self.name)

    @property
    def suffix(self) -> str:
        return self.name[len(self.base):]


Relations = dict[str, list[tuple[str, list[str]]]]
Recipes = list[tuple[list[str], str]]  # The keys of the materials and the key of the product.


# Downloads

class Sources:
    def __init__(self, folder: pathlib.Path):
        self.folder = folder

    def json(self, name: str, read):
        path = self.folder / name
        if not path.exists():
            path.write_text(json.dumps(read()), encoding="utf-8")
        return json.loads(path.read_text(encoding="utf-8"))

    def lines(self, archive_url: str, name: str):
        """The records of one file of an archive with a JSON document per line."""
        path = self.folder / name
        if not path.exists():
            archive = self.folder / "archive.zip"
            archive.write_bytes(download(archive_url))
            zipfile.ZipFile(archive).extract(name, self.folder)
        with path.open(encoding="utf-8") as file:
            yield from map(json.loads, file)


def download(url: str, **parameters: str) -> bytes:
    arguments = [part for name, value in parameters.items() for part in ("--data-urlencode", f"{name}={value}")]
    command = ["curl", "-sSfL", "--max-time", "120", "--retry", "3", "-A", CLIENT_NAME, *(["-G"] if arguments else []), *arguments, url]
    return subprocess.run(command, capture_output=True, check=True).stdout


def in_batches(values: list, size: int, read) -> list:
    batches = [values[start:start + size] for start in range(0, len(values), size)]
    with concurrent.futures.ThreadPoolExecutor(3) as executor:
        return list(executor.map(read, batches))


def read_wiki_table(host: str, table: str, fields: str) -> list[dict]:
    rows, page_size = [], 5000
    while True:
        query = f"bucket('{table}').select({fields}).limit({page_size}).offset({len(rows)}).run()"
        page = json.loads(download(f"https://{host}/api.php", action="bucket", format="json", query=query))["bucket"]
        rows += page
        if len(page) < page_size:
            return rows


def read_wiki_pages(host: str, names: list[str]) -> dict[str, list]:
    """The page of every item name, after redirects, and its visible categories."""
    def read(batch: list[str]) -> dict[str, list]:
        categories, moved, more = collections.defaultdict(set), {}, {}
        while True:
            answer = json.loads(download(
                f"https://{host}/api.php", action="query", prop="categories", cllimit="max", clshow="!hidden", redirects="1",
                format="json", formatversion="2", titles="|".join(batch), **more))
            query = answer.get("query", {})
            moved |= {move["from"]: move["to"] for move in query.get("redirects", []) + query.get("normalized", [])}
            for page in query.get("pages", []):
                categories[page["title"]] |= {category["title"].removeprefix("Category:") for category in page.get("categories", [])}
            if "continue" not in answer:
                break
            more = answer["continue"]
        found = {}
        for name in batch:
            title = name
            for _ in range(3):
                title = moved.get(title, title)
            found[name] = [title, sorted(categories[title])]
        return found
    return {name: page for pages in in_batches(sorted(set(names)), 50, read) for name, page in pages.items()}


# What belongs together

def add_name_properties(items: dict[str, Item]) -> None:
    for item in items.values():
        words = re.findall(r"[a-z']+", item.base.lower())
        if words:
            item.properties.add(("last word", words[-1]))
        if len(words) > 1:
            item.properties.add(("first word", words[0]))


def find_same_kind(items: dict[str, Item]) -> dict[str, list[str]]:
    """The items that share the rarest properties, those near in price and much traded first, one of each family."""
    counts = collections.Counter(found for item in items.values() for found in item.properties)
    weights = {
        found: PROPERTY_WEIGHTS[found[0]] * math.log(len(items) / count)
        for found, count in counts.items() if 1 < count <= max(12, len(items) * COMMON_PROPERTY_SHARE)}
    holders = collections.defaultdict(list)
    for key, item in items.items():
        for found in item.properties & weights.keys():
            holders[found].append(key)

    def closest(item: Item) -> list[str]:
        likeness = collections.Counter()
        shares_more_than_first_word = set()
        for found in item.properties & weights.keys():
            for key in holders[found]:
                likeness[key] += weights[found]
                if found[0] != "first word":
                    shares_more_than_first_word.add(key)
        scored = []
        for key in shares_more_than_first_word:
            other = items[key]
            if likeness[key] < MINIMUM_LIKENESS or other.price is None or other.family == item.family or other.base == item.base:
                continue
            distance = abs(math.log(other.price / item.price)) if item.price and other.price else 3
            scored.append((
                likeness[key] - PRICE_WEIGHT * min(distance, MAXIMUM_PRICE_DISTANCE) + VOLUME_WEIGHT * math.log10(1 + other.volume)
                + (SAME_SUFFIX_BONUS if other.suffix == item.suffix else 0), key))
        return one_of_each_family(items, [key for _, key in sorted(scored, reverse=True)])

    return {key: closest(item) for key, item in items.items()}


def one_of_each_family(items: dict[str, Item], keys: list[str]) -> list[str]:
    chosen, families = [], set()
    for key in keys:
        names = {items[key].family, items[key].base}
        if not names & families:
            families |= names
            chosen.append(key)
        if len(chosen) == STORED_ITEMS:
            break
    return chosen


def find_materials_and_products(items: dict[str, Item], recipes: Recipes) -> dict[str, list[str]]:
    materials, products = collections.defaultdict(set), collections.defaultdict(set)
    for used, made in recipes:
        for key in used:
            if key != made:
                materials[made].add(key)
                products[key].add(made)
    families = collections.defaultdict(list)
    for key, item in items.items():
        families[item.family].append(key)

    def traded_value(key: str) -> float:
        return math.log10(1 + (items[key].volume or 1) * (items[key].price or 0))

    def choose(key: str) -> list[str]:
        own = items[key]
        # A recipe often names one dose of a potion only; the other doses share it.
        sources = [key] if materials[key] or products[key] else families[own.family]
        def usable(keys: set[str]) -> list[str]:
            return [other for other in keys if items[other].price and items[other].family != own.family]
        used = [other for other in usable(set().union(*(materials[source] for source in sources))) if len(products[other]) <= COMMON_MATERIAL_USES]
        used.sort(key=lambda other: (-traded_value(other) + 1.6 * math.log10(len(products[other])), other))
        made = usable(set().union(*(products[source] for source in sources)) - set(used))
        made.sort(key=lambda other: (-traded_value(other) - (0.5 if items[other].suffix == own.suffix else 0), other))
        used, made = one_of_each_family(items, used), one_of_each_family(items, made)
        return (used[:max(SHOWN_ITEMS // 2, STORED_ITEMS - len(made))] + made)[:STORED_ITEMS]

    return {key: choose(key) for key in items}


def combine(items: dict[str, Item], same_kind: dict[str, list[str]], recipes: dict[str, list[str]]) -> Relations:
    relations = {}
    for key, item in items.items():
        kind, recipe = same_kind[key], recipes.get(key, [])
        if len(recipe) == 1:  # Too short for a row of its own.
            kind, recipe = [other for other in kind if other not in recipe][:SHOWN_ITEMS - 1] + recipe, []
        # Something the game puts in no kind is known by what it is for, such as Zulrah's scales.
        is_known_by_use = len(recipe) > 2 and not any(name in ("kind", "slot") for name, _ in item.properties)
        groups = [("M", recipe), ("K", kind)] if is_known_by_use else [("K", kind), ("M", recipe)]
        groups = [(letter, keys) for letter, keys in groups if len(keys) > 1]
        if groups:
            relations[key] = groups
    return relations


# The games

def relate_old_school_runescape(items: dict[str, Item], sources: Sources) -> Relations:
    def read_items() -> dict[str, dict]:
        text = download("https://chisel.weirdgloop.org/moid/data_files/itemsmin.js").decode()
        return {str(item["id"]): item for item in json.loads(text[text.index("["):text.rindex("]") + 1])}

    game_items = sources.json("osrs-items.json", read_items)
    volumes = sources.json("osrs-volumes.json", lambda: json.loads(download("https://prices.runescape.wiki/api/v1/osrs/24h")))["data"]
    for key, item in items.items():
        volume = volumes.get(key, {})
        item.volume = (volume.get("highPriceVolume") or 0) + (volume.get("lowPriceVolume") or 0)
        game_item = game_items.get(key, {})
        if game_item.get("category"):
            item.properties.add(("kind", str(game_item["category"])))
        use = (game_item.get("invOps") or [""])[0]
        if use not in ("", "Drop", "Inspect", "Use"):
            item.properties.add(("use", use))
    return relate_with_wiki("osrs", "oldschool.runescape.wiki", items, sources)


def relate_runescape_3(items: dict[str, Item], sources: Sources) -> Relations:
    host = "runescape.wiki"

    def read_categories() -> dict[str, str]:
        """The categories of the Grand Exchange."""
        def read(names: list[str]) -> dict[str, str]:
            answer = json.loads(download(
                f"https://{host}/api.php", action="query", prop="revisions", rvprop="content", rvslots="main", format="json",
                formatversion="2", titles="|".join("Module:Exchange/" + name for name in names)))
            found = {}
            for page in answer["query"]["pages"]:
                text = page["revisions"][0]["slots"]["main"]["content"] if "revisions" in page else ""
                key, category = re.search(r"itemId\s*=\s*(\d+)", text), re.search(r"category\s*=\s*'([^']+)'", text)
                if key and category:
                    found[key[1]] = category[1]
            return found
        batches = in_batches(sorted({item.name for item in items.values()}), 50, read)
        return {key: category for batch in batches for key, category in batch.items()}

    categories = sources.json("rs3-categories.json", read_categories)
    volumes = sources.json("rs3-volumes.json", lambda: json.loads(download("https://chisel.weirdgloop.org/gazproj/gazbot/rs_dump.json")))
    for key, item in items.items():
        volume = volumes.get(key)
        item.volume = (volume.get("volume") or 0) if isinstance(volume, dict) else 0
        if categories.get(key, "Miscellaneous") != "Miscellaneous":
            item.properties.add(("kind", categories[key]))
    return relate_with_wiki("rs3", host, items, sources)


def relate_with_wiki(game: str, host: str, items: dict[str, Item], sources: Sources) -> Relations:
    pages = sources.json(f"{game}-pages.json", lambda: read_wiki_pages(host, [item.name for item in items.values()]))
    slots = {row["page_name"]: row.get("equipment_slot")
             for row in sources.json(f"{game}-slots.json", lambda: read_wiki_table(host, "infobox_bonuses", "'page_name','equipment_slot'"))}
    for item in items.values():
        item.family, categories = pages.get(item.name, [item.name, []])
        item.properties |= {("topic", category) for category in categories if not MEANINGLESS_CATEGORIES.match(category)}
        if slots.get(item.family):
            item.properties.add(("slot", slots[item.family]))
    add_name_properties(items)

    keys = {item.name: key for key, item in items.items()}
    recipes: Recipes = []
    for row in sources.json(f"{game}-recipes.json", lambda: read_wiki_table(host, "recipe", "'page_name','production_json'")):
        recipe = json.loads(row.get("production_json") or "{}")
        used = [keys[material["name"]] for material in recipe.get("materials", []) if material.get("name") in keys]
        for product in recipe.get("outputs") or [recipe.get("output")]:
            if isinstance(product, dict) and product.get("name") in keys:
                recipes.append((used, keys[product["name"]]))
    return combine(items, find_same_kind(items), find_materials_and_products(items, recipes))


def relate_eve_online(items: dict[str, Item], sources: Sources) -> Relations:
    archive = "https://developers.eveonline.com/static-data/eve-online-static-data-latest-jsonl.zip"
    prices = sources.json("eve-prices.json", lambda: json.loads(download("https://esi.evetech.net/latest/markets/prices/")))
    prices = {str(record["type_id"]): record.get("average_price") for record in prices}
    for record in sources.lines(archive, "types.jsonl"):
        item = items.get(str(record["_key"]))
        if item:
            item.price = item.price or prices.get(item.key)
            family = record.get("variationParentTypeID", record["_key"])
            item.properties.add(("use", f"version of {family}"))
            item.properties |= {(name, str(record[field])) for name, field in (("kind", "marketGroupID"), ("slot", "groupID"), ("topic", "metaGroupID"))
                                if record.get(field) is not None}
    recipes: Recipes = []
    for record in sources.lines(archive, "blueprints.jsonl"):
        blueprint = str(record["_key"])
        manufacturing = record["activities"].get("manufacturing", {})
        used = [key for key in [blueprint, *(str(material["typeID"]) for material in manufacturing.get("materials", []))] if key in items]
        recipes += [(used, str(product["typeID"])) for product in manufacturing.get("products", []) if str(product["typeID"]) in items]
    for item in items.values():
        item.family = item.name
    add_name_properties(items)
    return combine(items, find_same_kind(items), find_materials_and_products(items, recipes))


def relate_guild_wars_2(items: dict[str, Item], sources: Sources) -> Relations:
    address = "https://api.guildwars2.com/v2"

    def read_all(kind: str, keys: list) -> list[dict]:
        batches = in_batches(keys, 200, lambda batch: json.loads(download(f"{address}/{kind}?ids={','.join(map(str, batch))}")))
        return [record for batch in batches for record in batch]

    for record in sources.json("gw2-items.json", lambda: read_all("items", list(items))):
        item, details = items.get(str(record["id"])), record.get("details", {})
        if item:
            item.family = item.name
            item.properties.add(("kind", f"{record['type']} {details.get('type', '')} {details.get('weight_class', '')}"))
            item.properties.add(("topic", record["rarity"]))
    recipes = [
        ([str(used["item_id"]) for used in record["ingredients"] if str(used.get("item_id", used.get("id"))) in items], str(record["output_item_id"]))
        for record in sources.json("gw2-recipes.json", lambda: read_all("recipes", json.loads(download(f"{address}/recipes"))))
        if str(record["output_item_id"]) in items]
    add_name_properties(items)
    return combine(items, find_same_kind(items), find_materials_and_products(items, recipes))


def relate_rust(items: dict[str, Item], _: Sources) -> Relations:
    """The name of a skin ends with the thing it is for: another hoodie for a hoodie."""
    def last_words(item: Item, count: int) -> str:
        return " ".join(item.name.lower().split()[-count:])

    counts = [collections.Counter(last_words(item, count) for item in items.values()) for count in (1, 2)]
    groups = collections.defaultdict(list)
    kinds = {}
    for key, item in items.items():
        two, one = last_words(item, 2), last_words(item, 1)
        kinds[key] = two if counts[1][two] >= STORED_ITEMS and len(item.name.split()) > 2 else one
        groups[kinds[key]].append(key)
    return {key: [("K", nearest_in_price(items, key, groups[kind]))] for key, kind in kinds.items() if len(groups[kind]) > SHOWN_ITEMS}


def relate_counter_strike_2(items: dict[str, Item], _: Sources) -> Relations:
    """
    Stickers and patches: other versions of the same player or team, then the same event and finish. Cases: the cases released next to
    it. Capsules and packages: the same event. Skins, knives and the rest have their weapon and collection in the database.
    """
    subjects, events, containers = (collections.defaultdict(list) for _ in range(3))
    places: dict[str, tuple] = {}
    for key, item in items.items():
        parts = [part.strip() for part in item.name.split(" | ")]
        if key.startswith(("sticker-", "patch-")):
            subject, _, finish = parts[1].partition(" (")
            event = parts[2] if len(parts) > 2 else ""
            places[key] = (parts[0], subject.lower()), (parts[0], event, finish.split(",")[0].rstrip(")"))
            subjects[places[key][0]].append(key)
            events[places[key][1]].append(key)
        elif key.startswith("crate-"):
            places[key] = (container_kind(item.name),)
            containers[places[key]].append(key)

    relations: Relations = {}
    for key, place in places.items():
        if key.startswith("crate-"):
            chosen = nearest_containers(items, key, containers[place])
        else:
            same_subject = nearest_in_price(items, key, subjects[place[0]])[:SHOWN_ITEMS // 2]
            chosen = same_subject + nearest_in_price(items, key, [other for other in events[place[1]] if other not in same_subject])
        if len(chosen) > 1:
            relations[key] = [("K", chosen[:STORED_ITEMS])]
    return relations


def container_kind(name: str) -> str:
    for kind in ("Souvenir Package", "Autograph Capsule", "Music Kit Box", "Capsule", "Pin", "Patch Pack", "Graffiti Box", "Case", "Terminal"):
        if kind in name:
            return kind
    return "Capsule" if re.search(r"Challengers|Legends|Contenders|Champions", name) else "Souvenir Package" if name.endswith("Package") else "Collection"


def nearest_containers(items: dict[str, Item], key: str, keys: list[str]) -> list[str]:
    """Those of the same event first, then those the game got next to it, by their number."""
    def event(other: str) -> str:
        found = re.search(r"[A-Z][\w-]+ (?:[A-Z]\w+ )?20\d\d", items[other].name)
        return " ".join(found[0].split()[-2:]) if found else ""

    def number(other: str) -> int:
        return int(re.search(r"\d+", other)[0])

    return sorted(
        (other for other in keys if other != key and items[other].price),
        key=lambda other: (event(other) != event(key), abs(number(other) - number(key)), other))[:STORED_ITEMS]


def nearest_in_price(items: dict[str, Item], key: str, keys: list[str]) -> list[str]:
    price = items[key].price
    priced = [other for other in keys if other != key and items[other].price]
    return sorted(priced, key=lambda other: (abs(math.log(items[other].price / price)) if price else 0, other))[:STORED_ITEMS]


GAMES = {
    "osrs": relate_old_school_runescape,
    "cs2": relate_counter_strike_2,
    "rs3": relate_runescape_3,
    "eve": relate_eve_online,
    "gw2": relate_guild_wars_2,
    "rust": relate_rust,
}


def main() -> None:
    if len(sys.argv) < 3 or set(sys.argv[3:]) - GAMES.keys():
        sys.exit(__doc__)
    folder = pathlib.Path(sys.argv[2])
    folder.mkdir(parents=True, exist_ok=True)
    catalogue = collections.defaultdict(dict)
    for line in pathlib.Path(sys.argv[1]).read_text(encoding="utf-8").splitlines():
        game, key, name, price = line.split("\t")[:4]
        catalogue[game][key] = Item(key, name, None if price == "NULL" else float(price))

    TARGET.mkdir(parents=True, exist_ok=True)
    for game in sys.argv[3:] or GAMES:
        items = catalogue[game]
        relations = GAMES[game](items, Sources(folder))
        lines = ["|".join([key, *(part for letter, keys in relations[key] for part in (letter, ";".join(keys)))]) for key in sorted(relations)]
        (TARGET / f"{game}.txt").write_text("\n".join(lines) + "\n", encoding="utf-8", newline="\n")
        print(f"{game}: {len(relations)} of {len(items)} items")


if __name__ == "__main__":
    main()
