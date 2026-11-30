"""Press timing per participant and window level (post-approval sessions, my own sessions excluded).
bias = median of the press offsets (ms; negative = early); stability (spread) = interquartile range (IQR) of the same offsets, smaller = steadier.
Only the press that was accepted for an attack AND lies within +-AIM ms of the impact counts (earlier or later presses are not aimed at that attack).
Writes docs/figures/press_timing_by_participant.svg and docs/figures/press_timing_table.csv. Participants are shown as codes (P1, P2, ...);
the code table is written to <logs>/_participant_codes.txt (outside Git).
Usage: python -I tools/press_timing.py [logs folder]"""
import csv, glob, os, statistics as st, sys, collections
logs = sys.argv[1] if len(sys.argv) > 1 else r"D:\game\ParryPapi\Builds\ParryResearch\ParryLogs"
outdir = r"D:\game\ParryPapi\docs\figures"
FIRST, AIM = "20261126_150000", 250
LV = {"narrow": 30, "medium": 60, "wide": 120}
COL = {30: "#c0392b", 60: "#2c7fb8", 120: "#2e8b57"}
rounds = collections.defaultdict(list)
for d in sorted(glob.glob(os.path.join(logs, "session_*"))):
    name = os.path.basename(d); stamp = name[8:23]
    parts = name.split("_")
    if stamp < FIRST or "tour" in name or "autotest" in name or len(parts) < 4 or parts[3] == "xu" or parts[3].startswith("dev-"):
        continue
    p = os.path.join(d, "attacks.csv")
    if not os.path.exists(p): continue
    blocks = collections.OrderedDict()
    for r in csv.DictReader(open(p, encoding="utf-8-sig")):
        if r["condition"] != "tutorial":
            blocks.setdefault((r["block"], r["condition"]), []).append(r)
    for (b, c), rows in blocks.items():
        if len(rows) < 60: continue
        offs = [float(r["accepted_offset_ms"]) for r in rows if r["accepted_offset_ms"] != ""]
        aimed = [o for o in offs if abs(o) <= AIM]
        if len(aimed) < 30: continue
        q = st.quantiles(aimed, n=4)
        prec = sum(r["outcome"] == "precise" for r in rows) / len(rows)
        rounds[parts[3]].append(dict(stamp=stamp, level=LV[c], n=len(rows), aimed=len(aimed), prec=prec, bias=st.median(aimed), iqr=q[2] - q[0]))
people = sorted(rounds, key=lambda k: min(r["stamp"] for r in rounds[k]))
code = {w: f"P{i+1}" for i, w in enumerate(people)}
open(os.path.join(logs, "_participant_codes.txt"), "w", encoding="utf-8").write("\n".join(f"{v}\t{k}" for k, v in code.items()))
os.makedirs(outdir, exist_ok=True)
with open(os.path.join(outdir, "press_timing_table.csv"), "w", encoding="utf-8-sig", newline="") as f:
    w = csv.writer(f); w.writerow(["participant", "round_no", "level_ms", "attacks", "aimed_presses", "precise_rate", "bias_ms", "iqr_ms"])
    for k in people:
        for j, r in enumerate(rounds[k]): w.writerow([code[k], j + 1, r["level"], r["n"], r["aimed"], round(r["prec"], 3), round(r["bias"], 1), round(r["iqr"], 1)])
# figure: one panel per participant; x = level, three small series
W, H = 940, 150 * ((len(people) + 2) // 3) + 120
s = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" font-family="sans-serif" font-size="11"><rect width="{W}" height="{H}" fill="white"/>',
     '<text x="20" y="24" font-size="15" font-weight="bold">每位參與者、每個窗口檔位：按鍵偏差與穩定度　Press bias and spread per level</text>',
     f'<text x="20" y="42" fill="#555">點 = 一輪的中位數（0 = 攻擊抵達瞬間，負 = 偏早）；豎線 = 四分位距（越短越穩）。只計抵達前後 {AIM} ms 內的按鍵。　dot = median, bar = IQR</text>']
for i, k in enumerate(people):
    gx, gy = 20 + (i % 3) * 305, 70 + (i // 3) * 150
    x0, y0, pw, ph = gx + 34, gy + 18, 240, 100
    s.append(f'<text x="{gx}" y="{gy+10}" font-weight="bold">{code[k]}（{len(rounds[k])} 輪）</text><rect x="{x0}" y="{y0}" width="{pw}" height="{ph}" fill="none" stroke="#ccc"/>')
    Y = lambda v: y0 + ph * (60 - max(-200, min(60, v))) / 260
    for v in (0, -100, -200):
        s.append(f'<line x1="{x0}" y1="{Y(v):.1f}" x2="{x0+pw}" y2="{Y(v):.1f}" stroke="{"#888" if v==0 else "#eee"}"/><text x="{x0-4}" y="{Y(v)+4:.1f}" text-anchor="end" fill="#777">{v}</text>')
    pos = {30: x0 + pw * 0.2, 60: x0 + pw * 0.5, 120: x0 + pw * 0.8}
    for lv, xx in pos.items():
        s.append(f'<text x="{xx}" y="{y0+ph+14}" text-anchor="middle" fill="{COL[lv]}">±{lv}</text>')
    cnt = collections.Counter()
    for r in rounds[k]:
        cnt[r["level"]] += 1
        xx = pos[r["level"]] + (cnt[r["level"]] - 1) * 9 - 4
        lo, hi = r["bias"] - r["iqr"] / 2, r["bias"] + r["iqr"] / 2
        s.append(f'<line x1="{xx:.1f}" y1="{Y(hi):.1f}" x2="{xx:.1f}" y2="{Y(lo):.1f}" stroke="{COL[r["level"]]}" stroke-width="2" opacity=".5"/><circle cx="{xx:.1f}" cy="{Y(r["bias"]):.1f}" r="4" fill="{COL[r["level"]]}"><title>{r["level"]} ms: bias {r["bias"]:.0f}, IQR {r["iqr"]:.0f}, precise {r["prec"]*100:.0f}%</title></circle>')
s.append("</svg>")
open(os.path.join(outdir, "press_timing_by_participant.svg"), "w", encoding="utf-8").write("\n".join(s))
print("participants:", len(people), "rounds:", sum(len(v) for v in rounds.values()))
by = collections.defaultdict(list)
for k in people:
    for r in rounds[k]: by[r["level"]].append(r)
for lv in (30, 60, 120):
    rs = by[lv]; print(lv, "rounds", len(rs), "median bias", round(st.median(r["bias"] for r in rs)), "median IQR", round(st.median(r["iqr"] for r in rs)))
for k in people:
    print(code[k], [(r["level"], round(r["bias"]), round(r["iqr"])) for r in rounds[k]])
