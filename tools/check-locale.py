#!/usr/bin/env python3
"""Check translated mod text against English.

Usage: python3 tools/check-locale.py [language ...]   (no argument: every language folder)

For each file a language has under assets/locale/<lang>/ and assets/looks/<lang>/:
- it parses as JSON;
- it has exactly the English file's keys, in the English order (plurals.json is keyed by the
  game's own words in that language, so only its shape is checked);
- each value keeps the English value's {placeholders};
- picture descriptions are lists of non-empty strings;
- the file is written the way the English one is: same indent, UTF-8 characters unescaped,
  one newline at the end.
Warnings (not failures): slashes, and values left identical to the English.
Exit code 1 if any file fails.
"""
import json, re, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PLACEHOLDER = re.compile(r"\{[A-Za-z_][A-Za-z0-9_]*\}")


def indent_of(text):
    m = re.search(r"\n( +)\"", text)
    return len(m.group(1)) if m else 2


def strings(value):
    return value if isinstance(value, list) else [value]


def check_file(en_path, path, failures, warnings):
    en_text = en_path.read_text(encoding="utf-8")
    text = path.read_text(encoding="utf-8")
    en = json.loads(en_text)
    try:
        data = json.loads(text)
    except json.JSONDecodeError as e:
        failures.append(f"{path}: not valid JSON: {e}")
        return
    if not isinstance(data, dict):
        failures.append(f"{path}: not a JSON object")
        return
    looks = "looks" in path.parts
    plurals = path.name == "plurals.json"
    if plurals:
        for k, v in data.items():
            if not isinstance(v, str) or not v.strip():
                failures.append(f"{path}: {k}: plural must be a non-empty string")
    else:
        missing = [k for k in en if k not in data]
        extra = [k for k in data if k not in en]
        if missing:
            failures.append(f"{path}: missing keys: {', '.join(missing[:10])}{' ...' if len(missing) > 10 else ''} ({len(missing)})")
        if extra:
            failures.append(f"{path}: extra keys: {', '.join(extra[:10])}{' ...' if len(extra) > 10 else ''} ({len(extra)})")
        if not missing and not extra and list(data) != list(en):
            failures.append(f"{path}: keys are not in the English order")
        same = 0
        for k, ev in en.items():
            if k not in data:
                continue
            v = data[k]
            if looks:
                if not isinstance(v, list) or not v or not all(isinstance(s, str) and s.strip() for s in v):
                    failures.append(f"{path}: {k}: must be a list of non-empty strings")
                    continue
            elif not isinstance(v, str) or not v.strip():
                failures.append(f"{path}: {k}: must be a non-empty string")
                continue
            ep = sorted(PLACEHOLDER.findall(" ".join(strings(ev))))
            vp = sorted(PLACEHOLDER.findall(" ".join(strings(v))))
            if ep != vp:
                failures.append(f"{path}: {k}: placeholders {ep} became {vp}")
            joined = " ".join(strings(v))
            if "/" in joined and "/" not in " ".join(strings(ev)):
                warnings.append(f"{path}: {k}: has a slash: {joined[:80]}")
            if v == ev:
                same += 1
        if same:
            warnings.append(f"{path}: {same} of {len(en)} values are the same as English")
    expected = json.dumps(data, indent=indent_of(en_text), ensure_ascii=False) + "\n"
    if text != expected:
        failures.append(f"{path}: formatting differs from the English file (indent {indent_of(en_text)}, ensure_ascii off, one final newline)")


def main():
    langs = sys.argv[1:]
    if not langs:
        langs = sorted({p.name for base in ("locale", "looks") for p in (ROOT / "assets" / base).iterdir()
                        if p.is_dir() and p.name != "en"})
    failures, warnings = [], []
    for lang in langs:
        for base in ("locale", "looks"):
            folder = ROOT / "assets" / base / lang
            if not folder.is_dir():
                continue
            for path in sorted(folder.glob("*.json")):
                en_path = ROOT / "assets" / base / "en" / path.name
                if not en_path.exists():
                    failures.append(f"{path}: no English file of that name")
                    continue
                check_file(en_path, path, failures, warnings)
    for w in warnings:
        print("warning: " + w)
    for f in failures:
        print("FAIL: " + f)
    print(f"{len(langs)} language(s) checked, {len(failures)} failure(s), {len(warnings)} warning(s)")
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
