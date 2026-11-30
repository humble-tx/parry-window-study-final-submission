# Research-mode rules and parameters: version v8.4

Build: Git tag `v8.4`. As [rules-v8.3.md](rules-v8.3.md) except (my feedback after hearing v8.3). Log folders end in `_v8.4`.

1. **Precise-parry sounds by attack type**: `precise_arrow.wav` (from `c000006601.wav`) when the attack is of the arrow type, `precise_sword.wav` (from `199999980e.wav`) for the sword type. They replace the v8.3 file, which was too sharp. Normal parries keep the original sound. Type follows the wind-up (long = arrow, up to 1 s = sword).
2. **Blue attacks sound like normal attacks again** (the stand-in blue cue was jarring). Only red has its own cue (`red_cue.wav`, from the start of the attack).
3. **Hold cue**: once the hold is long enough (0.5 s) the particles no longer move in; they stay on the outer ring and turn (same direction as before). Before that: sparse particles drawn in. Release after a full hold: burst, as before.

Sound files stay local (not in the repository). Checked by screenshot tour; sounds not heard by me.
