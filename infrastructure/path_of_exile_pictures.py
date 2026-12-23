#!/usr/bin/env python3
"""Fills in the picture of every item of Path of Exile and Path of Exile 2.

The hourly exchange data names no pictures. Each item of Ingestion.Game.PathOfExile.json and Ingestion.Game.PathOfExile2.json
gets a "Picture": the part of its address after CatalogueImport:<game>:PictureBaseAddress. The path of a picture comes from the
item data of the RePoE export. All divination cards share one icon there, so they get the painting of the card
instead, and the icon only where no painting is found.
Every new address is opened once; an item whose picture does not open gets none and is printed.

Run it after items were added, for a new league for example, then infrastructure/item_picture_colours.py --game-databases:

    python3 infrastructure/path_of_exile_pictures.py
"""

import concurrent.futures
import json
import re
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

SOURCE = Path(__file__).resolve().parent.parent / "site/src"
EXPORT = "https://repoe-fork.github.io/"
CARD_ICON = "Art/2DItems/Divination/InventoryIcon"
CARD_FOLDER = "divination-card/"
GAMES = {"PathOfExile": ("", ".png"), "PathOfExile2": ("poe2/", ".webp")}
PARALLEL_REQUESTS = 6


def open_address(address, method="GET"):
    request = urllib.request.Request(address, headers={"User-Agent": "Mozilla/5.0"}, method=method)
    with urllib.request.urlopen(request, timeout=60) as response:
        return response.read()


def exists(address):
    try:
        open_address(address, "HEAD")
        return True
    except urllib.error.HTTPError as error:
        if error.code in (403, 404):
            return False
        raise


def candidates(identifier, name, art, visual, extension):
    if art != CARD_ICON:
        return [art + extension]
    words = re.findall(r"[A-Za-z0-9]+", name.replace("'", ""))
    names = [identifier.rpartition("/")[2].removeprefix("DivinationCard"), "".join(word[0].upper() + word[1:] for word in words), "".join(words), visual]
    names += [card.removeprefix("The") if card.startswith("The") else "The" + card for card in names]
    return [CARD_FOLDER + card + ".png" for card in dict.fromkeys(names)] + [CARD_ICON + extension]


def main():
    for game, (folder, extension) in GAMES.items():
        base = json.loads((SOURCE / f"VirtualEconomyIndex.Worker/Configuration/Worker.{game}CatalogueImportJob.json").read_text(encoding="utf-8"))
        base = base["CatalogueImport"][game]["PictureBaseAddress"]
        path = SOURCE / f"VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.{game}.json"
        text = path.read_text(encoding="utf-8")
        items = json.loads(text)["CatalogueImport"][game]["Items"]
        export = json.loads(open_address(f"{EXPORT}{folder}base_items.min.json"))

        def find(entry):
            identifier, item = entry
            source = export.get("Metadata/Items/" + identifier)
            if source is None:
                return None
            art = source["visual_identity"]["dds_file"].removesuffix(".dds")
            choices = candidates(identifier, item["Name"], art, source["visual_identity"]["id"], extension)
            if item.get("Picture") in choices and CARD_ICON not in item["Picture"]:
                return item["Picture"]
            return next((choice for choice in choices if exists(base + urllib.parse.quote(choice))), None)

        with concurrent.futures.ThreadPoolExecutor(PARALLEL_REQUESTS) as pool:
            for (identifier, item), picture in zip(items.items(), pool.map(find, items.items())):
                item.pop("Picture", None)
                if picture is None:
                    print(f"{game}: no picture for {item['Name']} ({identifier})")
                else:
                    item["Picture"] = urllib.parse.quote(picture)

        # One item per line, as the file has them.
        def write(line):
            item = items[json.loads(line[2])]
            return line[1] + line[2] + ": { " + ", ".join(f"{json.dumps(key)}: {json.dumps(value, ensure_ascii=False)}" for key, value in item.items()) + " }"

        path.write_text(re.sub(r'^( +)("[^"]+"): \{ "Name".*?\}(?=,?$)', write, text, flags=re.MULTILINE), encoding="utf-8")
        print(f"{game}: {sum('Picture' in item for item in items.values())} of {len(items)} items have a picture.")


if __name__ == "__main__":
    main()
