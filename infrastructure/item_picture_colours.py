#!/usr/bin/env python3
"""Works out the background colour step of every Counter-Strike 2 item picture (needs Pillow and numpy).

Reads the picture addresses from the catalogue files the site imports (Ingestion.ByMykelCatalogue.json), downloads each
picture once in a small size, and writes site/src/VirtualEconomyIndex.Web/Features/Images/item-picture-colours.txt, which
IItemPictureColour reads at start. Run it again when new items appear: an item without a line is neutral, so a missing
line is never an error.

One line per coloured picture: "<first 12 characters of the SHA-256 of the picture key> <step>". The key is the part of
the address after /economy/image/, so another Steam host changes nothing. Step k is the OKLCH
hue 30 * k degrees, plus or minus 15; close to pink the limit moves away from pink, because a pink background suits red and
orange items badly. A grey, black, white or many-coloured picture has no step. An "f" ends the line of a framed picture: a photograph with its
own background, as in Dota 2. A picture with neither has no line.

With --other-games it reads the pictures of the games of Ingestion.Waxpeer.json from Waxpeer's price lists instead, and adds
their lines to the file.

With --game-databases it does the same for the games whose pictures come from the publisher's own pages (RuneScape, Path of
Exile). Such a picture has no Steam key, so the whole address is hashed.

With --addresses it does the same for the pictures in a file with one line per item: the address, a tab and the name, as
SELECT image_source_url, name FROM items gives them. For the games whose item list is read from an interface.

Usage: item_picture_colours.py WORK_FOLDER [--other-games | --game-databases | --addresses FILE] [--contact-sheet FILE.png]
WORK_FOLDER keeps one result per picture, so a stopped run continues where it was.
"""

import argparse
import concurrent.futures
import hashlib
import io
import json
import math
import random
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

import numpy
from PIL import Image, ImageDraw

REPOSITORY = Path(__file__).resolve().parent.parent
CATALOGUE_SETTINGS = REPOSITORY / "site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.ByMykelCatalogue.json"
WAXPEER_SETTINGS = REPOSITORY / "site/src/VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Waxpeer.json"
RUNESCAPE_GAMES = {"RuneScapeWiki": "OldSchoolRuneScape", "RuneScape3Wiki": "RuneScape3"}
OLD_SCHOOL_PICTURE = "/m=itemdb_oldschool/obj_big.gif?id="
OLD_SCHOOL_ICON = "https://static.runelite.net/cache/item/icon/{0}.png"
PATH_OF_EXILE_GAMES = ["PathOfExile", "PathOfExile2"]
USER_AGENT = "item-picture-colours/1.0"
OUTPUT = REPOSITORY / "site/src/VirtualEconomyIndex.Web/Features/Images/item-picture-colours.txt"
CATALOGUE_FILES = ["skins", "crates", "stickers", "agents", "keychains", "keys", "patches", "music_kits", "graffiti"]
STEAM_PICTURE_PATH = "/economy/image/"
SMALL_SIZE = "/96fx96f"
PARALLEL_DOWNLOADS = 6
KEY_LENGTH = 12

# A picture is neutral when too little of it is coloured, or when no single hue stands out. A small but strong accent, such as
# the red lines on a black rifle, counts as coloured.
MINIMUM_COLOUR = 0.018
STRONG_CHROMA = 0.1
MINIMUM_STRONG_PIXELS = 0.01
MINIMUM_SHARE = 0.65

# A picture is framed when it is wide and nearly every pixel between its edges is there; the edges themselves are half transparent.
MINIMUM_FRAMED_PIXELS = 0.89
FRAMED_WIDTH_TO_HEIGHT = 1.4, 1.6

# Within this many degrees of the limit between two steps, one of them pink, the step furthest from pink wins.
PINK_MARGIN = 8


def download(address):
    for attempt in range(4):
        try:
            with urllib.request.urlopen(urllib.request.Request(urllib.parse.quote(address, safe=":/?&=%"), headers={"User-Agent": USER_AGENT}), timeout=30) as response:
                return response.read()
        except urllib.error.HTTPError as error:
            if error.code in (404, 410):
                raise
        except OSError:
            pass
        time.sleep(5 * (attempt + 1))
    raise OSError(f"no answer from {address}")


def read_catalogue():
    """Maps every Steam picture address to the name of its first item. The site shows no pictures of other hosts."""
    settings = json.loads(CATALOGUE_SETTINGS.read_text(encoding="utf-8"))["Connectors"]["ByMykelCatalogue"]
    names = {}
    for name in CATALOGUE_FILES:
        for item in json.loads(download(f"{settings['BaseAddress']}{settings['GitReference']}/{settings['ApiPath']}{name}.json")):
            if STEAM_PICTURE_PATH in (item.get("image") or ""):
                names.setdefault(item["image"], item["name"])
    return names


def read_other_games():
    """The same map for the games besides Counter-Strike 2, with the address form of WaxpeerCatalogueImportJob."""
    settings = json.loads(WAXPEER_SETTINGS.read_text(encoding="utf-8"))["Connectors"]["Waxpeer"]
    names = {}
    for game in settings["Games"].values():
        for item in json.loads(download(f"{settings['BaseAddress']}v1/prices?game={game['SourceGameKey']}"))["items"]:
            before, path, picture = (item.get("img") or "").partition(STEAM_PICTURE_PATH)
            if path:
                address = "https://community.akamai.steamstatic.com" + path + picture.partition("/")[0].partition("?")[0]
                names.setdefault(address, item["name"])
    return names


def read_addresses(file):
    """The same map from a file."""
    return dict(line.split("\t", 1) for line in file.read_text(encoding="utf-8").splitlines())


def read_settings(project, name):
    return json.loads((REPOSITORY / f"site/src/VirtualEconomyIndex.{project}/Configuration/{project}.{name}.json").read_text(encoding="utf-8"))


def read_game_databases():
    """The same map for the games whose catalogue import builds the picture address from its own settings."""
    names = {}
    for connector, game in RUNESCAPE_GAMES.items():
        source = read_settings("Ingestion", connector)["Connectors"][connector]
        pattern = read_settings("Worker", game + "CatalogueImportJob")["CatalogueImport"][game]["PictureAddressPattern"]
        for item in json.loads(download(source["BaseAddress"] + source["MappingPath"])):
            names[pattern.format(item["id"])] = item["name"]
    for game in PATH_OF_EXILE_GAMES:
        base = read_settings("Worker", game + "CatalogueImportJob")["CatalogueImport"][game]["PictureBaseAddress"]
        for item in read_settings("Ingestion", "Game." + game)["CatalogueImport"][game]["Items"].values():
            if "Picture" in item:
                names.setdefault(base + item["Picture"], item["Name"])
    return names


def small(address):
    """The address to measure: Steam's small size, and for Old School RuneScape the same model from a host that answers much faster."""
    if STEAM_PICTURE_PATH in address:
        return address + SMALL_SIZE
    if OLD_SCHOOL_PICTURE in address:
        return OLD_SCHOOL_ICON.format(address.partition(OLD_SCHOOL_PICTURE)[2])
    return address


def oklch(pixels):
    """Returns the lightness, chroma and hue (degrees) of RGB pixels between 0 and 1."""
    linear = numpy.where(pixels <= 0.04045, pixels / 12.92, ((pixels + 0.055) / 1.055) ** 2.4)
    to_cone = numpy.array([[0.4122214708, 0.5363325363, 0.0514459945], [0.2119034982, 0.6806995451, 0.1073969566], [0.0883024619, 0.2817188376, 0.6299787005]])
    to_lab = numpy.array([[0.2104542553, 0.7936177850, -0.0040720468], [1.9779984951, -2.4285922050, 0.4505937099], [0.0259040371, 0.7827717662, -0.8086757660]])
    lab = numpy.cbrt(linear @ to_cone.T) @ to_lab.T
    return lab[:, 0], numpy.hypot(lab[:, 1], lab[:, 2]), numpy.degrees(numpy.arctan2(lab[:, 2], lab[:, 1])) % 360


def measure(content):
    """Returns the main hue, the mean chroma, the part of the colour near that hue, the part of strongly coloured pixels, and whether it is framed."""
    picture = Image.open(io.BytesIO(content)).convert("RGBA")
    picture.thumbnail((96, 96))
    framed = is_framed(numpy.asarray(picture)[:, :, 3])
    pixels = numpy.asarray(picture).reshape(-1, 4) / 255.0
    pixels = pixels[pixels[:, 3] > 0.6][:, :3]
    if len(pixels) == 0:
        return 0.0, 0.0, 0.0, 0.0, framed
    _, chroma, hue = oklch(pixels)
    # Weak colours hardly count: grey metal and wood are nearly always a little warm or cold.
    weight = numpy.where(chroma > 0.04, chroma, 0.0)
    if weight.sum() == 0:
        return 0.0, 0.0, 0.0, 0.0, framed
    histogram, _ = numpy.histogram(hue, bins=72, range=(0, 360), weights=weight)
    around = sum(numpy.roll(histogram, shift) for shift in range(-6, 7))
    centre = (int(around.argmax()) + 0.5) * 5
    distance = numpy.abs((hue - centre + 180) % 360 - 180)
    near = weight * (distance <= 32.5)
    radians = numpy.radians(hue)
    main = math.degrees(math.atan2((near * numpy.sin(radians)).sum(), (near * numpy.cos(radians)).sum())) % 360
    return main, float(weight.sum() / len(pixels)), float(near.sum() / weight.sum()), float((near > STRONG_CHROMA).mean()), framed


def is_framed(alpha):
    rows, columns = numpy.nonzero(alpha.max(axis=1))[0], numpy.nonzero(alpha.max(axis=0))[0]
    if len(rows) == 0:
        return False
    inside = alpha[rows[0]:rows[-1] + 1, columns[0]:columns[-1] + 1]
    narrowest, widest = FRAMED_WIDTH_TO_HEIGHT
    return bool(narrowest <= inside.shape[1] / inside.shape[0] <= widest and (inside > 250).mean() >= MINIMUM_FRAMED_PIXELS)


def step(measurement):
    hue, colour, share, strong, _ = measurement
    if share < MINIMUM_SHARE or (colour < MINIMUM_COLOUR and strong < MINIMUM_STRONG_PIXELS):
        return None
    nearest, below = round(hue / 30) % 12, int(hue // 30)
    neighbours = below, (below + 1) % 12
    from_pink = [min(neighbour, 12 - neighbour) for neighbour in neighbours]
    if min(from_pink) <= 1 and abs(hue % 30 - 15) < PINK_MARGIN:
        return neighbours[from_pink.index(max(from_pink))]
    return nearest


def key(address):
    return hashlib.sha256((address.partition(STEAM_PICTURE_PATH)[2] or address).encode("utf-8")).hexdigest()[:KEY_LENGTH]


def measure_all(folder, addresses):
    results_path = folder / "measurements.jsonl"
    results = {}
    if results_path.is_file():
        for line in results_path.read_text(encoding="utf-8").splitlines():
            address, measurement = json.loads(line)
            results[address] = measurement
    missing = [address for address in addresses if address not in results]
    print(f"{len(addresses)} pictures, {len(missing)} to download.", file=sys.stderr)

    def work(address):
        try:
            return address, measure(download(small(address)))
        except urllib.error.HTTPError as error:
            # The source has no picture of this item, so there is nothing to colour.
            return address, (0.0, 0.0, 0.0, 0.0, False) if error.code in (404, 410) else None
        except (OSError, ValueError) as error:
            print(f"skipped {address[-40:]}: {error}", file=sys.stderr)
            return address, None

    with results_path.open("a", encoding="utf-8") as file, concurrent.futures.ThreadPoolExecutor(PARALLEL_DOWNLOADS) as pool:
        for count, (address, measurement) in enumerate(pool.map(work, missing), 1):
            if measurement is not None:
                results[address] = measurement
                file.write(json.dumps([address, measurement]) + "\n")
                file.flush()
            if count % 1000 == 0:
                print(f"{count} of {len(missing)}", file=sys.stderr)
    return results


def draw_contact_sheet(path, names, results):
    """Draws a sample of pictures on their colour (a mid-tone, not the site's shade), for a check by eye."""
    chosen = random.Random(1).sample(sorted(results), 80)
    sheet = Image.new("RGB", (10 * 150, 8 * 150), "white")
    draw = ImageDraw.Draw(sheet)
    for index, address in enumerate(chosen):
        left, top = index % 10 * 150, index // 10 * 150
        colour_step = step(results[address])
        draw.rectangle((left, top, left + 148, top + 148), fill=(225, 225, 225) if colour_step is None else example_colour(colour_step))
        picture = Image.open(io.BytesIO(download(small(address)))).convert("RGBA")
        picture.thumbnail((110, 110))
        sheet.paste(picture, (left + 20, top + 5), picture)
        hue, colour, share, strong, _ = results[address]
        draw.text((left + 3, top + 122), names[address][:24].encode("ascii", "ignore"), fill="black")
        draw.text((left + 3, top + 135), f"{colour_step} h{hue:.0f} c{colour:.2f} s{share:.2f} p{strong:.2f}", fill="black")
    sheet.save(path)


def example_colour(colour_step):
    lightness, chroma, hue = 0.82, 0.09, math.radians(30 * colour_step)
    a, b = chroma * math.cos(hue), chroma * math.sin(hue)
    cone = [lightness + 0.3963377774 * a + 0.2158037573 * b, lightness - 0.1055613458 * a - 0.0638541728 * b, lightness - 0.0894841775 * a - 1.2914855480 * b]
    long, medium, short = (value ** 3 for value in cone)
    linear = (4.0767416621 * long - 3.3077115913 * medium + 0.2309699292 * short,
              -1.2684380046 * long + 2.6097574011 * medium - 0.3413193965 * short,
              -0.0041960863 * long - 0.7034186147 * medium + 1.7076147010 * short)
    return tuple(round(255 * min(1, max(0, 1.055 * max(value, 0) ** (1 / 2.4) - 0.055))) for value in linear)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("work_folder", type=Path)
    source = parser.add_mutually_exclusive_group()
    source.add_argument("--other-games", action="store_true")
    source.add_argument("--game-databases", action="store_true")
    source.add_argument("--addresses", type=Path)
    parser.add_argument("--contact-sheet", type=Path)
    options = parser.parse_args()
    options.work_folder.mkdir(parents=True, exist_ok=True)

    names = read_other_games() if options.other_games else read_addresses(options.addresses) if options.addresses else read_game_databases() if options.game_databases else read_catalogue()
    results = {address: value for address, value in measure_all(options.work_folder, list(names)).items() if address in names}
    if len(results) < len(names):
        sys.exit(f"{len(names) - len(results)} pictures could not be measured. Run it again; the others are kept.")
    marks = {key(address): ("" if step(value) is None else str(step(value))) + ("f" if value[4] else "") for address, value in results.items()}
    lines = {f"{address_key} {mark}" for address_key, mark in marks.items() if mark}
    if options.other_games or options.game_databases or options.addresses:
        lines |= {line for line in OUTPUT.read_text(encoding="ascii").splitlines() if line.partition(" ")[0] not in marks}
    lines = sorted(lines)
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text("\n".join(lines) + "\n", encoding="ascii")
    print(f"{len(results)} pictures measured, {len(lines)} coloured lines in the file.")
    if options.contact_sheet:
        draw_contact_sheet(options.contact_sheet, names, results)


if __name__ == "__main__":
    main()
