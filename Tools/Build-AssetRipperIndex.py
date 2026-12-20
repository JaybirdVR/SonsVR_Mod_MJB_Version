#!/usr/bin/env python3
"""Build a compact, searchable catalog for an AssetRipper exported project."""

import argparse
import hashlib
import os
import re
import sqlite3
import sys
import time
from pathlib import Path

TEXT_EXTENSIONS = {
    ".anim", ".asset", ".controller", ".cs", ".guiskin", ".json", ".lighting",
    ".mat", ".meta", ".overridecontroller", ".physicmaterial", ".prefab", ".shader",
    ".shadervariants", ".terrainlayer", ".txt", ".unity", ".xml",
}
DEFAULT_CONTENT_LIMIT = 512 * 1024
NAME_PATTERN = re.compile(r"^\s*m_Name:\s*(.+?)\s*$", re.MULTILINE)
TYPE_PATTERN = re.compile(r"^([A-Za-z][A-Za-z0-9_]+):\s*$", re.MULTILINE)
SCRIPT_PATTERN = re.compile(r"m_Script: \{fileID: \d+, guid: ([0-9a-f]+), type: \d+\}")


def summarize(text: str) -> str:
    names = NAME_PATTERN.findall(text)
    types = TYPE_PATTERN.findall(text)
    scripts = SCRIPT_PATTERN.findall(text)
    labels = []
    if names:
        labels.append("names=" + " | ".join(names[:30]))
    if types:
        labels.append("types=" + " | ".join(dict.fromkeys(types[:40])))
    if scripts:
        labels.append("script_guids=" + " | ".join(dict.fromkeys(scripts[:20])))
    return "\n".join(labels)


def read_text(path: Path, content_limit: int) -> str:
    if path.stat().st_size > content_limit:
        return ""
    try:
        return path.read_text(encoding="utf-8", errors="replace")
    except OSError:
        return ""


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path, help="AssetRipper ExportedProject directory")
    parser.add_argument("output", type=Path, help="SQLite database path to create")
    parser.add_argument("--content-limit-kib", type=int, default=DEFAULT_CONTENT_LIMIT // 1024,
                        help="Index complete content only for files no larger than this limit (default: 512 KiB)")
    args = parser.parse_args()
    if args.content_limit_kib < 1:
        parser.error("--content-limit-kib must be at least 1")
    content_limit = args.content_limit_kib * 1024
    source = args.source.resolve()
    output = args.output.resolve()
    if not source.is_dir():
        parser.error(f"Source directory does not exist: {source}")
    output.parent.mkdir(parents=True, exist_ok=True)
    if output.exists():
        output.unlink()

    db = sqlite3.connect(output)
    db.executescript("""
        PRAGMA journal_mode = WAL;
        PRAGMA synchronous = NORMAL;
        CREATE TABLE assets (
            id INTEGER PRIMARY KEY,
            relative_path TEXT NOT NULL UNIQUE,
            extension TEXT NOT NULL,
            bytes INTEGER NOT NULL,
            modified_utc INTEGER NOT NULL,
            searchable INTEGER NOT NULL,
            summary TEXT NOT NULL
        );
        CREATE VIRTUAL TABLE asset_text USING fts5(relative_path, summary, content,
            tokenize='unicode61 remove_diacritics 2');
        CREATE INDEX assets_extension_idx ON assets(extension);
    """)

    files = 0
    text_files = 0
    batch_assets = []
    batch_text = []
    started = time.monotonic()
    for path in source.rglob("*"):
        if not path.is_file():
            continue
        files += 1
        stat = path.stat()
        rel = path.relative_to(source).as_posix()
        extension = path.suffix.lower()
        is_text = extension in TEXT_EXTENSIONS and stat.st_size <= content_limit
        content = read_text(path, content_limit) if is_text else ""
        summary = summarize(content) if content else ""
        batch_assets.append((rel, extension, stat.st_size, int(stat.st_mtime), int(bool(content)), summary))
        if content:
            batch_text.append((rel, summary, content))
            text_files += 1
        if len(batch_assets) >= 500:
            db.executemany("INSERT INTO assets(relative_path,extension,bytes,modified_utc,searchable,summary) VALUES(?,?,?,?,?,?)", batch_assets)
            if batch_text:
                db.executemany("INSERT INTO asset_text(relative_path,summary,content) VALUES(?,?,?)", batch_text)
            db.commit()
            batch_assets.clear()
            batch_text.clear()
    if batch_assets:
        db.executemany("INSERT INTO assets(relative_path,extension,bytes,modified_utc,searchable,summary) VALUES(?,?,?,?,?,?)", batch_assets)
        if batch_text:
            db.executemany("INSERT INTO asset_text(relative_path,summary,content) VALUES(?,?,?)", batch_text)
        db.commit()
    db.execute("INSERT INTO asset_text(asset_text) VALUES('optimize')")
    db.execute("CREATE TABLE catalog_info (source_root TEXT, indexed_utc INTEGER, file_count INTEGER, text_file_count INTEGER)")
    db.execute("INSERT INTO catalog_info VALUES (?,?,?,?)", (str(source), int(time.time()), files, text_files))
    db.commit()
    db.close()
    print(f"Indexed {files:,} files ({text_files:,} full-text) in {time.monotonic() - started:.1f}s")
    print(output)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
