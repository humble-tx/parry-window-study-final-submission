# Research-mode rules and parameters: version v8.2

Build: Git tag `v8.2`. As [rules-v8.1.md](rules-v8.1.md) except the following (my feedback after a second play and an interview with two players, transcript kept in the thesis notes). Log folders end in `_v8.2`.

1. **Title** reads PARRY / PAPI (from "Parry Papi", not "Puppy").
2. **Tutorial pacing**: after every step the next attack, or the next energy in an attack module, comes `tutorial_step_gap` = 4 s later, the same for every step. Hold Enter 1.5 s to skip the tutorial (event `tutorial_skipped`).
3. **Menu** also has the quick counter on/off (key C); it is **on by default**. Counter window 0.3 → **0.5 s** (interview: too short).
4. **Red attacks**: startup 1.5–2 → **2.2–3 s** (both testers could not react). While Space is held the triangle turns one full circle in the rest of the 0.5 s hold; a full circle means ready (the glow stays).
5. **Normal parry band is constant**: a guard lasts `guard_active_s` (0.5) **plus** the precise half-window, so the normal band keeps its 0.5 s whatever the precise window is. Before, it was 0.5 s counted from the press, so a wider precise window ate into it (0.38 s at ±120). Data from v8 are therefore not exactly comparable for the normal-parry share.
6. **Guard works while charging.** Blue needs both keys pressed within `blue_simultaneity` = 0.15 s of each other; a key already held longer makes the other key an ordinary guard (or an ordinary charge start). Being hit still interrupts a charge. New press status `guard` while `charging`, and `state_at_land` value `guard_charging`.
7. **Cue sounds**: every attack's cue plays on its own emitter (combos had a cue on the first hit only, probably an engine instance limit on one shared object); `cue_failed` is logged if the engine refuses an event. Blue and red have their own cue sounds, played so that they end at the impact (`cue_special` events). Until real files are placed in `StreamingAssets/research_sfx/` (`blue_cue`, `red_cue`; .wav, .ogg or .mp3) a synthesized stand-in is used. Unity audio, off in the original project, is now on for this.

Open: choice of the two sounds (I supply or choose them; source and licence go to provenance), the overlap of cue sounds with parry sounds, whether a counter should cost energy (testers: either is fine).

Checked by screenshot tour and logs (no `cue_failed`, step gaps, title, menu). Not played by a person.
