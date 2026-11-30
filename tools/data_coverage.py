"""How much usable data is there? Per participant and window level: rounds, precise rate, median and SD of press offset.
Usage: python -I tools/data_coverage.py [logs folder] [first session stamp, default 20261126_150000]. Skips tour/autotest, tutorial blocks and rounds with < 60 attacks."""
import csv, glob, os, re, statistics as st, sys, collections
logs = sys.argv[1] if len(sys.argv) > 1 else r"D:\game\ParryPapi\Builds\ParryResearch\ParryLogs"
first = sys.argv[2] if len(sys.argv) > 2 else "20261126_150000"
LV = {"narrow": 30, "medium": 60, "wide": 120}
data = collections.defaultdict(list)  # participant -> [(order, level, n, precise, med, sd, specials)]
for d in sorted(glob.glob(os.path.join(logs, "session_*"))):
    name = os.path.basename(d)
    stamp = name[8:23]
    if stamp < first or "tour" in name or "autotest" in name:
        continue
    p = os.path.join(d, "attacks.csv")
    if not os.path.exists(p):
        continue
    who = name.split("_")[3] if len(name.split("_")) > 3 else "?"
    spec = {}
    ev = os.path.join(d, "events.csv")
    if os.path.exists(ev):
        for r in csv.reader(open(ev, encoding="utf-8-sig")):
            if len(r) > 5 and r[4] == "params":
                m = re.search(r"specials=(\w+)", r[5]); spec[r[0]] = m.group(1) if m else "?"
    blocks = collections.OrderedDict()
    for r in csv.DictReader(open(p, encoding="utf-8-sig")):
        if r["condition"] != "tutorial":
            blocks.setdefault((r["block"], r["condition"]), []).append(r)
    for (b, c), rows in blocks.items():
        acc = [float(r["accepted_offset_ms"]) for r in rows if r["accepted_offset_ms"] != ""]
        if len(rows) < 60 or len(acc) < 30:
            continue
        prec = sum(r["outcome"] == "precise" for r in rows) / len(rows)
        data[who].append((stamp, c, len(rows), prec, st.median(acc), st.pstdev(acc), spec.get(b, "?")))
print("participant  rounds(order: level)  ")
tot = collections.Counter()
for w, rs in data.items():
    print(f"\n{w}: {len(rs)} rounds")
    for s, c, n, pr, med, sd, sp in rs:
        print(f"   {s} {LV[c]:>3} ms  n={n:3d} precise={pr*100:3.0f}%  median={med:6.0f}  sd={sd:5.0f}  specials={sp}")
        tot[c] += 1
print("\nrounds per level (all participants):", {LV[k]: v for k, v in tot.items()})
people_lv = collections.defaultdict(set)
for w, rs in data.items():
    for r in rs: people_lv[w].add(r[1])
print("participants with all three levels:", [w for w, s in people_lv.items() if len(s) == 3])
