# Research-mode rules and parameters: version v6

Build: Git tag `v6`. This file describes v6 only. **Do not edit it for later versions.** What changed between versions is in [../iterations.md](../iterations.md); the plan behind v6 is in [../v6-plan.md](../v6-plan.md). The judgement, enemy schedule, energy and attack rules are **unchanged from v5**. The changes are in how things look and sound, the session flow, and logging. Not yet built: tutorial, title screen, the [decide] mechanics in the plan (quick counter, blue/red attacks, stagger threshold, combo modules), boss mode.

## Session flow (new)

1. **Participant code** typed at the start (letters, digits, `-`, `_`; a code, not a name). The log folder is named `session_YYYYMMDD_HHMMSS_<code>_v6`.
2. **Menu**: window level (1 / 2 / 3), Enter starts a round, Tab opens settings. It shows the measured frame rate, the display's refresh rate and a warning when the frame rate is below target.
3. **Round** of 100 attacks. **Esc pauses**: time stops (rings, schedule and guard all frozen), wind-up sounds stop and restart on resume so they still end at impact. Enter continues; E ends the round as "interrupted". Settings cannot be changed during a round. The pause dialog says so.
4. **Ratings, before the results**: satisfaction, frustration, engagement, each 1–5 with fixed anchors, typed with the number keys (Backspace goes back). Stored in `ratings.csv`.
5. **End card** "终": round number and level, precise parries, normal parries, **hits taken**, deaths, enemies defeated, staggers, and a one-line thanks to the original's authors.

## Controls

| Input | Action |
|---|---|
| Space | Guard |
| Left mouse (hold) | Charge an attack |
| 1 / 2 / 3 (menu) | Window level: narrow / medium / wide |
| P, W (menu) | Pilot flag; wind-up mode (continuous is now the default) |
| Tab or Esc (menu) | Settings |
| Esc (in a round) | Pause |
| Enter | Start a round / continue after pause |

## Ring path (new)

Judgement is still in time: precise = press within ±h of impact (h = 30 / 60 / 120 ms); normal = guard up at impact. Only the picture changed: every attack now shows the same final approach, so a given time before impact always looks the same.

| Circle (centred on the player) | Radius (world units) | When the ring is on it |
|---|---|---|
| Spawn | 10 (off screen) | at the start of the wind-up |
| Energy-triangle vertices | 1.35 | 0.4 s before impact, for every attack |
| Player-triangle vertices | 0.55 | 60 ms before impact (the medium window's start), for every attack |
| Impact (player triangle's inscribed circle; in general half the farthest-vertex radius) | 0.275 | at impact |

- **Final phase**, last 0.4 s: the same accelerating curve for every attack, r = R_I + (R_E − R_I)·(1 − e^(−c·τ/0.4)) / (1 − e^(−c)), with c ≈ 1.46. The speed rises from 1.19 to 5.10 units/s.
- **First phase**: from spawn to the energy-triangle circle over the rest of the wind-up. It is a cubic that starts at rest and arrives with exactly the final phase's entry speed. Fast attacks therefore slow gently into the final approach ("cotton"), and there is no jump in speed.
- **After impact** the ring continues inward until the precise window closes.
- The radii come from the player shape. They would follow if the shape changed.

Checked numerically for wind-ups of 0.5, 1, 1.5 and 2 s: the radius in the last 0.4 s is identical for all of them, and the speed is continuous at 0.4 s.

## Feedback (changed)

| Event | Sound | Picture |
|---|---|---|
| Precise parry | Chosen in settings (default: original block sound) | Original gold particles, 1.2 s |
| Normal parry | Chosen in settings (default: original block sound) | — |
| Hit taken | Original impact sound | Particles drawn with an inverting blend (white on dark, dark on light), 0.8 s |
| Stagger | — | Enemy disc and background flash dark red once (0.45 s) |
| Enemy health | — | Disc in one fixed dark colour; only its size shows health |

**Sound audition** (settings): every candidate sound from the original bank can be played. Each can be layered onto the normal or the precise parry sound, and the original block sound can be switched on or off for each. A "muffle" slider sets the original game's BreathRate parameter on the normal-parry sound (it only has an effect if that sound uses the parameter). Choices are saved in `research_sound_settings.json` next to the game and written into each session's `meta.txt`.

## Unchanged from v5

Enemy strings (2–6 hits, 0.35–0.9 s apart, 0.3–1.0 s pause), stagger (3 s after a fully precise string of 2+), guard (0.5 s), repeated-press penalty, energy (start 10, max 30; precise +2, normal 0, hit −5), death and new life, charged attack (2 s for the first group of 10, all full groups by 3 s), 100 attacks per round. Wind-up: continuous 0.5–2 s by default; fixed mode (sword 1 s, arrow 2 s) still available.

## Measurement

- As v5, plus `ratings.csv`.
- New `meta.txt` lines: version, participant, ring-path constants, sound choice, frame-rate target, hit-particle shader.
- New events: `pause_start`, `pause_end` (with `paused_s`), `ratings`.
- `block_end` gains `pauses` and `paused_s`.
- Times in the logs stay real (a pause shows as a gap).

## Parameter names in the code

v5's list, plus in `Assets/Research/ParryResearchV6.cs`: `finalPhaseSeconds`, `vertexCircleMsBeforeImpact`, `impactRadiusFraction`, `enemyDiscColor`, `staggerFlashColor`, `staggerFlashSeconds`, `targetFrameRate`.
