"""Numbers quoted in the thesis for wave 2 (prints only). Same loading rules as wave2_figures.py:
my own sessions out, study rounds only, rounds with a frame over 1000 ms out, codes from data/web/_codes_wave2.txt.
Usage: py -3 -I tools/wave2_stats.py"""
import collections, csv, glob, os, re, statistics as st

ROOT = r"D:\game\ParryPapi\data\web"
AIM = 250
LEVEL = {"narrow": 30, "medium": 60, "wide": 120}


def read(p):
    with open(p, encoding="utf-8-sig", newline="") as f:
        return list(csv.DictReader(f))


code = dict(reversed(l.strip().split("\t")) for l in open(os.path.join(ROOT, "_codes_wave2.txt"), encoding="utf-8") if "\t" in l)
R_ = []   # clean rounds
for d in sorted(glob.glob(os.path.join(ROOT, "session_*"))):
    m = re.match(r"session_(\d{8}_\d{6})_(.+?)_v(20[\d.]*)", os.path.basename(d))
    if not m or m.group(2) == "xu" or m.group(2).startswith("dev-") or not os.path.exists(os.path.join(d, "ratings.csv")):
        continue
    c = code[m.group(2)]
    A, P, E, R = (read(os.path.join(d, f)) for f in ("attacks.csv", "presses.csv", "events.csv", "ratings.csv"))
    mf = {e["block"]: float(re.search(r"max_frame_ms=([\d.]+)", e["detail"]).group(1)) for e in E
          if e["event"] == "block_end" and "max_frame_ms=" in e["detail"]}
    for r in R:
        if r.get("mode") != "study" or not r.get("study_round") or mf.get(r["block"], 0) > 1000:
            continue
        b = r["block"]
        att = [a for a in A if a["block"] == b]
        normal = {a["attack_idx"]: a for a in att if a["kind"] == "normal"}
        gp = [p for p in P if p["block"] == b and p["key"] == "guard" and p["action"] == "down"]
        near = {}
        for p in gp:
            i = p["ref_attack_idx"]
            if i in normal and p["offset_ms"] != "":
                o = float(p["offset_ms"])
                if i not in near or abs(o) < abs(near[i]):
                    near[i] = o
        pts = [(float(normal[i]["startup_s"]), o) for i, o in near.items() if abs(o) <= AIM]
        mash = [p for p in gp if p["mash_k"] not in ("", "0")]
        R_.append(dict(c=c, lv=LEVEL[r["condition"]], pts=pts, att=att, normal=list(normal.values()),
                       bias=st.median(o for _, o in pts), mash=100 * len(mash) / max(1, len(gp)), n_mash=len(mash),
                       mash_after=sum(1 for p in mash if p["offset_ms"] not in ("",) and float(p["offset_ms"]) > 0),
                       mash_ref=sum(1 for p in mash if p["offset_ms"] != ""),
                       prec=100 * sum(a["outcome"] == "precise" for a in att) / len(att),
                       frus=int(r["frustration"]), forg=int(r["forgiving"] or 0)))

by = collections.defaultdict(lambda: collections.defaultdict(list))
for r in R_:
    by[r["c"]][r["lv"]].append(r)
full = sorted(c for c, d in by.items() if all(lv in d for lv in (30, 60, 120)))
F = [r for r in R_ if r["c"] in full]
mean = lambda c, lv, k: st.mean(r[k] for r in by[c][lv])
print("full:", full, "clean rounds:", len(F))
print("mash narrow>wide:", sum(mean(c, 30, "mash") > mean(c, 120, "mash") for c in full), "of", len(full))
for lv in (30, 60, 120):
    rs = [r for r in F if r["lv"] == lv]
    print(f"  level {lv}: mashing presses {sum(r['n_mash'] for r in rs)}, after impact {sum(r['mash_after'] for r in rs)}/{sum(r['mash_ref'] for r in rs)}")
print("bias by participant (narrow, medium, wide):")
for c in full:
    print("  ", c, [round(mean(c, lv, "bias"), 1) for lv in (30, 60, 120)], "wide-narrow", round(mean(c, 120, "bias") - mean(c, 30, "bias"), 1))


def fit(pts):
    xs, ys = [p[0] for p in pts], [p[1] for p in pts]
    mx, my = st.mean(xs), st.mean(ys)
    b = sum((x - mx) * (y - my) for x, y in pts) / sum((x - mx) ** 2 for x in xs)
    return b, mx - my / b


rs8 = [r for r in F if len(r["pts"]) >= 8]
sl = [fit(r["pts"])[0] for r in rs8]
print("round slopes negative:", sum(s < 0 for s in sl), "of", len(rs8), " median slope", round(st.median(sl), 1))
print("participant slope and zero-crossing (s):", [(c, round(fit([p for r in F if r['c'] == c for p in r['pts']])[0]), round(fit([p for r in F if r['c'] == c for p in r['pts']])[1], 2)) for c in full])
allstart = [float(a["startup_s"]) for r in F for a in r["normal"]]
print("mean startup of normal attacks:", round(st.mean(allstart), 2))
for lv in (30, 60, 120):
    a = [x for r in F if r["lv"] == lv for x in r["normal"]]
    def rate(lo, hi):
        s = [x for x in a if lo <= float(x["startup_s"]) < hi]
        return round(100 * sum(x["outcome"] == "precise" for x in s) / max(1, len(s))), len(s)
    print(f"  level {lv}: precise <1 s {rate(0, 1)}, 1-1.5 s {rate(1, 1.5)}, 1.5-2 s {rate(1.5, 2.01)}")
for lv in (30, 60, 120):
    v = [mean(c, lv, "prec") for c in full]
    print(f"precise mean range level {lv}: {min(v):.0f}-{max(v):.0f}")
print("frustration narrow>wide:", [c for c in full if mean(c, 30, "frus") > mean(c, 120, "frus")],
      " equal:", [c for c in full if mean(c, 30, "frus") == mean(c, 120, "frus")])
print("forgiving narrow<wide:", [c for c in full if mean(c, 30, "forg") < mean(c, 120, "forg")],
      " strictly ordered n<m<w:", [c for c in full if mean(c, 30, "forg") < mean(c, 60, "forg") < mean(c, 120, "forg")])
print("forgiving per participant:", {c: [mean(c, lv, "forg") for lv in (30, 60, 120)] for c in full})
