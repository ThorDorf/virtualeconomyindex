#!/usr/bin/env python3
"""Fills "Picture" in Ingestion.Game.HypixelSkyBlock.json with the items whose picture the icon service has.

Run it after items were added to the list: python3 infrastructure/hypixel_skyblock_pictures.py
An item the service does not know, or shows as a plain sheet of paper, gets none: the page then shows its name.
"""
import concurrent.futures
import hashlib
import json
import pathlib
import re
import urllib.error
import urllib.request

SETTINGS = pathlib.Path(__file__).parent.parent / "site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Game.HypixelSkyBlock.json"
ADDRESS = "https://sky.coflnet.com/static/icon/"
STAND_IN = "BOWL_OF_FRESH_AIR"
REAL_PAPER = "ENCHANTED_PAPER"


def fetch(identifier):
    request = urllib.request.Request(ADDRESS + identifier, headers={"User-Agent": "Mozilla/5.0 (compatible; item pictures)"})
    try:
        with urllib.request.urlopen(request, timeout=20) as answer:
            return hashlib.sha256(answer.read()).hexdigest()
    except urllib.error.URLError:
        return None


def main():
    text = re.sub(r', "Picture": "[^"]*"', "", SETTINGS.read_text(encoding="utf-8"))
    identifiers = list(json.loads(text)["CatalogueImport"]["HypixelSkyBlock"]["Items"])
    with concurrent.futures.ThreadPoolExecutor(8) as pool:
        pictures = dict(zip(identifiers, pool.map(fetch, identifiers)))
    stand_in = pictures.get(STAND_IN)
    known = {name for name, picture in pictures.items() if picture and (picture != stand_in or name == REAL_PAPER)}

    def add(line):
        return f'{line[0][:-2]}, "Picture": "{line[1]}" }}' if line[1] in known else line[0]

    SETTINGS.write_text(re.sub(r'"([^"]+)": \{ "Name": [^\n]*? \}', add, text), encoding="utf-8")
    print(f"{len(known)} of {len(identifiers)} items have a picture.")


if __name__ == "__main__":
    main()
