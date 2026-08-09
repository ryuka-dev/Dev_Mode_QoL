"""Builds Localization/PinyinTable.bin, the han -> pinyin table the mod embeds.

The table is generated from pypinyin's character dictionary, which is itself
derived from the Unicode Han Database (Unihan). Only the main CJK block
U+4E00..U+9FFF is kept: it covers simplified and traditional Chinese, while the
extension blocks hold characters that do not appear in game text.

Readings are stored without tone marks and capped per character, primary
reading first. A syllable spelled with u-umlaut is stored twice, as "lv" and as
"lu", because both spellings are typed in practice.

Usage:

    pip install --target ./pylibs pypinyin
    python Tools/generate_pinyin_table.py

The output is committed, so this only needs to be re-run when the source data or
the format changes. The format is documented in Localization/PinyinTable.cs.
"""
import os
import struct
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "pylibs"))

from pypinyin.constants import PINYIN_DICT
from pypinyin.contrib.tone_convert import to_normal

RANGE_START = 0x4E00
RANGE_END = 0x9FFF
MAX_READINGS = 3

OUTPUT = os.path.join(os.path.dirname(__file__), os.pardir, "Localization", "PinyinTable.bin")


def readings_for(codepoint):
    """Toneless readings for one character, most common first."""
    raw = PINYIN_DICT.get(codepoint)
    if not raw:
        return []

    out = []
    for reading in raw.split(","):
        normal = to_normal(reading)
        if not normal:
            continue
        spellings = (normal, normal.replace("v", "u")) if "v" in normal else (normal,)
        for spelling in spellings:
            if spelling.isascii() and spelling.isalpha() and spelling not in out:
                out.append(spelling)
    return out[:MAX_READINGS]


def main():
    syllables = []
    syllable_id = {}
    entries = []

    for codepoint in range(RANGE_START, RANGE_END + 1):
        ids = []
        for reading in readings_for(codepoint):
            if reading not in syllable_id:
                syllable_id[reading] = len(syllables)
                syllables.append(reading)
            ids.append(syllable_id[reading])
        entries.append(ids)

    joined = "\n".join(syllables).encode("utf-8")

    blob = bytearray()
    blob += struct.pack("<H", len(syllables))
    blob += struct.pack("<I", len(joined))
    blob += joined
    blob += struct.pack("<H", RANGE_START)
    blob += struct.pack("<H", RANGE_END)
    for ids in entries:
        blob.append(len(ids))
        for i in ids:
            blob += struct.pack("<H", i)

    with open(OUTPUT, "wb") as handle:
        handle.write(blob)

    covered = sum(1 for ids in entries if ids)
    print("syllables      :", len(syllables))
    print("code points    :", len(entries))
    print("with a reading :", covered)
    print("total readings :", sum(len(ids) for ids in entries))
    print("bytes          :", len(blob))
    print("written to     :", os.path.normpath(OUTPUT))


main()
