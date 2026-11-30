# Research-mode rules and parameters: version v7

Build: Git tag `v7`. This file describes v7 only. **Do not edit it for later versions.** Changes are listed against v6 ([rules-v6.md](rules-v6.md)), whose rules otherwise still hold. With the new options **off** (the default), a round plays like v6 except for the ring path and the hit particles.

## 1. Ring path (changed): one curve for every attack, no slowing down

I found v6's slow-down into the final approach jarring. In v7 every ring follows the **same** curve, given by the time left to impact τ:

r(τ) = 0.275 + 4.64 · (1 − e^(−0.431 τ)) / 0.431 (world units; the screen's half-height is 5)

| τ (time to impact) | Radius | Meaning |
|---|---|---|
| 2 s | 6.5 | where a 2 s wind-up appears (near the screen edge) |
| 0.5 s | 2.36 | where a 0.5 s wind-up appears |
| 60 ms | 0.55 | the player triangle's corners: the start of the medium precise window |
| 0 | 0.275 | impact (the triangle's inscribed circle) |
| after 0 | shrinks to 0 and disappears | |

- The ring speeds up all the way (from about 2.0 to 4.6 units/s); it never slows down.
- An attack with wind-up W appears at r(W). A fast attack appears closer to the player, fading in over 0.1 s. From then on it follows exactly the same path as every other attack.
- So the precise zone always looks the same, whatever the wind-up.
- Judgement is still in milliseconds; only the picture changed.

## 2. Hit particles (changed)

The original hit particles are now drawn **white**. They show on the dark disc and on the grey background, and differ from the gold precise particles. v6's inverting blend did not show in the build (checked with screenshots), so it was removed.

## 3. Special attacks (new; settings → 红光/蓝光, off by default)

| | Blue | Red |
|---|---|---|
| Look | blue ring | red ring |
| Where | any hit of a string, at most 2 per string, each hit 15% | in 20% of strings, one red hit at the first, middle or last place |
| Wind-up | as normal attacks | 1.5–2 s |
| Response | guard **and** attack keys down together; the moment the second key goes down is judged | hold Space at least 0.5 s, then release; the release is judged |
| Hold cue | — | when Space has been held 0.5 s, the energy triangle gives one soft white pulse |
| Precise (same window as normal parries, ±h) | +4 energy | +6 energy |
| No normal parry | anything else = hit, 7 damage | anything else = hit, 10 damage |
| Other rules | Space alone does not parry it. A both-keys press is never an ordinary guard, so it does not stop a normal attack. It cancels a charge (nothing spent) | Pressing Space also counts as an ordinary guard press for other attacks |

## 4. Quick counter (new; settings → 精准后立即反击, off by default)

- Pressing the attack key within **0.3 s after a precise parry** deals **5 damage** at once: no charge, no energy spent.
- One counter per precise parry.
- Logged as a `counter` event.

## 5. Stagger threshold (new; researcher panel)

A stagger needs a string of 2+ hits in which at least ⌈length × fraction⌉ hits are precise. The default fraction is **1.0**, which is the same rule as before.

## 6. Researcher panel (new; settings → 研究者模式)

Sliders, all with limits:

| Setting | Range |
|---|---|
| Custom precise half-window (0 = use the level; logged as condition `custom`) | 0–200 ms |
| Wind-up min / max | 0.3–1.5 s / 0.6–3 s |
| String length min / max | 1–8 / 1–10 |
| Interval inside a string | 0.2–2 s |
| Pause between strings | 0.1–3 s |
| Stagger fraction | 0.5–1 |
| Blue share / red share | 0–0.5 |
| Counter window | 0.1–0.6 s |
| Counter damage | 1–20 |

- "恢复默认值" resets all of these.
- Every round logs a `params` event with all current values.
- Closing the panel after a change logs `researcher_change`.

## 7. Tutorial and title (new)

- **Title card**: "弹 反 / a parry study", 2.8 s. This is a placeholder until I name the game.
- **Tutorial**:
  - It starts right after the participant code (settings → 进入时自动教程). It can also be started with T.
  - It always uses the medium window, one attack at a time.
  - Steps:
    1. Normal guard ×3.
    2. Precise parry ×3.
    3. Charged attack ×1.
    4. If specials are on: blue ×2 and red ×2.
  - Text at the bottom shows the current step and progress.
  - Esc → S skips the tutorial.
  - Logged as condition `tutorial` (`tutorial_start`, `tutorial_step_done`, `block_end` with `tutorial_done` / `tutorial_skipped`). No ratings are asked after the tutorial.

## 8. End card (changed)

The end card adds the quick counters, and the blue and red results ("接住 / 没接住"), when those options are on.

## Logging (changes)

- `attacks.csv` gains a `kind` column (`normal`, `blue` or `red`) after `type`.
- `block_end` gains `counters`, `blue_precise`, `blue_hit`, `red_precise` and `red_hit`.
- `presses.csv` statuses gain `both_keys`, `both_keys_precise`, `red_release`, `red_release_precise`, `release_held` and `counter`.
- Folder names end in `_v7`.

## Checked

- Built and compiled.
- A screenshot tour (`-researchTourSpecials`) covered: title, code entry, menu, settings, researcher panel, the whole tutorial (completed by the bot), a round with blue, red and counters (blue 15 of 16 precise, red 4 of 4, 23 counters, 1 enemy defeated), pause, ratings and the end card.
- The radius table above was computed from the formula.
- **Not yet checked by a person**: how it feels, the sound choice, whether the title stays.
- Frame rate differed between runs on the same build (4, 66 and 165 fps). It looks like Windows throttling a background window, but this is not proven. The menu shows the frame rate and warns when it is low.
