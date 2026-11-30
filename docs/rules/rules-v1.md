# Research-mode rules and parameters: version v1 (v1.0 and v1.1)

Builds: commit `8502d31` (Git tag `v1.0`) and commit `2fde95c` (tag `v1.1`). The only difference: in v1.1 the background disc is drawn behind the player (see "Feedback"). This file was written from the code at those tags, after the version had been replaced; the playtest is described in [../iterations.md](../iterations.md). **Do not edit it for later versions.** Playable builds: `Builds/archive/v1.0_8502d31/` and `Builds/archive/v1.1_2fde95c/` (local only).

## In one paragraph

The player (a triangle in the centre) faces an enemy that attacks **one hit at a time**. Each hit is shown by a ring that shrinks towards the centre; the hit lands when the ring reaches the centre. Pressing Space close to that moment is a **precise parry**; pressing a little earlier, so that the guard is already up, is a **normal parry**; otherwise the player is hit. **Every precise parry staggers the enemy for 3 s.** Precise parries earn energy, which is spent on a charged attack against the enemy. Energy is also the player's health. The only thing that differs between conditions is the width of the precise window.

## Controls

| Input | Action |
|---|---|
| Space | Guard |
| Left mouse (hold) | Charge an attack |
| 1 / 2 / 3 (menu) | Choose condition: narrow / medium / wide |
| P (menu) | Pilot flag on/off (pilot = not study data) |
| Enter / Esc | Start a block / end a block early |

## Enemy

| | Value |
|---|---|
| Attack types | Arrow: wind-up 2 s · Sword: wind-up 1 s · 50/50 at random |
| Attacks at a time | One. The next is scheduled when the previous one is resolved |
| Time to the next attack | After a normal parry or a hit: the next wind-up starts 0.5–1.5 s (uniform random) after the previous impact |
| Stagger | After **every** precise parry: the next wind-up starts 3 s after the impact (so 4–5 s until the next impact) |
| First attack | Wind-up starts 1.5 s after the block starts |
| Health | 100; reset when defeated |
| Randomness | New random seed each block, written to the log |

## Guard judgement (T = impact, h = precise half-window)

```
 T − 0.5 s T − h T T + h
    |------ normal parry ----|--- precise parry ---|------ hit ------>
```

| Press time | Result |
|---|---|
| T − h to T + h | Precise parry |
| T − 0.5 s to T − h | Normal parry (guard lasts 0.5 s after each accepted press) |
| Earlier than T − 0.5 s, later than T + h, or no press | Hit |
| While charging an attack | Guard not possible → hit |

| Condition (study variable) | h | Precise window in total |
|---|---|---|
| 1 narrow | ±30 ms | 60 ms |
| 2 medium (menu default) | ±60 ms | 120 ms |
| 3 wide | ±120 ms | 240 ms |

**Cooldown:** after the 0.5 s guard comes a 0.5 s cooldown. Presses during the guard or the cooldown are ignored (logged as `ignored_guard_active` / `ignored_cooldown`), so at most one press counts per second. There is no repeated-press penalty on the window.

## Energy, health and attack

| | Value |
|---|---|
| Energy | 0–30, start 10; shown as 30 slots on the triangle's sides (10 per side) |
| Precise / normal / hit | **+10** / 0 / −5 |
| Health | Energy + 1: being hit at 0 energy (grey triangle) = death |
| After death | 2 s pause, then a new life (energy 10, enemy health 100) |
| Charged attack | Needs ≥ 10 energy. Hold left mouse: the first 10 slots light up over 2 s; further full groups of 10 fill between 2 s and 3 s; a complete group glows brighter. Release spends the complete groups as damage; at 3 s everything is released automatically. Released before 2 s: cancelled, nothing spent |
| While charging | Cannot guard; a hit interrupts the attack (no damage dealt, no energy spent) |
| Block | Ends after 100 attacks with an outcome |

## Feedback (same in all conditions)

| Event | Sound (original) | Picture |
|---|---|---|
| Precise parry | Block sound | Original particles (10 s) |
| Normal parry | Block sound | — |
| Hit | Impact sound | Original dark particles (5 s) |
| Attack released | Attack sound | Original particles (10 s) |
| Enemy health | — | Background disc: smaller and lighter as health falls (original mapping; full health = large and black) |

**v1.0 only:** the disc and the triangle were drawn at the same depth, so at full enemy health the black disc covered the player and the screen looked black. v1.1 moves the disc behind (`z + 1`).

## Measurement

Every key press and release is time-stamped by a background poller (about every 1 ms); impacts and outcomes are logged per attack. The attack log of this version has no `string_id`, `string_pos`, `string_len` or `accepted_half_ms` columns. **The logs of the only playtest of this version were deleted** (see [../iterations.md](../iterations.md)).

## Parameter names in the code

`Assets/Research/ParryResearchController.cs` at tag `v1.0` / `v1.1`: `preciseHalfWindowMs`, `guardActive`, `guardCooldown`, `arrowStartup`, `swordStartup`, `swordProbability`, `gapExtraMin`, `gapExtraMax`, `staggerDuration`, `firstAttackDelay`, `attacksPerBlock`, `enemyMaxHP`, `startEnergy`, `maxEnergy`, `preciseGain`, `normalGain`, `hitLoss`, `attackUnit`, `chargeMin`, `chargeFull`, `deathPause`.
