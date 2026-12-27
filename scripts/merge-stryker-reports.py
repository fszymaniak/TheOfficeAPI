#!/usr/bin/env python3
"""Merge Stryker.NET reports from shards that each mutated different files.

Usage: merge-stryker-reports.py OUTPUT_DIR REPORT_JSON [REPORT_JSON ...]

Each mutation-report.json must have its mutation-report.html next to it. All
shards must run from the same absolute path, because reports use full paths.
Prints the overall mutation score; writes the merged JSON and HTML reports.
"""
import json
import re
import sys
from collections import Counter
from pathlib import Path

REPORT = re.compile(r"(app\.report = )\{.*\}(;)$", re.MULTILINE)


def tested(entry):
    """Rank an entry: files skipped by the shard's filter have nothing tested."""
    active = sum(m["status"] != "Ignored" for m in entry["mutants"])
    return active, entry["language"] != "none"


def merge(reports):
    merged = {**reports[0], "files": {}, "testFiles": {}}
    for report in reports:
        for path, entry in report["files"].items():
            current = merged["files"].get(path)
            if current is None or tested(entry) > tested(current):
                merged["files"][path] = entry
        for path, entry in (report.get("testFiles") or {}).items():
            merged["testFiles"].setdefault(path, entry)
    return merged


def score(report):
    status = Counter(m["status"] for f in report["files"].values() for m in f["mutants"])
    detected = status["Killed"] + status["Timeout"]
    valid = detected + status["Survived"] + status["NoCoverage"]
    return (100 * detected / valid if valid else 0.0), status


def main():
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    output, paths = Path(sys.argv[1]), [Path(p) for p in sys.argv[2:]]
    merged = merge([json.loads(p.read_text(encoding="utf-8-sig")) for p in paths])

    # Escape "<" so that source code in the report cannot close the script tag
    data = json.dumps(merged, ensure_ascii=False, separators=(",", ":"))
    embedded = data.replace("<", "\\u003c")
    template = paths[0].with_suffix(".html").read_text(encoding="utf-8-sig")
    html, count = REPORT.subn(lambda m: m[1] + embedded + m[2], template)
    if count != 1:
        sys.exit("Unexpected Stryker HTML format: cannot find the embedded report")

    output.mkdir(parents=True, exist_ok=True)
    (output / "mutation-report.json").write_text(data, encoding="utf-8")
    (output / "mutation-report.html").write_text(html, encoding="utf-8")
    value, status = score(merged)
    print(f"{value:.2f}% ({', '.join(f'{k}: {v}' for k, v in sorted(status.items()))})")


if __name__ == "__main__":
    main()
