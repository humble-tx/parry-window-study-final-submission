# Research-mode rules and parameters: version v5

Build: see the Git tag `v5`. This file describes v5 only. **Do not edit it for later versions**: each new version gets its own file (`rules-v6.md`, …). What changed between versions is in [../iterations.md](../iterations.md).

**Changes from v4:**

1. **New optional wind-up mode**, switched with W in the menu. By default it is off, so a block plays exactly like v4.
2. **The wind-up sound now stays locked to the impact even when a frame is late**, in both modes.
3. **New log columns and events** to check this.

## In one paragraph

The player (a triangle in the centre) faces an enemy that attacks in strings of 2–6 hits. Each hit is shown by a ring that shrinks towards the centre; the hit lands when the ring reaches the centre. Pressing Space close to that moment is a **precise parry**; pressing a little earlier, so that the guard is already up, is a **normal parry**; otherwise the player is hit. Precise parries earn energy, which is spent on a charged attack against the enemy. Energy is also the player's health. **The only thing that differs between conditions is the width of the precise window.**

## Controls

| Input | Action |
|---|---|
| Space | Guard |
| Left mouse (hold) | Charge an attack |
| 1 / 2 / 3 (menu) | Choose condition: narrow / medium / wide |
| P (menu) | Pilot flag on/off (pilot = not study data) |
| W (menu) | Wind-up mode: fixed (default) or continuous; applies to the next block |
| Enter / Esc | Start a block / end a block early |

## Enemy

| | Value |
|---|---|
| Attack types, fixed mode (default) | Arrow: wind-up (ring shrinking) 2 s · Sword: wind-up 1 s · 50/50 at random |
| Attack types, continuous mode | Each wind-up drawn from 0.5–2 s (uniform). Up to 1 s it uses the sword sound, above 1 s the arrow sound (so about 1/3 sword, 2/3 arrow). The ring shrinks over the drawn time with the original curve. The sound is started part-way through its recording so that it ends at the impact as in the original; only its beginning is cut |
| String length | 2–6 hits, uniform random |
| Time between impacts in a string | 0.35–0.9 s, uniform random (several rings can be on screen at once) |
| Pause after a string | Next string's wind-up starts 0.3–1.0 s after the last impact |
| Stagger | If every hit of a string is a precise parry: 3 s with no attacks, then the next wind-up |
| Health | 100; reset when defeated |
| Randomness | New random seed each block, written to the log |

## Guard judgement (T = impact, h = precise half-window)

```
 T − 0.5 s T − h T T + h
    |------ normal parry ----|--- precise parry ---|------ hit ------>
 earlier than T − 0.5 s: guard already over → hit
```

| Press time | Result |
|---|---|
| T − h to T + h | Precise parry |
| T − 0.5 s to T − h | Normal parry (guard lasts 0.5 s after each press) |
| Earlier than T − 0.5 s, later than T + h, or no press | Hit |
| While charging an attack | Guard not possible → hit |

| Condition (study variable) | h | Precise window in total |
|---|---|---|
| 1 narrow | ±30 ms | 60 ms |
| 2 medium (menu default) | ±60 ms | 120 ms |
| 3 wide | ±120 ms | 240 ms |

**Repeated presses** (after Sekiro, Fextralife "Deflection" page): if the guard was pressed 1 / 2 / 3+ times in the previous 0.5 s, h is multiplied by 2/3 / 1/3 / 0. The penalty is cleared after 0.5 s without a press or at once by a precise parry. No cooldown.

For comparison, the original game: one judgement only, ±150 ms around impact (300 ms in total).

## Energy, health and attack

| | Value |
|---|---|
| Energy | 0–30, start 10; shown as 30 slots on the triangle's sides (10 per side) |
| Precise / normal / hit | +2 / 0 / −5 |
| Health | Energy + 1: being hit at 0 energy (grey triangle) = death |
| After death | 2 s pause, then a new life (energy 10, enemy health 100); the rest of that string is cancelled and not counted |
| Charged attack | Needs ≥ 10 energy. Hold left mouse: the first 10 slots light up over 2 s; further full groups of 10 fill between 2 s and 3 s; a complete group glows brighter. Release spends the complete groups as damage; at 3 s everything is released automatically. Released before 2 s: cancelled, nothing spent |
| While charging | Cannot guard; a hit interrupts the attack (no damage dealt, no energy spent) |
| Block | Ends after 100 attacks with an outcome (about 2.5–3 min) |

## Feedback (same in all conditions)

| Event | Sound (original) | Picture |
|---|---|---|
| Precise parry | Block sound | Original particles, shortened to 1.2 s |
| Normal parry | Block sound | — |
| Hit | Impact sound | Dark particles, 0.8 s |
| Attack released | Attack sound | Particles, 2.5 s |
| Enemy health | — | Background disc: smaller and lighter as health falls (original mapping) |

Kept from the original: rings and their shrinking curve, wind-up times, all sounds and music, particle prefabs, background disc. New: everything else above. See [../provenance.md](../provenance.md).

## Measurement

Every key press and release is time-stamped by a background poller (about every 1 ms); impacts and outcomes are logged per attack. Columns: [../../data/README.md](../../data/README.md). Display used in pilot play: 165 Hz. New in v5: columns `windup_mode` and `cue_seek_ms`, and `cue_duration` / `cue_end` events that show the wind-up sound staying locked to the impact. The sound recordings run on past the impact (sword about 770 ms, arrow about 365 ms, as in the original), checked in autotests of both modes.

## Parameter names in the code

All in `Assets/Research/ParryResearchController.cs`: `preciseHalfWindowMs`, `guardActive`, `mashWindow`, `mashFactors`, `arrowStartup`, `swordStartup`, `swordProbability`, `continuousWindup`, `windupMin`, `windupMax`, `comboMin`, `comboMax`, `hitIntervalMin`, `hitIntervalMax`, `stringPauseMin`, `stringPauseMax`, `staggerDuration`, `staggerMinHits`, `attacksPerBlock`, `enemyMaxHP`, `startEnergy`, `maxEnergy`, `preciseGain`, `normalGain`, `hitLoss`, `attackUnit`, `chargeMin`, `chargeFull`, `deathPause`, `preciseParticleSeconds`, `hitParticleSeconds`, `attackParticleSeconds`. Each session's `meta.txt` records the values actually used.
