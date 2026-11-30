# Rules v8.7

Changes from v8.6:

- Red hold requirement: 0.75 s (1 s in v8.6 made the red attack too hard to block; 0.5 s in v8.5). Tutorial text updated.
- Red isolation: a red attack appears only after the previous attack has landed (0.3 s margin), and no other attack appears until the red one has landed. After it, strings continue under the usual rules.
- Settings page: the quick-counter toggle is removed (it lives in the menu, key C).
- Developer: `-researchBuildDir` build option; tour rounds of 40 attacks.

Check: a tour session of 40 attacks, 2 red, 0 overlaps between a red attack's spawn-to-landing span and any other attack's spawn or landing.
