# Research-mode rules and parameters: version v8.1

Build: Git tag `v8.1`. Everything as in [rules-v8.md](rules-v8.md) except the following (my feedback after playing v8). Log folders end in `_v8.1`.

1. **Tutorial in 8 modules**, each starting with the enemy at full health. What the player does to the enemy inside a module counts as in a round (damage, enemy reset when it dies). The big disc therefore shows only in the attack modules. Modules 3–8 start with 10 energy and give no refill.
   - Attack 1: 30 energy; one ten-point strike (hold about 2 s), then all the remaining 20 in one full charge (3 s). Anything else shows the death picture and restarts the module.
   - Attack 2: three short strikes (15 energy each time), three full charges (25 energy each time). A wrong strike is not counted and is repeated (a one-line hint, no death).
   - Precise parry ×3; blue ×3; red ×3.
   - Counter after a precise parry ×3 for normal, then blue, then red attacks.
   - Falling (energy 0 and hit) in a module restarts that module only.
2. **Redo from the menu**: key T or the link "redo the tutorial". It starts at the first module and does not show the title again.
3. **Title**: while it is shown the big disc is small (20 % health), then it grows back to the full black screen.
4. **Keys**: Tab opens settings. Esc goes back one level (researcher sliders, then settings); from the menu it leaves the game after a second press.
5. **Hit particle colour** follows what is behind it: 1 minus the grey level, flipped to black or white between grey 0.25 and 0.75 (otherwise it would vanish into mid grey).
6. **Energy slots** at radius 1.1 (was 1.35) so they sit closer to the player shape.
7. **Screens**: the credit line on the end card has the menu's small-label size and grey; the first row of the researcher sliders is no longer cut off; "wind-up" is called "startup" in the interface; the settings page explains the pilot flag (rows of that session are marked as pilot data and left out of the analysis).
8. The effect that made the big disc swell after each finished tutorial step is removed.

Logs: events `tutorial_fail`, `tutorial_module_restart`, `tutorial_redone`; `tutorial_step` gains `module`.

Checked by screenshot tour (`-researchTourSpecials -researchTourFail`: the bot plays all modules and makes one wrong strike in module 1). Not yet played by a person.
