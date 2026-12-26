#!/usr/bin/env python3
"""Extract the Ship&FleetAdvancedStatus ship-master subset from kc-web master.json.

Usage:
    python tools/extract_ship_master.py <path-to-master.json> <ship_master.json>

Source dataset: https://noro6.net/kc-web-data/master.json
The generated file is embedded into HeavenlyWind.Plugin.Ship&FleetAdvancedStatus.dll.
"""

import json
import sys


FIELDS = (
    ("id", "id", int, 0),
    ("name", "name", str, ""),
    ("type", "type", int, 0),
    ("type2", "type2", int, 0),
    ("ver", "ver", int, 0),
    ("min_asw", "min_asw", int, 0),
    ("max_asw", "asw", int, 0),
    ("anti_air", "anti_air", int, 0),
)


def convert(value, kind, default):
    if value is None:
        return default
    try:
        return kind(value)
    except (TypeError, ValueError):
        return default


def main():
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)

    source = sys.argv[1]
    destination = sys.argv[2] if len(sys.argv) > 2 else "ship_master.json"

    with open(source, encoding="utf-8") as stream:
        master = json.load(stream)

    rows = []
    for ship in master.get("ships", []):
        row = {}
        for output_key, source_key, kind, default in FIELDS:
            row[output_key] = convert(ship.get(source_key), kind, default)
        if row["id"] > 0:
            rows.append(row)

    rows.sort(key=lambda row: row["id"])

    with open(destination, "w", encoding="utf-8", newline="\n") as stream:
        json.dump(rows, stream, ensure_ascii=False, separators=(",", ":"))

    print("wrote %d ships to %s" % (len(rows), destination))


if __name__ == "__main__":
    main()
