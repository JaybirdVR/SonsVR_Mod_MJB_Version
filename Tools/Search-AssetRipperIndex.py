#!/usr/bin/env python3
"""Search an AssetRipper SQLite catalog created by Build-AssetRipperIndex.py."""

import argparse
import sqlite3
from pathlib import Path


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("database", type=Path)
    parser.add_argument("query", help="FTS5 query, e.g. 'FadeToBlack' or 'm_Name:PauseMenu'")
    parser.add_argument("--limit", type=int, default=25)
    parser.add_argument("--extension", help="Optional extension filter, such as .prefab")
    parser.add_argument("--show", action="store_true", help="Include a short matched content excerpt")
    args = parser.parse_args()
    db = sqlite3.connect(args.database)
    where = "asset_text MATCH ?"
    values = [args.query]
    if args.extension:
        where += " AND a.extension = ?"
        values.append(args.extension.lower())
    values.append(args.limit)
    excerpt = ", snippet(asset_text, 2, '[[', ']]', ' ... ', 20)" if args.show else ""
    rows = db.execute(
        f"SELECT a.relative_path, a.extension, a.bytes, a.summary{excerpt} "
        f"FROM asset_text JOIN assets a ON a.relative_path = asset_text.relative_path "
        f"WHERE {where} ORDER BY bm25(asset_text) LIMIT ?", values).fetchall()
    for row in rows:
        print(f"{row[0]}  [{row[1]}, {row[2]:,} bytes]")
        if row[3]:
            print("  " + row[3].replace("\n", "\n  "))
        if args.show:
            print("  match=" + row[4].replace("\n", " "))
    print(f"{len(rows)} result(s)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
