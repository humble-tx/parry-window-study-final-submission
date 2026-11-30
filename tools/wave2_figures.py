"""Thesis figures for wave 2 (v20 study page). Static SVG, editable in Figma; no third-party packages.
Input: data/web (split sessions) via the same rules as tools/wave2_rounds.py:
  my own nicknames left out; interrupted rounds (longest frame > 1000 ms) left out; study rounds only;
  timing uses normal attacks and the guard press nearest each impact within +-250 ms (presses.csv).
Participants appear as codes P01.. in order of their first session (codes once given are kept); the code table is written to
data/web/_codes_wave2.txt (data/web is never committed).
Output: docs/figures/wave2/wave2_fig1_timing_vs_mashing.svg, wave2_fig2_startup.svg, wave2_fig3_feelings.svg,
        docs/figures/wave2/wave2_participants.csv
Usage: py -3 -I tools/wave2_figures.py"""
import csv, glob, os, re, statistics as st, collections

ROOT = r"D:\game\ParryPapi\data\web"
OUT = r"D:\game\ParryPapi\docs\figures\wave2"
AIM = 250
LEVEL = {"narrow": 30, "medium": 60, "wide": 120}
LV_NAME = {30: "narrow ±30 ms", 60: "medium ±60 ms", 120: "wide ±120 ms"}
FONT = 'system-ui, -apple-system, "Segoe UI", sans-serif'
SURF, INK, INK2, MUTED, GRID, AXIS, S1 = "#fcfcfb", "#0b0b0b", "#52514e", "#898781", "#e1e0d9", "#c3c2b7", "#2a78d6"


def read(p):
    with open(p, encoding="utf-8-sig", newline="") as f:
        return list(csv.DictReader(f))


# ------------------------------------------------------------------ load
sessions = []
for d in sorted(glob.glob(os.path.join(ROOT, "session_*"))):
    m = re.match(r"session_(\d{8}_\d{6})_(.+?)_v(20[\d.]*)", os.path.basename(d))
    if m and m.group(2) != "xu" and not m.group(2).startswith("dev-"):
        sessions.append((m.group(1), m.group(2), d))
first = {}
for stamp, nick, _ in sessions:
    first.setdefault(nick, stamp)
# codes already given stay fixed (the thesis cites them); new nicknames get the next codes in order of first session
code, cpath = {}, os.path.join(ROOT, "_codes_wave2.txt")
if os.path.exists(cpath):
    for ln in open(cpath, encoding="utf-8").read().split("\n"):
        if "\t" in ln:
            c, n = ln.strip().split("\t")
            code[n] = c
for n in sorted(first, key=first.get):
    if n not in code:
        code[n] = f"P{len(code) + 1:02d}"
with open(os.path.join(ROOT, "_codes_wave2.txt"), "w", encoding="utf-8") as f:
    f.write("\n".join(f"{c}\t{n}" for n, c in code.items()))

rounds = []          # one dict per clean study round
part = collections.defaultdict(lambda: dict(order=set(), done=set(), interrupted=set(), pref=""))
for stamp, nick, d in sessions:
    if not os.path.exists(os.path.join(d, "ratings.csv")):
        continue
    A, P, E, R = (read(os.path.join(d, f)) for f in ("attacks.csv", "presses.csv", "events.csv", "ratings.csv"))
    mf = {}
    for e in E:
        if e["event"] == "block_end":
            x = re.search(r"max_frame_ms=([\d.]+)", e["detail"])
            mf[e["block"]] = float(x.group(1)) if x else 0.0
    for r in R:
        if r.get("mode") != "study" or not r.get("study_round"):
            continue
        c, b, k = code[nick], r["block"], int(r["study_round"])
        part[c]["order"].add(r["order"])
        part[c]["done"].add(k)
        if r.get("preference"):
            part[c]["pref"] = {"1": "narrow", "2": "medium", "3": "wide"}.get(r["preference"], "")
        if mf.get(b, 0) > 1000:
            part[c]["interrupted"].add(k)
            continue
        normal = {a["attack_idx"]: float(a["startup_s"]) for a in A if a["block"] == b and a["kind"] == "normal"}
        gp = [p for p in P if p["block"] == b and p["key"] == "guard" and p["action"] == "down"]
        near = {}
        for p in gp:
            i = p["ref_attack_idx"]
            if i in normal and p["offset_ms"] != "":
                o = float(p["offset_ms"])
                if i not in near or abs(o) < abs(near[i]):
                    near[i] = o
        pts = [(normal[i], o) for i, o in near.items() if abs(o) <= AIM]
        rounds.append(dict(code=c, round=k, level=LEVEL[r["condition"]], pts=pts,
                           bias=st.median([o for _, o in pts]),
                           mash=100 * sum(1 for p in gp if p["mash_k"] not in ("", "0")) / max(1, len(gp)),
                           frus=int(r["frustration"]), sat=int(r["satisfaction"]), forg=int(r["forgiving"] or 0)))

by = collections.defaultdict(lambda: collections.defaultdict(list))
for r in rounds:
    by[r["code"]][r["level"]].append(r)
full = sorted(c for c, d in by.items() if all(lv in d for lv in (30, 60, 120)))   # clean data at all three levels

with open(os.path.join(OUT, "wave2_participants.csv"), "w", encoding="utf-8-sig", newline="") as f:
    w = csv.writer(f)
    w.writerow(["participant", "order", "study_rounds_done", "interrupted_rounds", "clean_rounds", "in_figures_1_3", "best_window"])
    for c in sorted(code.values()):
        p = part[c]
        clean = len(p["done"] - p["interrupted"])
        w.writerow([c, "/".join(sorted(p["order"])), len(p["done"]), len(p["interrupted"]), clean, "yes" if c in full else "no", p["pref"]])


# ------------------------------------------------------------------ svg helpers
def esc(s):
    return str(s).replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")


def T(x, y, s, size=16, fill=INK2, anchor="start", weight=400):
    return f'<text x="{x:.1f}" y="{y:.1f}" font-size="{size}" fill="{fill}" text-anchor="{anchor}" font-weight="{weight}">{esc(s)}</text>'


def L(x1, y1, x2, y2, stroke=AXIS, w=1, dash=None, op=1):
    d = f' stroke-dasharray="{dash}"' if dash else ""
    return f'<line x1="{x1:.1f}" y1="{y1:.1f}" x2="{x2:.1f}" y2="{y2:.1f}" stroke="{stroke}" stroke-width="{w}" opacity="{op}"{d}/>'


def save(name, W, H, body, title, sub):
    head = [T(30, 42, title, 24, INK, weight=700)] + [T(30, 70 + 22 * i, s, 15, INK2) for i, s in enumerate(sub)]
    svg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}" font-family=\'{FONT}\' role="img" aria-label="{esc(title)}">'
           f'<rect width="{W}" height="{H}" fill="{SURF}"/>' + "".join(head + body) + "</svg>")
    open(os.path.join(OUT, name), "w", encoding="utf-8").write(svg)
    print("wrote", name)


def slope_panel(body, x0, y0, w, h, key, ylo, yhi, ticks, ylab, title, zero=False, fmt="{:g}"):
    """One line per participant across the three levels (mean of that level's clean rounds)."""
    xs = {30: x0 + 70, 60: x0 + 70 + (w - 140) / 2, 120: x0 + w - 70}
    sy = lambda v: y0 + h - (v - ylo) / (yhi - ylo) * h
    body.append(T(x0, y0 - 18, title, 17, INK, weight=700))
    for t in ticks:
        body.append(L(x0 + 30, sy(t), x0 + w, sy(t), INK if (zero and t == 0) else GRID, 1.4 if (zero and t == 0) else 1))
        body.append(T(x0 + 24, sy(t) + 5, fmt.format(t), 13, MUTED, "end"))
    body.append(T(x0 - 6, y0 + h / 2, "", 13))
    for lv, x in xs.items():
        body.append(T(x, y0 + h + 24, LV_NAME[lv], 14, INK2, "middle"))
    body.append(f'<text transform="translate({x0 - 22},{y0 + h / 2}) rotate(-90)" font-size="13" fill="{MUTED}" text-anchor="middle">{esc(ylab)}</text>')
    ends = []
    for c in full:
        vals = {lv: st.mean(r[key] for r in by[c][lv]) for lv in (30, 60, 120)}
        pts = " ".join(f"{xs[lv]:.1f},{sy(vals[lv]):.1f}" for lv in (30, 60, 120))
        body.append(f'<g id="{key}-{c}"><polyline points="{pts}" fill="none" stroke="{INK2}" stroke-width="2" opacity="0.75"/>'
                    + "".join(f'<circle cx="{xs[lv]:.1f}" cy="{sy(vals[lv]):.1f}" r="5" fill="{S1}" stroke="{SURF}" stroke-width="2"/>' for lv in (30, 60, 120))
                    + "</g>")
        ends.append([sy(vals[120]), c])
    ends.sort()
    for i in range(1, len(ends)):                      # keep end labels from overlapping
        ends[i][0] = max(ends[i][0], ends[i - 1][0] + 15)
    over = ends[-1][0] - (y0 + h - 2) if ends else 0  # and inside the plot (above the axis labels)
    if over > 0:
        for e in ends:
            e[0] -= over
        for i in range(len(ends) - 2, -1, -1):
            ends[i][0] = min(ends[i][0], ends[i + 1][0] - 15)
    for yv, c in ends:
        body.append(T(xs[120] + 12, yv + 4, c, 12, INK2))


LV_COL = {30: "#184f95", 60: "#2a78d6", 120: "#86b6ef"}   # ordinal blue ramp: narrow dark -> wide light
LV_DY = {30: -8, 60: 0, 120: 8}                            # small vertical offsets so equal values do not hide each other


def legend(body, x, y):
    for i, lv in enumerate((30, 60, 120)):
        cx = x + i * 150
        body.append(f'<circle cx="{cx}" cy="{y}" r="6" fill="{LV_COL[lv]}" stroke="#184f95" stroke-width="0.8"/>')
        body.append(T(cx + 12, y + 5, LV_NAME[lv], 14, INK2))


def dot_rows(body, x0, y0, w, key, lo, hi, ticks, xlab, title, zero=False, fmt="{:g}", row_h=40):
    """One row per participant; three dots (narrow, medium, wide = mean of that level's clean rounds) on a shared x axis."""
    lx = x0 + 50                                  # plot starts after the participant labels
    sx = lambda v: lx + (v - lo) / (hi - lo) * (w - 50)
    h = row_h * len(full)
    body.append(T(x0, y0 - 18, title, 17, INK, weight=700))
    for tk in ticks:
        body.append(L(sx(tk), y0, sx(tk), y0 + h, INK if (zero and tk == 0) else GRID, 1.4 if (zero and tk == 0) else 1))
        body.append(T(sx(tk), y0 + h + 20, fmt.format(tk), 13, MUTED, "middle"))
    body.append(T(lx + (w - 50) / 2, y0 + h + 42, xlab, 13, MUTED, "middle"))
    for i, c in enumerate(full):
        yc = y0 + row_h * (i + 0.5)
        if i % 2 == 0:
            body.append(f'<rect x="{x0}" y="{yc - row_h / 2:.1f}" width="{w}" height="{row_h}" fill="#f3f2ee" opacity="0.6"/>')
        vals = {lv: st.mean(r[key] for r in by[c][lv]) for lv in (30, 60, 120)}
        g = [f'<g id="{key}-{c}">', T(x0 + 4, yc + 5, c, 14, INK, weight=600),
             L(sx(min(vals.values())), yc, sx(max(vals.values())), yc, AXIS, 2)]
        for lv in (30, 60, 120):
            g.append(f'<circle cx="{sx(vals[lv]):.1f}" cy="{yc + LV_DY[lv]:.1f}" r="6" fill="{LV_COL[lv]}" stroke="#184f95" stroke-width="0.8"/>')
        body += g + ["</g>"]
    return y0 + h


# ------------------------------------------------------------------ fig 1: timing vs mashing
W, H = 1240, 640
body = []
legend(body, 80, 112)
dot_rows(body, 40, 170, 540, "bias", -20, 60, [-20, 0, 20, 40, 60], "median press time vs impact (ms; below 0 = before the impact, above 0 = after)",
         "When they pressed (median, ms)", zero=True, fmt="{:+g}")
dot_rows(body, 660, 170, 540, "mash", 0, 60, [0, 20, 40, 60], "share of presses that were mashing (%)",
         "How often they mashed (%)")
n_mash = sum(1 for c in full if st.mean(r["mash"] for r in by[c][30]) > st.mean(r["mash"] for r in by[c][120]))
body.append(T(30, H - 40, f"Mashing was higher at the narrow than at the wide window for {n_mash} of {len(full)} participants; press timing showed no consistent direction.", 15, INK, weight=600))
body.append(T(30, H - 16, "Each row = one participant; dot = mean of their clean rounds at that window. Nearest press to each normal attack's impact (±250 ms). Mashing = a press within 0.5 s of the previous one.", 12, MUTED))
save("wave2_fig1_timing_vs_mashing.svg", W, H, body, "The window changed how often players pressed, not when",
     ["Wave 2: six window orders, two rounds per window, 100 attacks per round. Participants with clean rounds at all three windows."])

# ------------------------------------------------------------------ fig 2: startup vs press time
people = full   # same participants as figures 1 and 3
cols = 3
pw, ph = 360, 250
rows_n = (len(people) + cols - 1) // cols
W, H = 1300, 150 + rows_n * (ph + 80) + 40
body = []
slopes = []
for i, c in enumerate(people):
    pts = [p for lv in by[c].values() for r in lv for p in r["pts"]]
    cx, cy = 70 + (i % cols) * (pw + 40), 150 + (i // cols) * (ph + 80)
    ax0, ax1, ay0, ay1 = cx + 50, cx + pw, cy + ph - 30, cy + 30
    sx = lambda s: ax0 + (s - 0.4) / (2.1 - 0.4) * (ax1 - ax0)
    sy = lambda o: ay0 - (o + 250) / 500 * (ay0 - ay1)
    g = [f'<g id="startup-{c}">', T(ax0, cy + 14, c, 18, INK, weight=700)]
    for t in (-200, -100, 0, 100, 200):
        g.append(L(ax0, sy(t), ax1, sy(t), INK if t == 0 else GRID, 1.4 if t == 0 else 1))
        g.append(T(ax0 - 8, sy(t) + 5, f"{t:+d}" if t else "0", 12, MUTED, "end"))
    g.append(L(sx(1.25), ay1, sx(1.25), ay0, MUTED, 1.2, "5 4"))
    for s, o in pts:
        g.append(f'<circle cx="{sx(s):.1f}" cy="{sy(o):.1f}" r="2.2" fill="{S1}" opacity="0.25"/>')
    xs, ys = [p[0] for p in pts], [p[1] for p in pts]
    mx, my = st.mean(xs), st.mean(ys)
    b = sum((x - mx) * (y - my) for x, y in pts) / sum((x - mx) ** 2 for x in xs)
    slopes.append(b)
    g.append(L(sx(min(xs)), sy(my + b * (min(xs) - mx)), sx(max(xs)), sy(my + b * (max(xs) - mx)), INK, 3))
    g.append(T(ax1, cy + 14, f"{b:+.0f} ms per extra second", 14, INK, "end", 600))
    for t in (0.5, 1, 1.5, 2):
        g.append(T(sx(t), ay0 + 18, f"{t:g}", 12, MUTED, "middle"))
    g.append(T((ax0 + ax1) / 2, ay0 + 36, "startup length (s)", 13, MUTED, "middle"))
    g.append("</g>")
    body += g
frounds = [r for r in rounds if r["code"] in full]
neg = sum(1 for r in frounds if len(r["pts"]) >= 8 and (lambda xs, ys: sum((x - st.mean(xs)) * (y - st.mean(ys)) for x, y in zip(xs, ys)))([p[0] for p in r["pts"]], [p[1] for p in r["pts"]]) < 0)
body.append(T(30, H - 36, f"Longer startup, earlier press: the trend points down for {sum(b < 0 for b in slopes)} of {len(slopes)} participants and in {neg} of {len(frounds)} clean rounds.", 15, INK, weight=600))
body.append(T(30, H - 14, "Each dot is the nearest press to one normal attack. Black line = trend. Dashed line = the average startup (1.25 s). Below zero = pressed before the impact.", 13, MUTED))
save("wave2_fig2_startup.svg", W, H, body, "Longer startup, earlier press (wave 2)",
     ["All clean study rounds of the participants with clean rounds at all three windows, all windows together."])

# ------------------------------------------------------------------ fig 3: frustration and preferred window
W, H = 1240, 640
body = []
legend(body, 80, 112)
dot_rows(body, 40, 170, 540, "frus", 1, 5, [1, 2, 3, 4, 5], "frustration (1 = none, 5 = a lot)", "Frustration after each round")
cnt = collections.Counter(part[c]["pref"] for c in part if part[c]["pref"] and len(part[c]["done"]) == 6)   # only those who played all six rounds
bx0, by0, bw, bh = 790, 170, 380, 320
body.append(T(bx0 - 60, by0 - 18, "Which window felt best? (after six rounds)", 17, INK, weight=700))
mx = max(cnt.values()) if cnt else 1
for i, lv in enumerate(("narrow", "medium", "wide")):
    y = by0 + 40 + i * 100
    v = cnt.get(lv, 0)
    body.append(T(bx0 - 12, y + 30, lv, 15, INK2, "end"))
    if v:
        body.append(f'<rect x="{bx0}" y="{y + 8}" width="{v / mx * (bw - 60):.1f}" height="36" rx="4" fill="{S1}"/>')
    body.append(T(bx0 + v / mx * (bw - 60) + 10, y + 32, f"{v} {'person' if v == 1 else 'people'}", 15, INK, weight=600))
n_fr = sum(1 for c in full if st.mean(r["frus"] for r in by[c][30]) > st.mean(r["frus"] for r in by[c][120]))
body.append(T(30, H - 40, f"Frustration was higher at the narrow than at the wide window for {n_fr} of {len(full)} participants; " + (f"{cnt.get('narrow', 0)} of {sum(cnt.values())} chose the narrow window as the best." if cnt.get('narrow') else "nobody chose the narrow window as the best."), 15, INK, weight=600))
body.append(T(30, H - 16, "Left: one row per participant; each dot is the mean of their clean rounds at that window. Right: everyone who played all six rounds and answered the last question.", 13, MUTED))
save("wave2_fig3_feelings.svg", W, H, body, "How the windows felt", ["Ratings typed after every round; the window was shown in the menu before each round."])

print("participants in figs 1 and 3:", ", ".join(full))
print("participants in fig 2:", ", ".join(people))
print("preferences:", dict(cnt))
