#!/usr/bin/env python3
"""Summarise results.csv files pulled from the Quest (adb pull) for the user tests.

Usage:  python tools/analyze_results.py results.csv [more.csv ...]

CSV columns (written by PerformanceLogger): session,timestamp,step,event,value,detail
Prints one line per lesson session and the mean/std over all sessions.
"""
import csv
import statistics as st
import sys
from collections import defaultdict

STEPS = ["PickUpWand", "Levitation", "PotionBrewing", "SpellCasting"]


def load(paths):
    sessions = defaultdict(lambda: {"dur": {}, "err": defaultdict(int), "ok": 0, "fail": 0, "total": None})
    for path in paths:
        with open(path, newline="", encoding="utf-8") as f:
            for r in csv.DictReader(f):
                s = sessions[(path, r["session"])]
                ev, step, val = r["event"], r["step"], r["value"]
                if ev == "duration_s":
                    s["dur"][step] = float(val)
                elif ev == "error":
                    s["err"][step] += 1
                elif ev == "gesture_ok":
                    s["ok"] += 1
                elif ev == "gesture_fail":
                    s["fail"] += 1
                elif ev == "total_s":
                    s["total"] = float(val)
    return sessions


def main(paths):
    sessions = load(paths)
    complete = {k: v for k, v in sessions.items() if v["total"] is not None}
    print(f"{len(sessions)} sessions, {len(complete)} completed\n")
    header = "session".ljust(18) + "".join(s[:9].rjust(11) for s in STEPS) + "total_s".rjust(9) + "errors".rjust(8) + "recog".rjust(8)
    print(header)
    rows = []
    for (path, sid), v in sorted(complete.items(), key=lambda kv: kv[0][1]):
        errs = sum(v["err"].values())
        att = v["ok"] + v["fail"]
        rate = v["ok"] / att if att else float("nan")
        rows.append((v, errs, rate))
        print(sid.ljust(18) + "".join(f"{v['dur'].get(s, float('nan')):11.1f}" for s in STEPS) + f"{v['total']:9.1f}{errs:8d}{rate * 100:7.0f}%")
    if len(rows) > 1:
        tot = [r[0]["total"] for r in rows]
        errs = [r[1] for r in rows]
        rate = [r[2] for r in rows if r[2] == r[2]]
        print(f"\nmean total time {st.mean(tot):.1f} s (sd {st.stdev(tot):.1f}), "
              f"mean errors {st.mean(errs):.1f}, mean recognition {100 * st.mean(rate):.0f} %")


if __name__ == "__main__":
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    main(sys.argv[1:])
