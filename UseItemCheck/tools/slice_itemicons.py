#!/usr/bin/env python3
"""Slice common_itemicons.png using the frame JSON supplied by the game server.

Usage:
    python tools/slice_itemicons.py [itemicons.json] [itemicons.png] [output-dir]

Without arguments the files under assets/ are used and PNGs are written to icons/.
The resulting file names are the sprite frame names, for example
common_itemicons_id_1.png.
"""

import json
import sys
from pathlib import Path

from PIL import Image


def main():
    root = Path(__file__).resolve().parent.parent
    json_path = Path(sys.argv[1]) if len(sys.argv) > 1 else root / "assets" / "common_itemicons.json"
    image_path = Path(sys.argv[2]) if len(sys.argv) > 2 else root / "assets" / "common_itemicons.png"
    output_dir = Path(sys.argv[3]) if len(sys.argv) > 3 else root / "icons"

    resource = json.loads(json_path.read_text(encoding="utf-8-sig"))
    frames = resource["frames"]
    output_dir.mkdir(parents=True, exist_ok=True)

    count = 0
    with Image.open(image_path) as image:
        image = image.convert("RGBA")
        for name, entry in frames.items():
            frame = entry["frame"]
            if entry.get("rotated"):
                raise ValueError("rotated sprite frames are not supported: " + name)
            x = int(frame["x"])
            y = int(frame["y"])
            w = int(frame["w"])
            h = int(frame["h"])
            segment = image.crop((x, y, x + w, y + h))
            segment.save(output_dir / (name + ".png"))
            count += 1

    print("Sliced {0} frames into {1}".format(count, output_dir))


if __name__ == "__main__":
    main()
