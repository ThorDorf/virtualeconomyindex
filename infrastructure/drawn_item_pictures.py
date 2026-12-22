#!/usr/bin/env python3
"""Draws our own pictures of items whose publisher has not allowed its pictures: folded paper in one colour, lit from the upper left.

Each shape is a list of flat three-dimensional facets. A facet gets one of seven tones of its colour by the angle between it and
the light, so another angle, colour or shape is a change of numbers here. The files are plain SVG of about 3 KB each, written to
site/src/VirtualEconomyIndex.Web/wwwroot/images/drawn/. Which item has which picture is configuration (CatalogueImport:<game>:Pictures),
the background colour of a picture too (ItemPage:PictureTints).

Usage: drawn_item_pictures.py
"""

import math
from pathlib import Path

OUTPUT = Path(__file__).resolve().parent.parent / "site/src/VirtualEconomyIndex.Web/wwwroot/images/drawn"

RED, YELLOW, BLUE, GREEN, PURPLE, WHITE, BLACK = "#d8232f", "#f2c21a", "#2f62e0", "#1f9a4c", "#8a3bd1", "#eceff3", "#3b3e47"
CREAM, HOLE = "#f4f1ea", "#1b1b20"

LIGHT = (-0.52, 0.48, 0.71)
WIDTH, HEIGHT = 240, 180

# How far each tone, dark to light, goes towards black (below zero) or white.
TONES = (-0.46, -0.32, -0.20, -0.09, 0.0, 0.13, 0.27)


def subtract(a, b):
    return tuple(x - y for x, y in zip(a, b))


def dot(a, b):
    return sum(x * y for x, y in zip(a, b))


def unit(a):
    length = math.sqrt(dot(a, a)) or 1
    return tuple(x / length for x in a)


def normal(points):
    a, b, c = points[0], points[1], points[2]
    if len(points) == 4:
        u, v = subtract(points[2], points[0]), subtract(points[3], points[1])
    else:
        u, v = subtract(b, a), subtract(c, a)
    return unit((u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]))


def turn(point, pitch, roll, yaw=0.0):
    """Turns a point about the upright axis, then towards the viewer (pitch), then in the plane of the picture (roll)."""
    x, y, z = point
    x, z = x * math.cos(yaw) + z * math.sin(yaw), z * math.cos(yaw) - x * math.sin(yaw)
    y, z = y * math.cos(pitch) - z * math.sin(pitch), z * math.cos(pitch) + y * math.sin(pitch)
    return x * math.cos(roll) - y * math.sin(roll), y * math.cos(roll) + x * math.sin(roll), z


# The colour space OKLab, so that the darker tones of a yellow stay yellow.
def to_oklab(colour):
    channels = [int(colour[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    r, g, b = (c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in channels)
    l = (0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b) ** (1 / 3)
    m = (0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b) ** (1 / 3)
    s = (0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b) ** (1 / 3)
    return (0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
            1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
            0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s)


def to_hexadecimal(lab):
    lightness, a, b = lab
    l = (lightness + 0.3963377774 * a + 0.2158037573 * b) ** 3
    m = (lightness - 0.1055613458 * a - 0.0638541728 * b) ** 3
    s = (lightness - 0.0894841775 * a - 1.2914855480 * b) ** 3
    linear = (4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s,
              -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s,
              -0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s)
    channels = (12.92 * c if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055 for c in (min(1, max(0, c)) for c in linear))
    return "#" + "".join(f"{round(c * 255):02x}" for c in channels)


def tone(colour, step):
    amount = TONES[step]
    target = 0.0 if amount < 0 else 1.0
    lightness, a, b = to_oklab(colour)
    share = abs(amount)
    return to_hexadecimal((lightness + (target - lightness) * share, a * (1 - share), b * (1 - share)))


def tube(rings, colour):
    """The outside of a tube through rings of equally many points."""
    count = len(rings[0])
    return [([low[i], low[(i + 1) % count], high[(i + 1) % count], high[i]], colour, False)
            for low, high in zip(rings, rings[1:]) for i in range(count)]


def ring(centre, radius, count, across=(1, 0, 0), along=(0, 0, 1), start=0.0):
    angles = [start - 2 * math.pi * i / count for i in range(count)]
    return [tuple(centre[k] + radius * (math.cos(a) * across[k] + math.sin(a) * along[k]) for k in range(3)) for a in angles]


def party_hat(colour):
    """A crown of 18 pleats with a zigzag upper edge, open at the top, so that its inside shows."""
    count, facets = 18, []

    def point(index, top):
        angle = 2 * math.pi * index / count - 0.10
        peak = index % 2 == 1
        radius = (89 if peak else 70) * (1.13 if top else 1)
        return radius * math.cos(angle), (104 if peak else 50) if top else 0, radius * math.sin(angle)

    for i in range(count):
        facets.append(([point(i + 1, False), point(i, False), point(i, True), point(i + 1, True)], colour, True))
    return facets, (0.27, 0.09)


def santa_hat(colour):
    """A cone that bends over to the right, on a white brim, with a ball at its end."""
    count = 10
    path = [(0, 12, 50), (2, 40, 45), (8, 68, 36), (24, 92, 27), (48, 106, 19), (74, 104, 12), (90, 90, 6)]
    rings = []
    for index, (x, y, radius) in enumerate(path):
        before, after = path[max(index - 1, 0)], path[min(index + 1, len(path) - 1)]
        direction = unit((after[0] - before[0], after[1] - before[1], 0))
        rings.append(ring((x, y, 0), radius, count, (direction[1], -direction[0], 0), start=0.3 + index * math.pi / count))
    facets = tube(rings, colour)
    brim = [ring((0, y, 0), radius, 12, start=0.2 + index * math.pi / 12) for index, (y, radius) in enumerate([(-12, 50), (-7, 62), (8, 63), (17, 48)])]
    facets += tube(brim, CREAM)
    ball = [ring((93, 82 + 17 * math.sin(a), 0), max(17 * math.cos(a), 0.1), 8, start=0.2 + index * math.pi / 8)
            for index, a in enumerate([-math.pi / 2, -0.7, 0, 0.7, math.pi / 2])]
    return facets + tube(ball, CREAM), (0.24, 0.07)


def christmas_cracker(colour):
    """A paper tube, tied near both ends, with two gold bands."""
    profile = [(-104, 31, colour), (-68, 11, colour), (-52, 25, YELLOW), (-40, 26, colour), (40, 26, YELLOW), (52, 25, colour), (68, 11, colour), (104, 31, colour)]
    facets = []
    for index, ((x, radius, _), (next_x, next_radius, _)) in enumerate(zip(profile, profile[1:])):
        shade = profile[index][2]
        facets += [(points, shade, abs(x) == 104 or abs(next_x) == 104) for points, _, _ in tube(
            [ring((x, 0, 0), radius, 10, (0, 1, 0), start=0.1), ring((next_x, 0, 0), next_radius, 10, (0, 1, 0), start=0.1)], shade)]
    return facets, (0.18, 0.30, 0.38)


def halloween_mask(colour):
    """A long paper face of a few folds with eyes and a mouth cut out."""
    # Rows from the forehead to the chin: height, half of the width, how far the middle and the cheek stand out.
    rows = [(84, 26, 6, 0), (62, 52, 20, 8), (30, 60, 28, 16), (-4, 58, 46, 20), (-34, 50, 32, 18), (-62, 34, 24, 10), (-82, 13, 12, 2)]
    shares = [(-1, 0), (-0.52, 1), (0, 2), (0.52, 1), (1, 0)]

    def point(row, share, kind):
        height, half, middle, cheek = row
        return half * share, height, (-14, cheek, middle)[kind]

    facets = []
    for high, low in zip(rows, rows[1:]):
        for left, right in zip(shares, shares[1:]):
            a, b, c, d = point(high, *left), point(low, *left), point(low, *right), point(high, *right)
            facets += [([a, b, c], colour, False), ([a, c, d], colour, False)] if left[0] < 0 else [([a, b, d], colour, False), ([b, c, d], colour, False)]
    front = 60
    eye = [(-40, 34, front), (-24, 12, front), (-9, 20, front)]
    mouth = [(-30, -30, front), (-18, -36, front), (-8, -31, front), (0, -37, front), (8, -31, front), (18, -36, front), (30, -30, front), (17, -54, front), (0, -58, front), (-17, -54, front)]
    facets += [(eye, HOLE, None), ([(-x, y, z) for x, y, z in eye], HOLE, None), (mouth, HOLE, None)]
    return facets, (0.06, 0.05, 0.22)


def draw(name, shape):
    facets, angles = shape
    turned = [([turn(p, *angles) for p in points], colour, kind) for points, colour, kind in facets]
    drawn = []
    for points, colour, kind in turned:
        # kind: None is a hole, True is paper seen from both sides, False is the outside of a closed body.
        if kind is None:
            drawn.append((1e6, points, colour))
            continue
        direction = normal(points)
        depth = sum(p[2] for p in points) / len(points)
        inside = direction[2] < 0
        if inside:
            if kind is False:
                continue
            direction = tuple(-x for x in direction)
        value = (dot(direction, LIGHT) + 0.25) / 1.2
        if kind:
            # An open sheet is thin: light comes through the front, and the back stands in the shade.
            value = value * 0.6 if inside else value * 1.3
        drawn.append((depth, points, tone(colour, min(6, max(0, round(value * 6))))))

    drawn.sort(key=lambda entry: entry[0])
    xs = [p[0] for _, points, _ in drawn for p in points]
    ys = [-p[1] for _, points, _ in drawn for p in points]
    scale = min((WIDTH - 24) / (max(xs) - min(xs)), (HEIGHT - 42) / (max(ys) - min(ys)))
    left = (WIDTH - scale * (max(xs) - min(xs))) / 2 - scale * min(xs)
    top = 18 - scale * min(ys)
    half = scale * (max(xs) - min(xs)) / 2
    paths = "".join(
        f'<path fill="{colour}" stroke="{colour}" d="M'
        + "L".join(f"{left + scale * x:.1f} {top - scale * y:.1f}" for x, y, _ in points) + 'z"/>'
        for _, points, colour in drawn)
    # The one soft shadow it stands in; the rest of the page adds none to an SVG of its own.
    text = (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {WIDTH} {HEIGHT}" stroke-width=".6" stroke-linejoin="round">'
            '<radialGradient id="s"><stop stop-opacity=".32"/><stop offset="1" stop-opacity="0"/></radialGradient>'
            f'<ellipse cx="{WIDTH // 2}" cy="{HEIGHT - 22}" rx="{half:.0f}" ry="16" fill="url(#s)"/>{paths}</svg>\n')
    (OUTPUT / f"{name}.svg").write_text(text, encoding="utf-8")


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    hats = {"red": RED, "yellow": YELLOW, "blue": BLUE, "green": GREEN, "purple": PURPLE, "white": WHITE, "black": BLACK}
    for name, colour in hats.items():
        draw(f"party-hat-{name}", party_hat(colour))
    draw("santa-hat-red", santa_hat(RED))
    draw("santa-hat-black", santa_hat(BLACK))
    draw("christmas-cracker", christmas_cracker(RED))
    for name in ("red", "blue", "green", "yellow"):
        draw(f"halloween-mask-{name}", halloween_mask(hats[name]))


if __name__ == "__main__":
    main()
