# Research-mode rules and parameters: version v8.6

Build: Git tag `v8.6`. As [rules-v8.5.md](rules-v8.5.md) except (my feedback):

1. **Hold cue**: particles born before the hold is long enough come from a loose band (1.2–2.4 × the vertex radius) and each reaches the centre exactly at the end of its life, where it vanishes. Particles born after the hold is long enough turn in a loose band around the vertex radius. The cue also shows while the attack key is held (a charge in progress), and the burst on release works then too.
2. **Red hold is 1 s** (was 0.5 s); the tutorial text says so. A red attack lands at least 1.5 s after the previous hit of its string.
3. **Blue rule**: Space pressed while the attack key is already held (more than 0.15 s) is an ordinary guard (so it can answer normal attacks and be held for a red one) and does not answer a blue attack. A press of the attack key while Space is already held answers a blue attack if one lands within 0.5 s, however long Space has been down. Both keys pressed within 0.15 s of each other (either order) still count. Tutorial text: "hold Space, click the left button as it lands".
4. **Developer check** `-researchRingCompare`: yellow, blue and red rings side by side (screenshot in `ParryLogs/_ring_compare`). It shows that the original scene's global post-processing (bloom, chromatic aberration 0.15, i.e. the RGB split) already applies to the special rings; nothing was added. A pure red ring shows the split least, because it has almost only the red channel.

Checked by screenshot tour; not played by a person.
