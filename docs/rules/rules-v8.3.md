# Research-mode rules and parameters: version v8.3

Build: Git tag `v8.3`. As [rules-v8.2.md](rules-v8.2.md) except the following (my feedback on v8.2). Log folders end in `_v8.3`.

1. **Tutorial opening**: the full energy ring is shown from the first second (30 energy, as the first attack module starts with), and energy is never delayed behind the text. The pause between the two attack parts (modules 1 and 2) is 1 s; every other step gap stays 4 s.
2. **Hold cue for Space changed**: the turning triangle is removed. While Space is held alone for 0.12 s, sparse small rectangles (the material of the original's attack particle) drift in a counter-clockwise spiral towards the centre, in the blue of the blue attack; at 0.5 s the stream gets denser (the triangle pulse stays); releasing after a full hold bursts them out from the centre. Reference: the long-press parry of Nine Sols.
3. **Red startup 2–3 s** (was 2.2–3).
4. **Sounds from files** (my own copies, kept in `StreamingAssets/research_sfx/`, **not** in the repository): `precise_parry.wav` (from `C_Steam/199999980b.wav`) replaces every precise-parry sound; `red_cue.wav` (from `s000600035.wav`, 2.98 s) is the red attack's cue and starts together with the attack (no longer aligned to end at impact). Blue still uses the synthesized stand-in. The files in use are listed in `meta.txt`.

Checked by screenshot tour (opening ring, hold particles and burst, no errors in the log); sounds not heard by me.
