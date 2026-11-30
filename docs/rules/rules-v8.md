# Research-mode rules and parameters: version v8

Build: Git tag `v8`. Scoring, windows, energy, stagger and logging are as in [rules-v7.md](rules-v7.md) except for what is listed here. Log folders end in `_v8`. Principle (me): **stay faithful to the original game; change only what the study needs (speed, judging).**

## Changes from v7.1

1. **Ring path as in the original.**
   - Every ring appears at the same place (prefab radius 10, off screen) and shrinks with the original's InCirc ease over its own wind-up. A shorter wind-up therefore moves faster.
   - It ends at the circle through the player shape's vertices instead of the centre. Arriving there is the impact. Then it closes into the centre within 40 ms.
   - `r(p) = R_end + (R0 − R_end) · sqrt(1 − p²)`, `p` = time since spawn / wind-up.
   - Judging is still in milliseconds around the impact time.
   - Consequence to report: a given number of ms before impact, the ring is at a different radius for fast and slow attacks (physical speed effect; the original does the same). The v7 curve (same position for all) is gone.
2. **Player shape enlarged** 1.8× (vertex radius 0.99) to a size similar to the original's square (corners 1.41 from the centre). The ring's end radius follows.
3. **Big disc as in the original.** Grey level = 1 − health ratio (black at full health, lighter as it falls), radius = 10 × health ratio. The stagger flash returns to the current colour. At 20 health it is radius 2, grey 0.8: the same as the original at the end of its rain scene.
4. **Colours from the original's particles.** Red attack = AttackParticle start colour (1, 0.016, 0.153). Blue = EndingParticle start colour (0.063, 0.990, 1).
5. **Quick counter feedback**: the shape flashes red once, the normal attack sound plays, and a shorter attack particle (0.8 s) is spawned. The counter is checked before the blue both-keys rule, so a held Space after a blue parry no longer hides it.
6. **Red attacks** land at least `redHoldSeconds + 0.5` = 1.0 s after the previous hit of their string.
7. **Default sounds differ**: precise = original block sound + `Play_SZ_SFX_Foley_Player_DrawSword_FIN` on top; normal = original block sound. A guess, not heard; the audition page can change it.
8. **Enter and menu keys** are also read from the physical key state (`GetAsyncKeyState`), and the input method is switched off on the code screen. Also Esc, Tab, Backspace, digits 1–5 and S. Not yet confirmed by a person.
9. **Tutorial** (every launch, not skippable, nothing lost, not study data; block label `tutorial`). Text in the original's text object: one Traditional-Chinese line and one English line, with ●○ progress dots.
   - Read (5 s, the enemy is silent).
   - Four attack steps: 15, 30, 30 and 25 energy give 10, 30, 20 and 20 damage; the enemy ends at 20 health. A step is repeated if the wrong number of groups is released.
   - Precise parry ×3, blue ×3, red ×3.
   - Quick counter after a precise parry: normal, blue, red.
   - The big disc swells briefly after every finished step. Specials and counter are on during the tutorial and restored afterwards.
10. **Title after the tutorial, in the original's way**: 2 s, first word with `UI_TEXT_01`, 1 s, second word with `UI_TEXT_01`, 4 s, both vanish with `UI_TEXT_02`. The original's own text objects are used. PARRY and PUPPY (working title) take the two rows of the Chinese 2×2 block (70 % of its width).
11. **Menu** (bilingual): precise window (3 levels) and red and blue lights on/off. After a round the game returns to this menu, with no tutorial or title.
12. **Settings** (Tab, researcher only, bilingual): wind-up mode, pilot flag, frame rate, quick counter, researcher sliders, parry sounds, quit.
13. **During a round**: no pause, no settings. Esc twice ends the round (`block_end` reason `quit_midround`, no rating asked). 15 s without any key logs an `idle` event (repeated every 15 s; `idle_end` when a key comes back).
14. **All screens bilingual** (Traditional Chinese + English), replacing v7.1's English-only.

## Not changed / still open

- Whether the study uses red/blue lights and the quick counter, the stagger threshold, and the window levels (30/60/120 or narrower).
- Enemy-move editor, boss mode, time-range diagram, final game name.

## Checked

Screenshot tours (`-researchTourSpecials`, bot plays the whole tutorial; `-researchTitleOriginal` shows the original's own title for comparison): tutorial steps, title, menu, settings, round, quit prompt, rating, results. The tour bypasses the real keyboard.
