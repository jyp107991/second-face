#!/usr/bin/env python3
"""The app's table of words written from its source, without Unity.

UI/Strings/ui.tsv (key, TAB, English) is the source; the game reads the built table beside it
(UI/Localization/Tables). `Second Face/Build localization` writes the same table in the editor and every app build
does it again; this keeps the committed one in step, so tests and a bare checkout show the words too.

  python3 tools/unity/strings_table.py          write the table
  python3 tools/unity/strings_table.py --check  only say whether it is in step (exit 1 when it is not)

A key keeps its id; a new one takes the next id after the highest; a key gone from the source goes from the table.
"""
import json
import os
import re
import sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "unity", "Assets", "SecondFace", "UI")
SHARED = os.path.join(ROOT, "Localization", "Tables", "UI Shared Data.asset")
TABLE = os.path.join(ROOT, "Localization", "Tables", "UI_en.asset")
SOURCE = os.path.join(ROOT, "Strings", "ui.tsv")
EMPTY = "    m_Metadata:\n      m_Items: []\n"


def read(path):
    with open(path, encoding="utf-8", newline="") as f:
        return f.read()


def write(path, text):
    with open(path + ".tmp", "w", encoding="utf-8", newline="") as f:
        f.write(text)
    os.replace(path + ".tmp", path)


def source():
    rows = {}
    for line in read(SOURCE).splitlines():
        if not line or line.startswith("#"):
            continue
        key, tab, text = line.partition("\t")
        if not tab or not key:
            sys.exit(f"no tab in {line!r}")
        if key != "key":
            rows[key] = text
    return rows


def split(text, head, tail):
    """What stands before the entries, the entries, what follows them."""
    a = text.index(head) + len(head)
    b = text.index(tail, a)
    parts = re.split(r"(?m)^(?=  - m_Id: )", text[a:b])
    if parts[0]:
        sys.exit("the entries do not begin where they should")
    return text[:a], parts[1:], text[b:]


def scalar(raw):
    """A YAML scalar as Unity writes one: plain, 'single' or "double", folded over lines."""
    raw = re.sub(r"[ \t]*\n[ \t]*", " ", raw.strip()) if "\n\n" not in raw else raw.strip()
    if raw.startswith("'"):
        return raw[1:-1].replace("''", "'")
    if raw.startswith('"'):
        body = re.sub(r"\\ ", " ", raw[1:-1])
        body = re.sub(r"\\x([0-9A-Fa-f]{2})", r"\\u00\1", body)
        return json.loads('"' + body + '"')
    return raw


def main():
    rows = source()
    shared, table = read(SHARED), read(TABLE)
    s0, keys, s1 = split(shared, "  m_Entries:\n", "  m_Metadata:\n    m_Items: []\n  m_KeyGenerator:")
    t0, texts, t1 = split(table, "  m_TableData:\n", "  references:\n")
    ids = {re.search(r"m_Key: (.+)", e).group(1): int(re.search(r"m_Id: (\d+)", e).group(1)) for e in keys}
    said = {int(re.search(r"m_Id: (\d+)", e).group(1)): e for e in texts}
    old = {k: scalar(re.search(r"m_Localized: ?(.*?)\n    m_Metadata", said[i], re.S).group(1)) if i in said else None for k, i in ids.items()}
    new, gone = [k for k in rows if k not in ids], [k for k in ids if k not in rows]
    changed = [k for k in rows if k in ids and old[k] != rows[k]]
    print(f"{len(rows)} words; new {len(new)}, changed {len(changed)}, gone {len(gone)}")
    if "--check" in sys.argv:
        for k in new + changed + gone:
            print("  " + k)
        return 1 if new or changed or gone else 0
    top = max(ids.values())
    for k in new:
        top += 1
        ids[k] = top
    order = [k for k in ids if k in rows]
    out_keys = "".join(f"  - m_Id: {ids[k]}\n    m_Key: {k}\n" + EMPTY for k in order)
    out_text = "".join(said[ids[k]] if k not in changed and k not in new else
                       f"  - m_Id: {ids[k]}\n    m_Localized: {json.dumps(rows[k])}\n" + EMPTY for k in order)
    write(SHARED, s0 + out_keys + s1)
    write(TABLE, t0 + out_text + t1)
    return 0


sys.exit(main())
