#!/usr/bin/env python3
"""Works out which skins have which colour, for the loadouts at /cs2/loadouts/ (needs Pillow and numpy).

Reads one line per skin from FILE: slug, name, category, parent category, picture address and lowest price, with tabs, as this gives them:

  SELECT i.slug, i.name, c.slug, COALESCE(p.slug, ''), i.image_source_url, MIN(r.price) FROM items i
  JOIN item_categories c ON c.identifier = i.category_identifier
  LEFT JOIN item_categories p ON p.identifier = c.parent_category_identifier
  JOIN item_variants v ON v.item_identifier = i.identifier AND v.slug IN ('factory-new', 'minimal-wear', 'field-tested', 'standard')
  JOIN reference_prices r ON r.variant_identifier = v.identifier AND r.price > 0 AND r.marketplace_count >= 2
  JOIN games g ON g.identifier = i.game_identifier AND g.slug = 'cs2' GROUP BY i.identifier, c.slug, p.slug;

Downloads each picture once into WORK_FOLDER and writes loadout-skins.json beside the page. Run it again when new skins appear: a skin
without a line is never chosen, which is no error. A colour is an OKLCH hue; a skin scores for the part of its picture near that hue,
less for every other colour. Where too few skins have a colour, plain dark weapons stand in with a match of 0.

Usage: loadout_colours.py FILE WORK_FOLDER
"""

import concurrent.futures
import csv
import json
import re
import sys
import urllib.request
from pathlib import Path

import numpy
from PIL import Image

TARGET = Path(__file__).resolve().parent.parent / "site/src/VirtualEconomyIndex.Web/Pages/Games/Loadout/loadout-skins.json"
HUES = {"red": 20, "orange": 48, "gold": 85, "lime": 122, "green": 158, "blue": 255, "purple": 300, "pink": 350}
NEUTRALS = ("black", "white")
SLOT_OF_PARENT = {"knives": "knife", "gloves": "gloves"}
SLOT_OF_CATEGORY = {"ak-47": "rifle", "awp": "awp", "m4a4": "m4", "m4a1-s": "m4", "desert-eagle": "deagle", "usp-s": "pistol", "glock-18": "pistol"}
SLOTS = ("rifle", "awp", "m4", "knife", "gloves", "deagle", "pistol")
MUST_MATCH = ("knife", "gloves")  # These are left out rather than shown in another colour.
# One picture stands for versions of different colours.
MANY_COLOURS = re.compile("Doppler|Case Hardened|Marble Fade|Heat Treated")
HUE_WIDTH = 17
LEAST_MATCH = 0.008
CHEAP_LIMITS = (1.5, 6, 25)


def measure(path):
    image = Image.open(path).convert("RGBA")
    image = image.crop(image.getchannel("A").point(lambda alpha: 255 * (alpha > 40)).getbbox())
    image.thumbnail((120, 120))
    pixels = numpy.asarray(image).reshape(-1, 4).astype(float)
    colours = pixels[pixels[:, 3] > 200][:, :3] / 255
    linear = numpy.where(colours <= 0.04045, colours / 12.92, ((colours + 0.055) / 1.055) ** 2.4)
    cones = numpy.array([[0.4122214708, 0.5363325363, 0.0514459929], [0.2119034982, 0.6806995451, 0.1073969566], [0.0883024619, 0.2817188376, 0.6299787005]])
    axes = numpy.array([[0.2104542553, 0.793617785, -0.0040720468], [1.9779984951, -2.428592205, 0.4505937099], [0.0259040371, 0.7827717662, -0.808675766]])
    lightness, first, second = (numpy.cbrt(linear @ cones.T) @ axes.T).T
    chroma = numpy.hypot(first, second)
    hue = numpy.degrees(numpy.arctan2(second, first)) % 360
    is_coloured = (chroma > 0.055) & (lightness > 0.25)
    weight = numpy.clip((chroma - 0.04) / 0.08, 0, 1)
    parts = numpy.bincount((hue[is_coloured] // 10).astype(int), weight[is_coloured], 36) / len(colours)
    return parts, float(((chroma < 0.045) & (lightness < 0.42)).mean()), float(((chroma < 0.045) & (lightness > 0.72)).mean())


def score(skin, colour):
    parts, dark, light = skin["measure"]
    if colour == "black":
        return dark - 1.6 * parts.sum() - 1.5 * light
    if colour == "white":
        return light - parts.sum() - 0.2 * dark
    distance = numpy.abs((numpy.arange(36) * 10 + 5 - HUES[colour] + 180) % 360 - 180)
    near = numpy.exp(-((distance / HUE_WIDTH) ** 2))
    return float((parts * near).sum() - 0.6 * (parts * (1 - near)).sum())


def plainness(skin):
    parts, dark, light = skin["measure"]
    return dark - light - 2 * parts.sum()


def choose(skins, slot, colour):
    ranked = sorted(((score(skin, colour), skin) for skin in skins if skin["slot"] == slot), key=lambda pair: -pair[0])
    best = max(ranked[0][0], 0.02)
    if colour not in NEUTRALS:
        plain = [] if slot in MUST_MATCH else sorted((skin for value, skin in ranked if value < LEAST_MATCH), key=lambda skin: -plainness(skin))[:12]
        ranked = [pair for pair in ranked if pair[0] >= LEAST_MATCH] + [(0, skin) for skin in plain]
    good = [pair for pair in ranked if pair[0] >= 0.42 * best and pair[0] > 0.012]
    if len(good) < 6:
        good = ranked[:6]
    chosen = good[:9] + sorted(good[:30], key=lambda pair: pair[1]["price"])[:4]
    if slot not in MUST_MATCH:
        for limit in CHEAP_LIMITS:
            chosen += [pair for pair in ranked if pair[1]["price"] <= limit][:2]
    return {skin["slug"]: round(min(1, max(0, value) / best), 2) for value, skin in chosen}


def main():
    source, folder = Path(sys.argv[1]), Path(sys.argv[2])
    folder.mkdir(parents=True, exist_ok=True)
    skins = []
    with source.open(encoding="utf-8", newline="") as lines:
        for slug, name, category, parent, address, price in csv.reader(lines, delimiter="\t", quoting=csv.QUOTE_NONE):
            slot = SLOT_OF_PARENT.get(parent) or SLOT_OF_CATEGORY.get(category)
            if slot and not MANY_COLOURS.search(name):
                skins.append({"slug": slug, "slot": slot, "address": address, "price": float(price)})

    def fetch(skin):
        path = folder / f"{skin['slug']}.png"
        if not path.exists():
            with urllib.request.urlopen(skin["address"] + "/360fx360f", timeout=30) as answer:
                path.write_bytes(answer.read())
        return path

    with concurrent.futures.ThreadPoolExecutor(8) as executor:
        for skin, path in zip(skins, list(executor.map(fetch, skins))):
            skin["measure"] = measure(path)

    matches = {}
    for colour in (*HUES, *NEUTRALS):
        for slot in SLOTS:
            for slug, match in choose(skins, slot, colour).items():
                matches.setdefault((slot, slug), {})[colour] = match
    rows = [json.dumps({"slug": slug, "slot": slot, "matches": found}) for (slot, slug), found in sorted(matches.items())]
    TARGET.write_text("[\n  " + ",\n  ".join(rows) + "\n]\n", encoding="utf-8")
    print(f"{len(rows)} of {len(skins)} skins written")


if __name__ == "__main__":
    main()
