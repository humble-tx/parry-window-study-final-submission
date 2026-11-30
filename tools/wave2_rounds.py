"""Wave 2 (v20 study page): one row per participant and study round.
Reads the split web sessions in data/web (see split_web_data.py). Author nicknames (xu, dev-*) are left out.
Timing measures use normal attacks only (red and blue need other inputs) and, for each attack, the guard press nearest to its impact
(from presses.csv) if it lies within +-AIM ms. bias = median offset (negative = early); spread = IQR; late = share after impact.
A round counts as interrupted when its longest frame exceeded 1000 ms (docs/wave2-rules-v20.md).
Writes data/web/_wave2_rounds_by_nickname.csv (nicknames, so outside Git) and prints a summary. Usage: py -3 -I tools/wave2_rounds.py"""
import csv, glob, os, re, statistics as st, collections

ROOT = r"D:\game\ParryPapi\data\web"
OUT = r"D:\game\ParryPapi\data\web\_wave2_rounds_by_nickname.csv"  # has nicknames: kept in data/web, never committed
AIM = 250
LEVEL = {"narrow": 30, "medium": 60, "wide": 120}


def read(p):
    with open(p, encoding="utf-8-sig", newline="") as f:
        return list(csv.DictReader(f))


def slope(xs, ys):
    if len(xs) < 8:
        return None
    mx, my = sum(xs) / len(xs), sum(ys) / len(ys)
    sxx = sum((x - mx) ** 2 for x in xs)
    return None if sxx == 0 else sum((x - mx) * (y - my) for x, y in zip(xs, ys)) / sxx


rows, prefs, orders = [], {}, collections.defaultdict(set)
for d in sorted(glob.glob(os.path.join(ROOT, "session_*"))):
    m = re.match(r"session_(\d{8}_\d{6})_(.+?)_v(20[\d.]*)", os.path.basename(d))
    if not m:
        continue
    stamp, nick, ver = m.groups()
    if nick == "xu" or nick.startswith("dev-") or not os.path.exists(os.path.join(d, "ratings.csv")):
        continue
    A, P, E, R = (read(os.path.join(d, f)) for f in ("attacks.csv", "presses.csv", "events.csv", "ratings.csv"))
    maxframe = {}
    for e in E:
        if e["event"] == "block_end":
            mf = re.search(r"max_frame_ms=([\d.]+)", e["detail"])
            maxframe[e["block"]] = float(mf.group(1)) if mf else 0.0
    for r in R:
        if r.get("mode") != "study" or not r.get("study_round"):
            continue
        b = r["block"]
        orders[nick].add(r["order"])
        if r.get("preference"):
            prefs[nick] = {"1": "narrow", "2": "medium", "3": "wide"}.get(r["preference"], r["preference"])
        att = [a for a in A if a["block"] == b]
        normal = [a for a in att if a["kind"] == "normal"]
        gp = [p for p in P if p["block"] == b and p["key"] == "guard" and p["action"] == "down"]
        # nearest guard press to each normal attack's impact, from the press log. Not the accepted press:
        # a press after the window is never accepted (the attack is a hit), so accepted offsets would drop
        # late presses only for narrow windows and make narrow rounds look early.
        near = {}
        for p in gp:
            if p["ref_attack_idx"] and p["offset_ms"] != "":
                o = float(p["offset_ms"])
                k = p["ref_attack_idx"]
                if k not in near or abs(o) < abs(near[k]):
                    near[k] = o
        aimed = [(near[a["attack_idx"]], float(a["startup_s"])) for a in normal
                 if a["attack_idx"] in near and abs(near[a["attack_idx"]]) <= AIM]
        offs = [o for o, _ in aimed]
        mash = sum(1 for p in gp if p["mash_k"] not in ("", "0"))
        q = st.quantiles(offs, n=4) if len(offs) >= 4 else [float("nan")] * 3
        sl = slope([s for _, s in aimed], offs)
        rows.append(dict(
            nick=nick, session=stamp, order=r["order"], round=int(r["study_round"]), level=LEVEL[r["condition"]],
            attacks=len(att), precise=round(100 * sum(a["outcome"] == "precise" for a in att) / max(1, len(att)), 1),
            hits=sum(a["outcome"] == "hit" for a in att), normal_aimed=len(offs),
            bias=round(st.median(offs), 1) if offs else "", iqr=round(q[2] - q[0], 1) if offs else "",
            late=round(100 * sum(o > 0 for o in offs) / len(offs), 1) if offs else "",
            mash=round(100 * mash / max(1, len(gp)), 1), startup_slope=round(sl, 1) if sl is not None else "",
            interrupted=int(maxframe.get(b, 0) > 1000), max_frame_ms=maxframe.get(b, ""),
            sat=r["satisfaction"], frus=r["frustration"], eng=r["engagement"], forg=r["forgiving"]))

rows.sort(key=lambda x: (x["nick"], x["round"], x["session"]))
os.makedirs(os.path.dirname(OUT), exist_ok=True)
with open(OUT, "w", encoding="utf-8-sig", newline="") as f:
    w = csv.DictWriter(f, fieldnames=list(rows[0].keys()))
    w.writeheader()
    w.writerows(rows)

by = collections.defaultdict(list)
for r in rows:
    by[r["nick"]].append(r)
print(f"{'nick':8} order rounds  per round: level bias/iqr late% precise% int(errupted) ratings s/f/e/forgiving")
for nick, rs in by.items():
    done = sorted({r["round"] for r in rs})
    print(f"{nick:8} {'/'.join(sorted(orders[nick])):5} {len(done)}  pref={prefs.get(nick, '-')}")
    for r in rs:
        print(f"     r{r['round']} ±{r['level']:<3} bias {r['bias']:>6} iqr {r['iqr']:>5} late {r['late']:>5} prec {r['precise']:>5} "
              f"slope {r['startup_slope']:>6} mash {r['mash']:>4} {'INT' if r['interrupted'] else '   '} "
              f"{r['sat']}/{r['frus']}/{r['eng']}/{r['forg']}")
print("written", OUT)
