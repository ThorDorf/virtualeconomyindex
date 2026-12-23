#!/usr/bin/env python3
"""Writes the price history that was collected in a local database into files that travel with a release.

The site's own import jobs collect the history (docs/tasks/ING-ingestion-and-calculation.md, ING-074): run them against a
local database until they are done, then this script. It writes one file per game, tier and source for
CollectedHistoryLoadJob; CollectedHistoryFile.cs describes the format. Put the files in App_Data/collected-history of the
published site. Never commit them: this repository is public, and a source's own series is not ours to publish (DATA-5).

Each item gets the one source HistoryBackcastJob would use: the first of --sources that has at least half as many days as the
best of them. The best-known items come first: those on --first, then by the value traded in the last 30 days. The first --tier items
of every game are in files whose names start with 1, so that they are loaded before the rest of any game.

Do not make files for Path of Exile and Warframe: their imports ask for whole days and go on after the newest stored day, so an item
that is in the production catalogue but not in the file would never get its past.

Usage: collected_history.py OUTPUT --mysql "docker exec -i CONTAINER mysql -uroot" --game cs2 --database NAME [--database NAME]
           --sources SteamListingHistory,CsFloatHistory [--marketplace SLUG] [--days 365] [--other-days 90] [--full 4000]
The password comes from the environment (MYSQL_PWD), or from the command.
"""

import argparse
import datetime
import gzip
import io
import os
import shlex
import subprocess
from pathlib import Path

FORMAT_NAME = "collected-history-1"
MINIMUM_SHARE_OF_DAYS = 0.5

KEYS_BY_NAME = """
    SELECT variant.identifier, variant.market_hash_name, variant.identifier <=> item.default_variant_identifier,
        EXISTS (SELECT 1 FROM containers AS container WHERE container.item_identifier = item.identifier), item.name
    FROM item_variants AS variant
    JOIN items AS item ON item.identifier = variant.item_identifier
    JOIN games AS game ON game.identifier = variant.game_identifier AND game.slug = '{game}'
    WHERE variant.market_hash_name IS NOT NULL
"""

KEYS_BY_MARKETPLACE = """
    SELECT variant.identifier, MIN(mapping.external_item_identifier), 1, 0, MIN(item.name)
    FROM marketplace_variant_mappings AS mapping
    JOIN marketplaces AS marketplace ON marketplace.identifier = mapping.marketplace_identifier AND marketplace.slug = '{marketplace}'
    JOIN item_variants AS variant ON variant.identifier = mapping.variant_identifier
    JOIN items AS item ON item.identifier = variant.item_identifier
    JOIN games AS game ON game.identifier = variant.game_identifier AND game.slug = '{game}'
    GROUP BY variant.identifier
"""

SERIES = """
    SELECT daily.variant_identifier, daily.source_name, daily.price_date, daily.price_kind, daily.currency_code, daily.price_amount, daily.volume
    FROM source_price_daily AS daily
    JOIN item_variants AS variant ON variant.identifier = daily.variant_identifier
    JOIN games AS game ON game.identifier = variant.game_identifier AND game.slug = '{game}'
    WHERE daily.source_name IN ({sources}) AND daily.price_date >= '{first_day}' AND daily.price_date < '{today}' AND daily.price_amount > 0
    ORDER BY daily.variant_identifier, daily.source_name, daily.price_date, daily.price_kind
"""


def query(arguments, database, statement):
    """The rows of a statement as lists of text; NULL stays the text NULL."""
    command = [*shlex.split(arguments.mysql), "--batch", "--raw", "--quick", "--skip-column-names", "--default-character-set=utf8mb4", database]
    process = subprocess.Popen(command, stdin=subprocess.PIPE, stdout=subprocess.PIPE)
    process.stdin.write(statement.encode())
    process.stdin.close()
    for line in io.TextIOWrapper(process.stdout, encoding="utf-8", newline="\n"):
        yield line.rstrip("\n").split("\t")
    if process.wait() != 0:
        raise SystemExit(f"The query on {database} failed.")


def read_items(arguments, database):
    statement = KEYS_BY_MARKETPLACE if arguments.marketplace else KEYS_BY_NAME
    return {
        int(row[0]): {"key": row[1], "is_default": row[2] == "1", "is_container": row[3] == "1", "name": row[4]}
        for row in query(arguments, database, statement.format(game=arguments.game, marketplace=arguments.marketplace))
    }


def read_series(arguments, database, items, today):
    """Yields (item, source, kind, currency, {day: (price, volume)}) with one price per day."""
    sources = ", ".join(f"'{source}'" for source in arguments.sources)
    first_day = today - datetime.timedelta(days=max(arguments.days, arguments.other_days))
    current, points, about = None, {}, None
    for variant, source, day, kind, currency, price, volume in query(
            arguments, database, SERIES.format(game=arguments.game, sources=sources, first_day=first_day, today=today)):
        if int(variant) not in items:
            continue
        if (variant, source) != current:
            if points:
                yield about, points
            current, points, about = (variant, source), {}, (items[int(variant)], source, kind, currency)
        if kind == about[2]:
            points[datetime.date.fromisoformat(day)] = (price, None if volume == "NULL" else int(volume))
    if points:
        yield about, points


def choose_source(series, sources):
    """The series of the first source with enough days, as HistoryBackcast:MinimumShareOfDaysPercent does."""
    most = max(len(points) for _, points in series.values())
    return next(series[source] for source in sources if source in series and len(series[source][1]) >= most * MINIMUM_SHARE_OF_DAYS)


def format_line(key, points):
    first, last = min(points), max(points)
    values = []
    for offset in range((last - first).days + 1):
        point = points.get(first + datetime.timedelta(days=offset))
        if point is None:
            values.append("")
            continue
        price = point[0].rstrip("0").rstrip(".") if "." in point[0] else point[0]
        values.append(price if point[1] is None else f"{price}:{point[1]}")
    return f"{key}\t{first.isoformat()}\t{','.join(values)}\n"


def traded_value(points, today):
    since = today - datetime.timedelta(days=30)
    return sum(float(price) * (volume or 0) for day, (price, volume) in points.items() if day >= since)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("output", type=Path)
    parser.add_argument("--mysql", required=True, help="the mysql client with its connection options")
    parser.add_argument("--database", action="append", required=True, help="repeat it when sources were collected apart")
    parser.add_argument("--game", required=True)
    parser.add_argument("--sources", required=True, type=lambda text: text.split(","))
    parser.add_argument("--marketplace", help="the marketplace whose item identifiers are the keys; without it the market hash name is")
    parser.add_argument("--days", type=int, default=365)
    parser.add_argument("--other-days", type=int, default=90, help="for variants that are not the main one of their item")
    parser.add_argument("--full", type=int, default=4000, help="this many leading variants keep all --days, main one or not: indexes hold the most traded ones")
    parser.add_argument("--first", type=Path, help="a file with item names that come before all others, one per line")
    parser.add_argument("--tier", type=int, default=1000)
    arguments = parser.parse_args()

    today = datetime.datetime.now(datetime.timezone.utc).date()
    first_names = {name: place for place, name in enumerate(arguments.first.read_text("utf-8").splitlines())} if arguments.first else {}
    by_key = {}
    for database in arguments.database:
        items = read_items(arguments, database)
        for about, points in read_series(arguments, database, items, today):
            item, source = about[0], about[1]
            if points:
                by_key.setdefault(item["key"], {})[source] = (about, points)

    chosen = [choose_source(series, arguments.sources) for series in by_key.values()]
    chosen.sort(key=lambda entry: (
        first_names.get(entry[0][0]["name"], len(first_names)) if entry[0][0]["is_default"] else len(first_names),
        not entry[0][0]["is_container"],
        -traded_value(entry[1], today),
        entry[0][0]["key"]))

    oldest_of_others = today - datetime.timedelta(days=arguments.other_days)
    chosen = [
        (about, points if index < arguments.full or about[0]["is_default"] else {day: point for day, point in points.items() if day >= oldest_of_others})
        for index, (about, points) in enumerate(chosen)
    ]
    chosen = [(about, points) for about, points in chosen if points]

    arguments.output.mkdir(parents=True, exist_ok=True)
    files = {}
    for index, ((item, source, kind, currency), points) in enumerate(chosen):
        tier = 1 if index < arguments.tier else 2
        name = f"{tier}-{arguments.game}-{source}-{kind}.txt.gz"
        if name not in files:
            files[name] = gzip.open(arguments.output / name, "wt", encoding="utf-8", newline="\n", compresslevel=9)
            files[name].write("\t".join([FORMAT_NAME, arguments.game, arguments.marketplace or "", source, kind, currency]) + "\n")
        files[name].write(format_line(item["key"], points))
    for name, file in files.items():
        file.close()
        print(f"{name}: {os.path.getsize(arguments.output / name):,} bytes")
    print(f"{arguments.game}: {len(chosen)} items, {sum(len(points) for _, points in chosen)} days")


if __name__ == "__main__":
    main()
