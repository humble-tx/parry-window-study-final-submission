# Combat system and tuning history (系统与数值设计记录)

In game design terms this is the **combat system design and number tuning** record (系统策划 / 数值策划): every rule and number of research mode, how it changed from version to version, who proposed it and why. It complements [../iterations.md](../iterations.md) (what playtesting showed) and [../decisions.md](../decisions.md) (dated decisions). Full rules of a single version: `rules-vN.md` in this folder.

Who proposed it: **A** = my own idea, **C** = a suggestion I accepted during development, **A+C** = worked out together during development. All in the first round of tuning unless noted. Playable builds of every version are archived locally in `Builds/archive/` (rebuilt from the Git tags).

## 1. Parameters by version

| Parameter | v0 original *Sword Zen* | v1.0 / v1.1 | v2 | v3 | v4 (current) |
|---|---|---|---|---|---|
| **Precise window (study variable)** | one judgement, ±150 ms | ±30 / ±60 / ±120 ms | same | same | same |
| Input accepted | from 0.4 s before impact; earlier click = silent failure | any time | same | same | same |
| Guard | none (click = judgement) | active 0.5 s after press | same | same | same |
| Guard cooldown | — | 0.5 s after guard | **removed** | — | — |
| Repeated-press penalty | — | — | presses in last 0.5 s: 0 / 1 / 2 / 3+ → window ×1 / ×2/3 / ×1/3 / ×0; reset by a precise parry | same | same |
| Attack types | arrow 2 s wind-up, sword 1 s | same (random 50/50) | same | same | same |
| Attacks per wave | fixed sets on a 1 s grid | 1 (single attacks) | strings of **1–4** | strings of **2–6** | 2–6 |
| Time between impacts | whole seconds (1 s grid) | next impact = wind-up + 0.5–1.5 s | in a string 0.35–0.9 s; after a string, next wind-up 0.3–1.0 s later | same | same |
| Enemy stagger | — | 3 s after **every** precise parry | 3 s only if **every hit of a 2+ hit string** is precise | same | same |
| Energy start / max | — | 10 / 30 | same | same | same |
| Precise / normal / hit | — | **+10** / 0 / −5 | **+5** / 0 / −5 | **+2** / 0 / −5 | +2 / 0 / −5 |
| Health | — | energy + 1 (hit at 0 = death) | same | same | same |
| Attack | hold left ≥ 1 s, release with exhale | hold left mouse, ≥ 10 energy; 2–3 s; releases full groups of 10; auto at 3 s | same | same | same |
| Enemy health | — | 100 | same | same | same |
| Death | — | 2 s pause, new life in the same block | same; rest of string cancelled | same | same |
| Block | — | 100 attacks | same | same | same |
| Particles (precise / hit / attack) | 10 s / 5 s / 10 s | original | original | original | **1.2 s / 0.8 s / 2.5 s** |
| Player shape | square, turns 45° per second | triangle with 30 energy slots, turns 12°/s | same | same | same |
| Background disc | breathing error | enemy health (original size and grey mapping); v1.1: drawn behind the player | same | same | same |

## 2. Where each rule came from

| Rule | Proposed by | Reasoning at the time |
|---|---|---|
| Remove breathing; Space = guard, left mouse = attack | A | Focus the prototype on parrying |
| Only the precise window varies; reward fixed | A+C | The research question is about the window |
| Guard active at once on press (no start-up), like Sekiro | A | Mashing and timing should feel like Sekiro |
| Guard lasts 0.5 s | A (value), C (adopted) | Example value given by me |
| Precise also counts shortly after impact | A | "Pressing just after it arrives should still count" |
| Symmetric half-window ±30 / ±60 / ±120 ms as the three levels | C | Clean signed-offset analysis; frame-safe at 165 Hz; to be checked in pilot play |
| Cooldown 0.5 s after guard (v1) | C | Stop mashing from covering every impact; I agreed |
| Sekiro-like shrinking window for repeated presses (v2) | A (idea, from Sekiro), C (factors) | I asked how Sekiro handles mashing in combos; Fextralife: window shrinks with recent presses to 0 frames, reset after 30 frames or a successful deflect, no amounts given; the factors were chosen during development |
| Big background disc becomes the enemy's health bar | A | Reuse an existing visual instead of new UI |
| Triangle with 3 × 10 energy slots; energy is also health; grey body = last point of health | A | Saves UI work; attacking costs defence. A square (40) or pentagon (50) was mentioned as acceptable |
| Energy +10 precise, 0 normal, −5 hit, start 10 | A | So that one precise parry is enough to attack once (v1). Earlier ideas: +1 normal / +3 or +5 precise |
| Charged attack 2 s minimum, 3 s full, full groups of 10 | A | Not "cheap"; a turn between defence and offence like Sekiro / *Nine Sols* |
| Charging display: slots light one by one, a complete group glows brighter | A | Described in detail by me; implemented as described |
| Hit interrupts the charge; must release before charging again | A | — |
| Stagger about 3 s after a precise parry | A | Wind-ups are 1–2 s, so 3 s is enough time to attack |
| Keep the original 2 s / 1 s wind-ups; use both arrow and sword | A | Less work than shortening wind-ups; the two wind-ups give "fast and slow" attacks |
| Wind-up must be shorter than the gap between attacks | C | Otherwise the next attack is already in flight when the stagger starts |
| Death starts a new life; block ends after a fixed number of attacks | C, agreed by A | Ending at death would give little data in the narrow condition |
| Slow, still visible rotation of the player shape | A (12°/s chosen by C) | Keep the original's moving element without a fake beat |
| Random attacks, not fixed sequences | A | "Like an exam with the same questions every year": a fixed sequence would be memorised |
| Combo strings, random intervals, stagger only after a perfect string (v2) | C after my v1 feedback | v1: mostly waiting, nearly every parry precise |
| Strings of 2–6 hits; precise +2 (v3) | A | v2 still comfortable; +5 too generous |
| Shorter particles (v4) | A (problem), C (values) | Particles piled up and got in the way of judging timing |
| Stagger needs a string of at least 2 hits | C | Found in an automated test: single-hit strings brought back the waiting |

## 3. Ideas discussed but not used

| Idea | By | Why not used |
|---|---|---|
| Attack interval 0.75 ± 0.25 s with a short wind-up | A | Needed wind-ups under 0.5 s: would change the original 2 s sound and ring; replaced by keeping the 2 s wind-up |
| Normal parry +1 energy, precise +3 or +5 | A | Too slow to reach the 10 needed for one attack; changed by me to +10 / 0 |
| Start with 20 energy | A | 10 chosen (either was acceptable to me) |
| 40 or 50 energy (square or pentagon) | A | 30 kept; more would add too much tolerance and damage |
| Posture meter (Sekiro) as the stagger trigger | C | More work and another display; "perfect string" chosen instead |
| Window tightening on repeated presses together with a cooldown | A | Cooldown dropped in v2 because fast strings became impossible |
| Separate reward-structure conditions (no reward / resource / resource + stagger) | another AI, discussed with A | Would replace the research question; moved to future work |

## 4. Still open

- Whether the three window levels are too wide (pilot v4: medium gave 67 precise parries out of 100; 37 of those 67 presses were within ±30 ms). Option: ±15 / ±30 / ±60 ms.
- Block length, number of blocks per condition, condition order, rest between blocks, and N (consecutive precise parries counted as "learned").

## 5. v5

All parameters as v4. Added: `continuousWindup` (off by default; menu key W), `windupMin` 0.5 s, `windupMax` 2 s. Proposed by **A** (wind-ups spread over a range, so that press timing can be plotted against wind-up); the sound solution (start the original recording part-way so it still ends at impact) and the range split (sword sound up to 1 s) by **C**.
