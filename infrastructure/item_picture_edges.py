#!/usr/bin/env python3
"""Finds the edges of the object in Counter-Strike 2 item pictures (needs Pillow and numpy).

A picture is a transparent 4 to 3 box with an object of any size somewhere in it. "Higher or lower" lets the object itself fill
the space (IItemPictureEdges). A browser cannot measure it, because Steam's image host does not allow reading the pixels.
Writes site/src/VirtualEconomyIndex.Web/Features/Images/item-picture-edges.txt. A picture without a line is shown with its margin.

One line per picture: "<first 12 characters of the SHA-256 of the picture key> <left> <top> <right> <bottom>", whole percent of
the box. New lines are added to those in the file.

Usage: item_picture_edges.py ADDRESSES.txt     one picture address per line, as in items.image_source_url
"""

import concurrent.futures
import io
import math
import sys
from pathlib import Path

import numpy
from PIL import Image, PngImagePlugin

from item_picture_colours import KEY_LENGTH, PARALLEL_DOWNLOADS, REPOSITORY, download, key

OUTPUT = REPOSITORY / "site/src/VirtualEconomyIndex.Web/Features/Images/item-picture-edges.txt"
SMALL_SIZE = "/128fx96f"
# Some of the pictures carry long texts, which Pillow refuses otherwise.
PngImagePlugin.MAX_TEXT_CHUNK = 64 * 1024 * 1024
# A pixel this transparent is the glow or shadow around an object, not the object.
VISIBLE_ALPHA = 60


def measure(content):
    alpha = numpy.asarray(Image.open(io.BytesIO(content)).convert("RGBA"))[:, :, 3] >= VISIBLE_ALPHA
    rows, columns = numpy.nonzero(alpha.any(axis=1))[0], numpy.nonzero(alpha.any(axis=0))[0]
    if len(rows) == 0:
        return None
    height, width = alpha.shape
    return (math.floor(100 * columns[0] / width), math.floor(100 * rows[0] / height),
            math.ceil(100 * (columns[-1] + 1) / width), math.ceil(100 * (rows[-1] + 1) / height))


def work(address):
    try:
        return key(address), measure(download(address + SMALL_SIZE))
    except (OSError, ValueError) as error:
        print(f"skipped {address[-40:]}: {error}", file=sys.stderr)
        return key(address), None


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    lines = {}
    if OUTPUT.is_file():
        lines = {line[:KEY_LENGTH]: line for line in OUTPUT.read_text(encoding="ascii").splitlines()}
    addresses = [address for address in Path(sys.argv[1]).read_text(encoding="utf-8").split() if key(address) not in lines]
    with concurrent.futures.ThreadPoolExecutor(PARALLEL_DOWNLOADS) as pool:
        for picture_key, edges in pool.map(work, addresses):
            if edges:
                lines[picture_key] = " ".join([picture_key, *map(str, edges)])
    OUTPUT.write_text("\n".join(sorted(lines.values())) + "\n", encoding="ascii")
    print(f"{len(addresses)} pictures read, {len(lines)} lines in the file.")


if __name__ == "__main__":
    main()
