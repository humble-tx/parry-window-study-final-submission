# Original game *Sword Zen*: rules relevant to this study (version v0)

**Not my work.** *Sword Zen* (劍入禪境) by Zitao Ye (叶梓涛) and Xichen Shen (沈希辰), made in 48 hours at the 2021 Global Game Jam (NExT Studios site) and released free on itch.io, belongs to its authors (earlier notes in this project called it *Finding*; see [../provenance.md](../provenance.md)). This file describes only the parts of it that research mode replaces or reuses, as a baseline for the later versions. It is not a full design document of the game. Every rule below was checked in the reconstructed code: `Assets/Scripts/Assembly-CSharp/TickTimeline.cs`, `BreathManager.cs` and `VisualManager.cs`, with the values stored in the scene `Assets/SAMURAI.unity`. Those files are kept only on my computer.

Each section ends with what research mode does instead. Research mode's own rules: `rules-v1.md` onwards.

## In one paragraph

The player breathes on Space (hold to breathe in, release to breathe out, about 4 s each). A steady breath keeps a background disc small and light and keeps the enemy's rings visible. The enemy throws arrows and sword strikes, each shown by a ring shrinking towards the centre and announced by a sound. The player parries by clicking the left mouse button when the ring reaches the centre. Later scenes add an attack: hold the left button, then release it together with an exhale. A scene is passed by a run of successful checks in a row.

## What the authors intended (their own words)

These come from the authors' own pages and are not rules; they matter for how the rules below should be read. Sources are listed in [../provenance.md](../provenance.md).

- A "sound action zen-like" game: the authors ask players to wear headphones and sometimes close their eyes. Ye sums up its core as a breathing parameter driving the sound (Wwise RTPC), so that "a well-controlled breath sharpens perception".
- **The rings were added late to make it playable.** Ye's post-mortem notes that when the basic play was ready on the second night it was far too hard, until Xichen suggested adding some visual cues. So the game was designed to be played by ear, and the visual rings came later to lower the difficulty.
- The 1 s grid looks deliberate. Ye's talk on audio-gameplay design describes beat-driven input windows, which make players delay some immediate reactions and anticipate others; the tick grid here works in a similar way (my reading, not the authors' statement). It should be described as suited to the original's purpose but unsuited to measuring timing, not as a flaw.

## Controls

| Input | Action |
|---|---|
| Space (hold / release) | Breathe in / breathe out |
| Left mouse (click) | Parry |
| Left mouse (hold ≥ 1 s, release with an exhale) | Attack (from the scene *combatBefore* on) |
| F2 | Assist mode on/off |

Research mode: Space = guard, left mouse = charged attack, no breathing.

## Time grid

| | Value |
|---|---|
| Tick | Every 1 s (`tickInterval = 1`). The game's events are placed on ticks |
| Combos | Built from fixed sets: each attack starts a whole number of ticks after the set begins, so impacts in a combo are whole seconds apart |
| Line in the centre | Turns 45° on every tick (over 0.1 s), a visible beat |

Examples of sets in the code: bamboo scene 1, one arrow per set; boss phase 3, four attacks such as sword, sword, arrow, sword starting at ticks 1, 2, 3 and 5. Some sets that look random in the code always give the same choice (`Random.Range(0, 1)` always returns 0, and `Random.Range(1, 3)` never returns 3), so parts of the sequence repeat.

Research mode: continuous time, random intervals in milliseconds, no beat; the shape turns slowly and steadily (12°/s).

## Attacks

| Type | Wind-up (ring shrinking to the centre) | Sound at the start |
|---|---|---|
| Sword | 1 s | Sword wind-up sound |
| Arrow | 2 s | Arrow wind-up sound |

The ring shrinks with an accelerating curve (DOTween `InCirc`). Arrows and sword strikes are judged in the same way. Attacks that land at the same moment are judged together by one click.

Research mode: same two types, wind-ups, rings, curve and sounds (kept from the original).

## Parry judgement (T = impact)

```
            T − 0.4 s T − 0.15 s T T + 0.15 s
 click here: |---- failure ----|---- success ----|
 failure, no feedback | (first click decides) no click by T + 0.15 s: failure
```

| Click time | Result |
|---|---|
| T − 0.15 s to T + 0.15 s (`inputOffset = 0.15`, 300 ms in total) | Success: block sound, particles |
| T − 0.4 s to T − 0.15 s | Failure: impact sound, hurt particles |
| Earlier than T − 0.4 s | Failure, **with no sound or picture**; the attack stays pending |
| No click by T + 0.15 s | Failure: impact sound, hurt particles |

Only the first click after T − 0.4 s is judged. There is no guard that stays up, no partial ("normal") parry, and no penalty for repeated clicks other than the silent failure.

Research mode: Space starts a guard that stays up for 0.5 s; precise within ±30 / ±60 / ±120 ms (the study variable), normal parry if the guard is already up, hit otherwise; every outcome has its own feedback.

## Breathing

| | Value |
|---|---|
| Target | 4 s in, 4 s out (`breathInTime = 4`) |
| Breath error | Mean of the last 4 differences between each in or out duration and 4 s, from 0 to 4 s; grows by 0.25 per second while a breath goes on longer than 4 s |
| Background disc | Radius = error × 2.5 (up to 10); grey level = 1 − error / 4, fading over 4 s: steady breath = small and light, poor breath = large and black |
| Enemy rings | Opacity = 1 − error / 2.5: with an error of 2.5 s or more the rings are invisible |
| Attack | Only counts when the breath error is under 1 s |
| Rain scene | Passed when the mean of the last 4 errors is ≤ 0.8 s |

The game starts with an error of 4, so at the start the disc is at its largest and black.

Research mode: breathing switched off. The disc shows the enemy's health with the same size and grey mapping (full health = large and black). In v1.0 it covered the player at the start, since both were drawn at the same depth; from v1.1 it is drawn behind.

## Attack

| | Value |
|---|---|
| Hold | Left mouse ≥ 1 s (`attackChargingThreshold = 1`) |
| Release | Close to an exhale: up to 0.1 s after one, or an exhale follows within 0.1 s (`attackBreathingMaxDelay = 0.1`) |
| Same button as parry | A left click near an impact is judged as a parry and also starts holding for an attack |
| Effect | Attack sound and particles; counted as one successful check. There is no enemy health |

Research mode: charged attack costing energy, 2–3 s, damage to an enemy with 100 health.

## Progress

| | Value |
|---|---|
| Rule | A scene is passed when the last *N* checks are all successful |
| *N* | 4 in the two bamboo (parry) scenes; 3 in the attack training, the first combat scene and the later boss phases; 2 in boss phase 1 |
| From *combatBefore* on | Only failed parries enter the record, so a hit breaks the run of attacks |
| Assist mode (F2) | Rings drawn in another colour; failed parries are not recorded from *combatBefore* on |

Research mode: no scenes or progress rule; a block of 100 attacks, with death followed by a new life.

## Feedback

| Event | Sound | Particles (prefab lifetime / object removed after) |
|---|---|---|
| Successful parry | Block sound (sword: block and whoosh; arrow: block) | 10 s / 20 s |
| Failed parry | Impact sound | 5 s / 5 s |
| Attack | Attack sound | 10 s / 20 s |

Research mode: same sounds and prefabs; particles shortened to 1.2 / 0.8 / 2.5 s from v4.

## Not used by research mode

Scene order and texts, the intro and rain scenes, the music states, the ending and credits, and headphone and title screens. They are not described here.
