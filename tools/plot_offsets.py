"""Draws, for each tester, the median press offset (ms before/after impact) round by round.
Round = one block of ~100 attacks (tutorial, tour and autotest sessions excluded; blocks with < 60 attacks or < 40 accepted presses skipped).
Usage: python -I tools/plot_offsets.py [logs folder] [output.svg]
No third-party packages: the SVG is written by hand."""
import csv, glob, os, re, statistics, sys

logs = sys.argv[1] if len(sys.argv) > 1 else r"D:\game\ParryPapi\Builds\ParryResearch\ParryLogs"
out = sys.argv[2] if len(sys.argv) > 2 else r"D:\game\ParryPapi\docs\figures\offset_by_round.svg"
ALIAS = {"自测": "自测", "润数据": "润", "硕哥数据": "硕哥", "姜数据": "姜", "Jiang": "姜", "jin": "金", "xu": "xu"}
COL = {"narrow": "#c0392b", "medium": "#2c7fb8", "wide": "#2e8b57"}
LABEL = {"narrow": "±30", "medium": "±60", "wide": "±120"}


def who(folder):
    m = re.search(r"\((.*)\)", folder)
    tag = m.group(1) if m else folder.split("_")[3] if len(folder.split("_")) > 3 else "?"
    return ALIAS.get(tag, tag)


people = {}
for d in sorted(glob.glob(os.path.join(logs, "session_*"))):
    name = os.path.basename(d)
    if "tour" in name or "autotest" in name or "no-h" in name:
        continue
    p = os.path.join(d, "attacks.csv")
    if not os.path.exists(p):
        continue
    blocks = {}
    for r in csv.DictReader(open(p, encoding="utf-8-sig")):
        if r["condition"] != "tutorial":
            blocks.setdefault((r["block"], r["condition"]), []).append(r)
    for (b, cond), rows in blocks.items():
        acc = [float(r["accepted_offset_ms"]) for r in rows if r["accepted_offset_ms"] != ""]
        if len(rows) < 60 or len(acc) < 40:
            continue
        prec = sum(r["outcome"] == "precise" for r in rows) / len(rows)
        people.setdefault(who(name), []).append((cond, statistics.median(acc), prec))

people = {k: v for k, v in people.items() if len(v) >= 3}
order = sorted(people, key=lambda k: -len(people[k]))
cols = 3
cw, ch = 300, 190
W = cols * cw + 40
rows_n = (len(order) + cols - 1) // cols
H = rows_n * ch + 110
ymin, ymax = -130, 10
s = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}" font-family="sans-serif" font-size="11">',
     f'<rect width="{W}" height="{H}" fill="white"/>',
     f'<text x="20" y="24" font-size="15" font-weight="bold">每位測試者每一輪的「按鍵偏差」中位數 (ms)　Median press offset per round</text>',
     f'<text x="20" y="42" fill="#555">縱軸：0 = 攻擊抵達瞬間；越往下 = 按得越早。一個點 = 一輪（約100次攻擊）。顏色 = 窗口檔位。　y: 0 = impact, lower = earlier</text>']
lx = 20
for c in ("narrow", "medium", "wide"):
    s.append(f'<circle cx="{lx+5}" cy="58" r="5" fill="{COL[c]}"/><text x="{lx+14}" y="62">{LABEL[c]} ms</text>')
    lx += 90
for i, k in enumerate(order):
    gx = 20 + (i % cols) * cw
    gy = 80 + (i // cols) * ch
    pw, ph = cw - 50, ch - 60
    x0, y0 = gx + 36, gy + 18
    n = len(people[k])
    def X(j):
        return x0 + (pw * (j / max(1, n - 1)) if n > 1 else 0)
    def Y(v):
        return y0 + ph * (ymax - max(ymin, min(ymax, v))) / (ymax - ymin)
    s.append(f'<text x="{gx}" y="{gy+8}" font-weight="bold">{k}　（{n} 輪 rounds）</text>')
    s.append(f'<rect x="{x0}" y="{y0}" width="{pw}" height="{ph}" fill="none" stroke="#ccc"/>')
    for v in (0, -30, -60, -90, -120):
        yy = Y(v)
        s.append(f'<line x1="{x0}" y1="{yy:.1f}" x2="{x0+pw}" y2="{yy:.1f}" stroke="{"#888" if v == 0 else "#eee"}"/>')
        s.append(f'<text x="{x0-4}" y="{yy+4:.1f}" text-anchor="end" fill="#777">{v}</text>')
    pts = [(X(j), Y(v[1])) for j, v in enumerate(people[k])]
    s.append('<polyline fill="none" stroke="#bbb" points="' + " ".join(f"{a:.1f},{b:.1f}" for a, b in pts) + '"/>')
    for j, (cond, med, prec) in enumerate(people[k]):
        s.append(f'<circle cx="{pts[j][0]:.1f}" cy="{pts[j][1]:.1f}" r="4.5" fill="{COL[cond]}"><title>round {j+1} {LABEL[cond]}: median {med:.0f} ms, precise {prec*100:.0f}%</title></circle>')
    s.append(f'<text x="{x0+pw/2}" y="{y0+ph+16}" text-anchor="middle" fill="#777">第幾輪 round (1→{n})</text>')
s.append('</svg>')
os.makedirs(os.path.dirname(out), exist_ok=True)
open(out, "w", encoding="utf-8").write("\n".join(s))
print("wrote", out, "players:", {k: len(v) for k, v in people.items()})
