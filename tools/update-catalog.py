#!/usr/bin/env python3
"""Keep assets/catalog.json equal to the community catalog.

The app embeds the catalog's data.json unmodified (CC BY 4.0, see the README):
https://github.com/dminotte/assetto-corsa-rally-catalog

    python tools/update-catalog.py          copy the published data.json over ours
    python tools/update-catalog.py --check  only compare (exit 1 when they differ)

Either way the names that change are listed: the English label (`labels.en`,
else `name`) is what the app shows. A published catalog that lacks one of the
lists the app reads is never copied: ours is kept as it is.
Exit codes: 0 same or updated, 1 differs (--check), 2 cannot fetch or read it,
or it lacks a list the app reads.
Standard library only.
"""

import argparse
import json
import sys
import urllib.request
from pathlib import Path

URL = "https://raw.githubusercontent.com/dminotte/assetto-corsa-rally-catalog/main/data.json"
SCHEMA = 3   # the schema GameCatalog.cs reads
# The lists GameCatalog.cs reads. Without one of them the app has no calendar to
# start a rally from, or checks a rally against no value of the menus.
NEEDED = ("locations", "tracks", "stages", "cars", "serviceZones", "rallyCalendars", "options")
LOCAL = Path(__file__).resolve().parent.parent / "assets" / "catalog.json"


def fetch():
    with urllib.request.urlopen(URL, timeout=30) as response:
        return response.read()


def label(item):
    """The name the app shows, as GameCatalog.Label reads it."""
    labels = item.get("labels")
    if isinstance(labels, dict) and isinstance(labels.get("en"), str):
        return labels["en"]
    return item.get("name")


def changes(old, new):
    """Lines describing what the app would show differently: names, and ids
    added or removed, per list of the catalog."""
    lines = []
    for key, items in new.items():
        if not isinstance(items, list):
            if old.get(key) != items:
                lines.append(f"{key}: {old.get(key)!r} -> {items!r}")
            continue
        before = {i.get("id"): i for i in old.get(key, []) if isinstance(i, dict)}
        after = {i.get("id"): i for i in items if isinstance(i, dict)}
        for id_ in after.keys() - before.keys():
            lines.append(f"{key}/{id_}: added ({label(after[id_])!r})")
        for id_ in before.keys() - after.keys():
            lines.append(f"{key}/{id_}: removed")
        for id_ in after.keys() & before.keys():
            if label(after[id_]) != label(before[id_]):
                lines.append(f"{key}/{id_}: {label(before[id_])!r} -> {label(after[id_])!r}")
    for key in old.keys() - new.keys():
        lines.append(f"{key}: removed")
    return sorted(lines)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--check", action="store_true", help="compare only, write nothing")
    args = parser.parse_args()

    try:
        published = fetch().replace(b"\r\n", b"\n")   # the repo keeps LF
        catalog = json.loads(published.decode("utf-8"))
    except (OSError, ValueError) as error:
        print(f"Cannot read {URL}: {error}", file=sys.stderr)
        return 2
    if catalog.get("schemaVersion") != SCHEMA:
        print(f"The published catalog is schema {catalog.get('schemaVersion')!r}; the app reads schema {SCHEMA}. "
              "Update GameCatalog.cs before the catalog.", file=sys.stderr)
        return 2
    missing = [key for key in NEEDED if not isinstance(catalog.get(key), list) or not catalog[key]]
    if missing:
        print(f"The published catalog lacks {', '.join(missing)}, which the app reads: "
              "assets/catalog.json is kept as it is.", file=sys.stderr)
        return 2

    ours = LOCAL.read_bytes()
    if ours == published:
        print("The catalog is up to date.")
        return 0

    try:
        old = json.loads(ours.decode("utf-8"))
    except ValueError:
        old = {}
    diff = changes(old, catalog)
    print("The published catalog differs from assets/catalog.json.")
    print("\n".join(f"  {line}" for line in diff) if diff else "  (no name changes: labels, aliases or other fields only)")
    if args.check:
        print("Run `python tools/update-catalog.py` to update it.")
        return 1

    LOCAL.write_bytes(published)
    print(f"Updated {LOCAL.relative_to(LOCAL.parent.parent)}. Run the tests: some check names.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
