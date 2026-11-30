# Builds the analysis figures (SVG) from the game logs. No third-party packages.
# Run:  py -3 make_figures.py [output folder]
# Default output: docs/figures/wave1. The poster's figures stay in docs/poster/figures and are not overwritten.
# Wave 1 = every session folder in ParryLogs (the wave-2 web data live in data/web); loose .txt files are my own web-build tests and are skipped.
import csv, os, re, random, math, sys

B = r'D:\game\ParryPapi\Builds\ParryResearch\ParryLogs'
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'figures', 'wave1')
os.makedirs(OUT, exist_ok=True)
NICK = {'润数据': 'jin', '硕哥数据': 'alex', '姜数据': 'Jiang', '自测': 'xu'}

# palette (dataviz reference palette, light mode)
SURF = '#fcfcfb'; INK = '#0b0b0b'; INK2 = '#52514e'; MUTED = '#898781'
GRID = '#e1e0d9'; AXIS = '#c3c2b7'
S1 = '#2a78d6'; S2 = '#eb6834'
WIN_COL = {30: '#184f95', 60: '#2a78d6', 120: '#86b6ef'}   # ordinal blue ramp: narrow dark -> wide light
WIN_NAME = {30: 'narrow ±30 ms', 60: 'medium ±60 ms', 120: 'wide ±120 ms'}
FONT = 'system-ui, -apple-system, "Segoe UI", sans-serif'


def read(p):
    with open(p, encoding='utf-8-sig', newline='') as f:
        return list(csv.DictReader(f))


# ---------------------------------------------------------------- load every full round
sessions = []
for name in os.listdir(B):
    if re.search('tour|autotest|no-h', name):
        continue
    m = re.match(r'session_(\d{8})_(\d{6})', name)
    if not m:
        continue
    who = None
    m2 = re.search(r'_([A-Za-z0-9]+)_v[\d.]+$', name)
    if m2:
        who = m2.group(1)
    else:
        for k, v in NICK.items():
            if k in name:
                who = v
    if not who:
        continue
    mv = re.search(r'_v([\d.]+)$', name)
    ver = 'v' + mv.group(1) if mv else ('v1-4' if m.group(1) < '20261123' else 'v5')
    sessions.append((m.group(1) + m.group(2), who, ver, os.path.join(B, name)))
sessions.sort()

rounds = []
order = {}
for stamp, who, ver, d in sessions:
    af, pf, ef = (os.path.join(d, x) for x in ('attacks.csv', 'presses.csv', 'events.csv'))
    if not (os.path.exists(af) and os.path.exists(pf)):
        continue
    A, P = read(af), read(pf)
    E = read(ef) if os.path.exists(ef) else []
    blocks = {}
    for r in A:
        blocks.setdefault(r['block'], []).append(r)
    for blk in sorted(blocks, key=int):
        g = blocks[blk]
        if g[0]['condition'] == 'tutorial' or len(g) < 90:
            continue
        order[who] = order.get(who, 0) + 1
        par = next((e['detail'] for e in E if e['event'] == 'params' and e['block'] == blk), '')
        st = {r['attack_idx']: float(r['startup_s']) for r in g if r['startup_s']}
        gp = [p for p in P if p['block'] == blk and p['action'] == 'down' and p['key'] == 'guard']
        presses = []
        for p in gp:
            ref = p['ref_attack_idx']
            if ref and ref != '0' and p['offset_ms']:
                presses.append((ref, float(p['offset_ms']), st.get(ref)))
        best = {}
        for ref, o, _ in presses:
            best[ref] = min(best.get(ref, 1e9), abs(o))
        N = len(g)
        mash = sum(1 for p in gp if p['mash_k'] != '' and int(p['mash_k']) >= 1)
        rounds.append(dict(
            who=who, k=order[who], stamp=stamp, ver=ver, win=int(float(g[0]['precise_half_ms'])),
            spec='?' if not par else ('off' if 'specials=off' in par else 'on'),
            wind='?' if not par else ('cont' if 'windup=continuous' in par else 'fixed'),
            N=N, prec=100 * sum(r['outcome'] == 'precise' for r in g) / N,
            best30=100 * sum(1 for v in best.values() if v <= 30) / N,
            mash=100 * mash / max(1, len(gp)), ppa=len(gp) / N,
            deaths=max(int(r['life']) for r in g) - 1,
            presses=presses, session=os.path.basename(d), block=blk))


def slope(xs, ys):
    n = len(xs)
    if n < 8:
        return None
    mx, my = sum(xs) / n, sum(ys) / n
    sxx = sum((x - mx) ** 2 for x in xs)
    if sxx == 0:
        return None
    return sum((x - mx) * (y - my) for x, y in zip(xs, ys)) / sxx, mx, my


for r in rounds:
    pts = [(s, o) for _, o, s in r['presses'] if s is not None and abs(o) < 400]
    res = slope([p[0] for p in pts], [p[1] for p in pts])
    r['slope'] = res[0] if res else None


# ---------------------------------------------------------------- svg helpers
def esc(s):
    return str(s).replace('&', '&amp;').replace('<', '&lt;').replace('>', '&gt;')


def text(x, y, s, size=18, fill=INK2, anchor='start', weight=400, extra=''):
    return f'<text x="{x:.1f}" y="{y:.1f}" font-size="{size}" fill="{fill}" text-anchor="{anchor}" font-weight="{weight}" {extra}>{esc(s)}</text>'


def line(x1, y1, x2, y2, stroke=AXIS, w=1, dash=None, op=1):
    d = f' stroke-dasharray="{dash}"' if dash else ''
    return f'<line x1="{x1:.1f}" y1="{y1:.1f}" x2="{x2:.1f}" y2="{y2:.1f}" stroke="{stroke}" stroke-width="{w}" opacity="{op}"{d}/>'


def save(name, w, h, body, title):
    svg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}" '
           f'font-family=\'{FONT}\' role="img" aria-label="{esc(title)}">'
           f'<rect width="{w}" height="{h}" fill="{SURF}"/>' + ''.join(body) + '</svg>')
    with open(os.path.join(OUT, name), 'w', encoding='utf-8') as f:
        f.write(svg)


def header(body, title, sub, w):
    body.append(text(30, 44, title, 26, INK, weight=700))
    for i, s in enumerate(sub):
        body.append(text(30, 74 + 24 * i, s, 17, INK2))


def legend_windows(body, x, y, wins=(30, 60, 120)):
    for w in wins:
        body.append(f'<circle cx="{x + 8}" cy="{y - 6}" r="8" fill="{WIN_COL[w]}" stroke="{SURF}" stroke-width="2"/>')
        body.append(text(x + 22, y, WIN_NAME[w], 16, INK2))
        x += 175


# ---------------------------------------------------------------- Fig 1: same presses, different target
def fig1():
    rr = [r for r in rounds if r['session'].endswith('alex_v8.7')]
    rr.sort(key=lambda r: r['win'])
    W, H = 1220, 560
    x0, x1 = 210, 930          # -250..+250 ms
    sx = lambda ms: x0 + (ms + 250) / 500 * (x1 - x0)
    body = []
    header(body, 'Same presses, different target',
           ['Every dot is one parry press by one player (alex) in three rounds, same settings, only the parry window changed.',
            'Shaded band = the parry window of that round. Dashed lines = the same ±30 ms ruler in every row.'], W)
    rows_y = [190, 315, 440]
    random.seed(7)
    for r, yc in zip(rr, rows_y):
        h = r['win']
        body.append(f'<rect x="{sx(-h):.1f}" y="{yc - 48}" width="{sx(h) - sx(-h):.1f}" height="96" fill="#dbe8fb" rx="4"/>')
        body.append(text(x0 - 18, yc + 6, WIN_NAME[h], 18, INK, 'end', 600))
        offs = [o for _, o, _ in r['presses'] if abs(o) <= 250]
        for o in offs:
            y = yc + random.uniform(-38, 38)
            c = S1 if abs(o) <= h else '#b4b2aa'
            body.append(f'<circle cx="{sx(o):.1f}" cy="{y:.1f}" r="4.2" fill="{c}" opacity="0.8"/>')
        in30 = 100 * sum(1 for o in offs if abs(o) <= 30) / len(offs)
        body.append(text(x1 + 30, yc - 8, f'precise parries: {r["prec"]:.0f}%', 18, INK, weight=600))
        body.append(text(x1 + 30, yc + 20, f'presses within ±30 ms: {in30:.0f}%', 18, INK2))
    for ms in (-30, 30):
        body.append(line(sx(ms), 130, sx(ms), 495, INK, 1.6, '6 5', 0.8))
    body.append(line(sx(0), 130, sx(0), 495, INK, 1, None, 0.35))
    body.append(line(x0, 505, x1, 505, AXIS, 1.5))
    for t in (-200, -100, 0, 100, 200):
        body.append(line(sx(t), 505, sx(t), 512, AXIS, 1.5))
        body.append(text(sx(t), 532, f'{t:+d}' if t else '0', 16, MUTED, 'middle'))
    body.append(text(sx(0), 552, 'press time relative to impact (ms)   ·   negative = early, positive = late', 16, MUTED, 'middle'))
    body.append(text(sx(0), 125, 'impact', 15, MUTED, 'middle'))
    save('fig1_same_presses_different_target.svg', W, H, body, 'Same presses, different target')


# ---------------------------------------------------------------- Fig 2: first-time player
def fig2():
    rr = sorted([r for r in rounds if r['who'] == 'Wzk'], key=lambda r: r['k'])
    W, H = 900, 520
    px0, px1, py0, py1 = 110, 760, 430, 140      # y: 0..100 %
    xs = [px0 + i * (px1 - px0) / (len(rr) - 1) for i in range(len(rr))]
    sy = lambda v: py0 - v / 100 * (py0 - py1)
    body = []
    header(body, 'A first-time player: success falls, precision rises',
           ['Wzk, three rounds in a row. The window narrowed after round 1,',
            'so fewer presses counted as precise, yet his presses landed closer to the impact each round.'], W)
    for v in (0, 25, 50, 75, 100):
        body.append(line(px0, sy(v), px1, sy(v), GRID, 1))
        body.append(text(px0 - 12, sy(v) + 6, f'{v}%', 16, MUTED, 'end'))
    series = [('precise parries (success)', [r['prec'] for r in rr], S1),
              ('presses within ±30 ms of impact (precision)', [r['best30'] for r in rr], S2)]
    for name, vals, col in series:
        pts = ' '.join(f'{x:.1f},{sy(v):.1f}' for x, v in zip(xs, vals))
        body.append(f'<polyline points="{pts}" fill="none" stroke="{col}" stroke-width="3"/>')
        for i, (x, v) in enumerate(zip(xs, vals)):
            body.append(f'<circle cx="{x:.1f}" cy="{sy(v):.1f}" r="8" fill="{col}" stroke="{SURF}" stroke-width="2"/>')
            if i in (0, len(vals) - 1):
                dy = -16 if (name.startswith('precise') == (i == 0)) else 28
                body.append(text(x, sy(v) + dy, f'{v:.0f}%', 18, INK, 'middle', 700))
    # direct labels beside the first point
    body.append(text(xs[0] + 46, sy(series[0][1][0]) - 14, 'success', 18, INK2, weight=600))
    body.append(text(xs[0] + 46, sy(series[1][1][0]) + 30, 'precision', 18, INK2, weight=600))
    for x, r in zip(xs, rr):
        body.append(text(x, py0 + 30, f'round {r["k"]}', 17, INK, 'middle', 600))
        body.append(text(x, py0 + 52, WIN_NAME[r['win']], 16, MUTED, 'middle'))
    # legend
    lx = 110
    for name, _, col in series:
        body.append(f'<rect x="{lx}" y="{H - 22}" width="22" height="4" fill="{col}" rx="2"/>')
        body.append(text(lx + 30, H - 14, name, 15, INK2))
        lx += 330
    save('fig2_first_time_player.svg', W, H, body, 'A first-time player: success falls, precision rises')


# ---------------------------------------------------------------- small multiples over rounds
PLAYERS = [w for w in dict.fromkeys(r['who'] for r in rounds) if w != 'xu'] + (['xu'] if any(r['who'] == 'xu' for r in rounds) else [])
ROWS = (len(PLAYERS) + 2) // 3


def multiples(name, title, sub, key, ymax, ylab, ticks, note_fn=None):
    W, H = 1240, 160 + ROWS * 310 + 60
    cols, pw, ph = 3, 360, 250
    body = []
    header(body, title, sub, W)
    legend_windows(body, 30, 128)
    lx = 600
    body.append(f'<circle cx="{lx + 8}" cy="122" r="7" fill="{MUTED}"/><circle cx="{lx + 8}" cy="122" r="11" fill="none" stroke="{INK}" stroke-width="2"/>')
    body.append(text(lx + 26, 128, 'black ring = red/blue attacks on', 16, INK2))
    lx += 300
    body.append(f'<rect x="{lx + 1}" y="115" width="14" height="14" fill="{MUTED}"/>')
    body.append(text(lx + 24, 128, 'square = fixed 1 s / 2 s startups', 16, INK2))
    for i, who in enumerate(PLAYERS):
        rr = sorted([r for r in rounds if r['who'] == who], key=lambda r: r['k'])
        if not rr:
            continue
        cx, cy = 70 + (i % cols) * (pw + 40), 160 + (i // cols) * (ph + 60)
        ax0, ax1, ay0, ay1 = cx + 40, cx + pw, cy + ph - 30, cy + 30
        sx = lambda j: ax0 + 14 + (j - 1) / max(1, len(rr) - 1) * (ax1 - ax0 - 28) if len(rr) > 1 else (ax0 + ax1) / 2
        sy = lambda v: ay0 - min(v, ymax) / ymax * (ay0 - ay1)
        lab = who + (' (author)' if who == 'xu' else '')
        body.append(text(cx + 40, cy + 14, lab, 19, INK, weight=700))
        for t in ticks:
            body.append(line(ax0, sy(t), ax1, sy(t), GRID, 1))
            body.append(text(ax0 - 8, sy(t) + 5, f'{t}', 14, MUTED, 'end'))
        # version breaks
        prev = None
        for j, r in enumerate(rr, 1):
            fam = 'v8' if r['ver'].startswith('v8') or r['ver'].startswith('v7') else 'v5'
            if prev and fam != prev:
                xb = (sx(j - 1) + sx(j)) / 2
                body.append(line(xb, ay1 - 6, xb, ay0, MUTED, 1.2, '3 4'))
                body.append(text(xb + 4, ay1 - 8, 'new version', 13, MUTED))
            prev = fam
        pts = ' '.join(f'{sx(j):.1f},{sy(r[key]):.1f}' for j, r in enumerate(rr, 1) if r['ppa'] >= 0.5)
        body.append(f'<polyline points="{pts}" fill="none" stroke="{AXIS}" stroke-width="2"/>')
        for j, r in enumerate(rr, 1):
            if r['ppa'] < 0.5:
                body.append(f'<circle cx="{sx(j):.1f}" cy="{sy(r[key]):.1f}" r="7" fill="{SURF}" stroke="{MUTED}" stroke-width="2"/>')
                body.append(text(sx(j), sy(r[key]) - 12, 'away', 13, MUTED, 'middle'))
            else:
                X, Y, col = sx(j), sy(r[key]), WIN_COL[r['win']]
                if r['wind'] == 'fixed':
                    body.append(f'<rect x="{X - 7:.1f}" y="{Y - 7:.1f}" width="14" height="14" fill="{col}" stroke="{SURF}" stroke-width="2"/>')
                else:
                    body.append(f'<circle cx="{X:.1f}" cy="{Y:.1f}" r="7.5" fill="{col}" stroke="{SURF}" stroke-width="2"/>')
                if r['spec'] == 'on':
                    body.append(f'<circle cx="{X:.1f}" cy="{Y:.1f}" r="11.5" fill="none" stroke="{INK}" stroke-width="2"/>')
                if r['ver'] == 'v7.1' and key == 'best30':
                    body.append(text(sx(j) + 10, sy(r[key]) + 5, 'v7.1 (ring path later dropped)', 12, MUTED))
        body.append(line(ax0, ay0, ax1, ay0, AXIS, 1.5))
        body.append(text((ax0 + ax1) / 2, ay0 + 22, f'rounds in the order played (1–{len(rr)})', 14, MUTED, 'middle'))
    for n, part in enumerate(ylab.split('.  ')):
        body.append(text(30, H - 34 + 20 * n, part, 15, MUTED))
    save(name, W, H, body, title)


# ---------------------------------------------------------------- Fig 4: wind-up
def fig4():
    W, H = 1240, 140 + ROWS * 330 + 40
    cols, pw, ph = 3, 360, 260
    body = []
    header(body, 'Longer startup, earlier press',
           ['Each dot is one press: how long the attack\'s startup lasted (x) and when the press came relative to impact (y).',
            'The black line is the trend for that player. Below zero = pressed before the impact.'], W)
    for i, who in enumerate(PLAYERS):
        pts = [(s, o) for r in rounds if r['who'] == who for _, o, s in r['presses'] if s is not None and abs(o) <= 300]
        if not pts:
            continue
        cx, cy = 70 + (i % cols) * (pw + 40), 140 + (i // cols) * (ph + 70)
        ax0, ax1, ay0, ay1 = cx + 50, cx + pw, cy + ph - 30, cy + 30
        sx = lambda s: ax0 + (s - 0.4) / (3.1 - 0.4) * (ax1 - ax0)
        sy = lambda o: ay0 - (o + 300) / 600 * (ay0 - ay1)
        lab = who + (' (author)' if who == 'xu' else '')
        body.append(text(cx + 50, cy + 14, lab, 19, INK, weight=700))
        for t in (-300, -150, 0, 150, 300):
            body.append(line(ax0, sy(t), ax1, sy(t), GRID if t else AXIS, 1.4 if t == 0 else 1))
            body.append(text(ax0 - 8, sy(t) + 5, f'{t:+d}' if t else '0', 13, MUTED, 'end'))
        random.seed(i)
        for s, o in pts:
            body.append(f'<circle cx="{sx(s + random.uniform(-0.03, 0.03)):.1f}" cy="{sy(o):.1f}" r="2.3" fill="{S1}" opacity="0.28"/>')
        res = slope([p[0] for p in pts], [p[1] for p in pts])
        if res:
            b, mx, my = res
            xa, xb = min(p[0] for p in pts), max(p[0] for p in pts)
            body.append(line(sx(xa), sy(my + b * (xa - mx)), sx(xb), sy(my + b * (xb - mx)), INK, 3))
            body.append(text(ax1, cy + 14, f'{b:+.0f} ms per extra second', 15, INK, 'end', 600))
        body.append(line(ax0, ay0, ax1, ay0, AXIS, 1))
        for t in (0.5, 1, 1.5, 2, 2.5, 3):
            body.append(text(sx(t), ay0 + 20, f'{t:g}', 13, MUTED, 'middle'))
        body.append(text((ax0 + ax1) / 2, ay0 + 40, 'startup length (s)', 14, MUTED, 'middle'))
    body.append(text(30, H - 14, 'y axis: press time relative to impact (ms). All rounds of each player, all versions.', 15, MUTED))
    save('fig4_startup_vs_press.svg', W, H, body, 'Longer startup, earlier press')


def fig4b():
    vals = [(r['slope'], r['who']) for r in rounds if r['slope'] is not None]
    W, H = 1000, 355
    x0, x1 = 80, 940
    sx = lambda v: x0 + (max(-120, min(80, v)) + 120) / 200 * (x1 - x0)
    neg = sum(1 for v, _ in vals if v < 0)
    body = []
    header(body, f'{neg} of {len(vals)} rounds: the longer the startup, the earlier the press',
           ['Each dot is one round: how far the press time moved for every extra second of startup.',
            'Negative (left of the black line): the longer the startup, the earlier the press. Positive: the later the press.'], W)
    yc = 212
    body.append(f'<rect x="{x0}" y="{yc - 55}" width="{sx(0) - x0:.1f}" height="110" fill="#dbe8fb" rx="4"/>')
    body.append(text(x0 + 10, yc - 62, '← presses earlier when the startup is longer', 15, INK2))
    body.append(text(x1 - 10, yc - 62, 'presses later when the startup is longer →', 15, INK2, 'end'))
    random.seed(3)
    for v, _ in vals:
        body.append(f'<circle cx="{sx(v):.1f}" cy="{yc + random.uniform(-40, 40):.1f}" r="7" fill="{S1}" stroke="{SURF}" stroke-width="2"/>')
    body.append(line(sx(0), yc - 60, sx(0), yc + 60, INK, 2))
    body.append(line(x0, yc + 65, x1, yc + 65, AXIS, 1.5))
    for t in (-120, -80, -40, 0, 40, 80):
        body.append(text(sx(t), yc + 88, f'{t:+d}' if t else '0', 15, MUTED, 'middle'))
    body.append(text((x0 + x1) / 2, yc + 112, 'change in press time per extra second of startup (ms per s; negative = earlier)', 15, MUTED, 'middle'))
    save('fig4b_startup_slopes.svg', W, H, body, 'Startup slopes per round')


fig1()
fig2()
multiples('fig3_precision_over_rounds.svg', 'Presses close to the impact, round by round (wave 1)',
          ['Share of attacks answered by a press within ±30 ms of impact, round by round, for each player.',
           'Colour = that round\'s window. Grey line = the order played.'],
          'best30', 80, 'y axis: % of attacks with a press within ±30 ms of impact (same ruler for every window).  Rounds from the earliest builds: no red/blue attacks existed yet, startup mode not recorded.', (0, 20, 40, 60, 80))
multiples('fig5_mashing_over_rounds.svg', 'Mashing, round by round (wave 1)',
          ['Share of parry presses that came within 0.5 s of another press, round by round.',
           'Colour = that round\'s window. Grey line = the order played.'],
          'mash', 30, 'y axis: % of presses that were repeated within 0.5 s (mashing).  Rounds from the earliest builds: no red/blue attacks existed yet, startup mode not recorded.', (0, 10, 20, 30))
fig4()
fig4b()

# a small table for the text
with open(os.path.join(OUT, 'rounds_summary.csv'), 'w', encoding='utf-8', newline='') as f:
    w = csv.writer(f)
    w.writerow(['player', 'round_in_order', 'version', 'window_half_ms', 'specials', 'startup_mode', 'precise_pct', 'within30_pct', 'mash_pct', 'presses_per_attack', 'deaths', 'startup_slope_ms_per_s', 'session', 'block'])
    for r in rounds:
        w.writerow([r['who'], r['k'], r['ver'], r['win'], r['spec'], r['wind'], round(r['prec']), round(r['best30']), round(r['mash']), round(r['ppa'], 2), r['deaths'], '' if r['slope'] is None else round(r['slope']), r['session'], r['block']])
print('rounds:', len(rounds), '-> figures in', OUT)
