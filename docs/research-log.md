# Research log

The entries follow the order in which the work happened, in stages. Commit hashes refer to my development repository.


## Entry template

```
### Stage N  (short title)
What I did:
What I observed / decided:
What went wrong or surprised me:
Next:
Files / commits:
```

## Entries

### Stage 1  (start: reconstructing the original)
What I did: Started practical work. Reconstructed the free game *Sword Zen* (劍入禪境, Global Game Jam 2021) into a Unity project with AssetRipper; kept a copy as an untouched baseline and made `ParryPapi` as the working project. Initialised Git.
What I observed / decided: The project is adapted from this existing game by other authors, so the thesis must separate their work from mine (`provenance.md`).
Next: Decide the research direction and build a version that can log key presses.
Files / commits: `c33d26f` (README and .gitignore only).

### Stage 2  (research direction and design)
What I did: Settled the direction: how the duration of the parry window changes the way a player learns to parry. Wrote the project scaffold (README, provenance, protocol, decision log) and a draft of the research questions.
What I observed / decided: Vary the parry window duration only; reward held constant; test single parries, not chains; log every key press, not only the result; audio-visual cues and rhythm kept as part of the baseline. Added a secondary question on self-reported satisfaction and frustration.
Next: Build the research mode.
Files / commits: `bd17a32`; `decisions.md`.

### Stage 3  (research mode v1–v4, first pilot play)
What I did: Built research mode. v1 replaced the original judgement with a parry on Space, three window levels (±30 / ±60 / ±120 ms), random seeded attacks, energy as health, a charged attack, and ~1 ms key logging. v2 added strings of attacks and a Sekiro-like penalty for repeated presses; v3 longer strings and less energy per parry; v4 shorter particles. Played my own pilot rounds (medium window).
What I observed / decided: v1 felt too easy: almost every parry was precise and each was followed by 4–5 s of waiting, which risks a ceiling effect. v2 felt better but still too easy; strings of 2–6 hits and +2 energy per precise parry. Particles filled the screen and got in the way of judging timing.
What went wrong or surprised me: At the first build the screen was black because the full-health disc covered the player triangle (fixed in `2fde95c`). The v1 log folder was deleted by mistake before an automated test, so v1 is known only from my own report.
Next: Record the iterations and look at the arrow and sword timing.
Files / commits: `8502d31`, `2fde95c`, `23f52da`, `bffee0e`, `1c65f22`; `iterations.md` v1–v4.

### Stage 4  (documentation, the original's real name, arrows versus swords)
What I did: Wrote the iteration record, one rules file per version, the tuning history and the playbook for how to run the project. Played more pilot rounds and replayed an archived build. Checked who made the original game and what it is.
What I observed / decided: The original is *Sword Zen*, a free Global Game Jam 2021 game, not a commercial one. In every pilot session arrows (2 s wind-up) were pressed earlier than swords (1 s wind-up); kept as an exploratory observation, not a result. The cue clarity (fully visible ring) may make precise parries easy; not tested.
What went wrong or surprised me: My own account of the arrow and sword difference (source `playtest-notes.md`): with a long wind-up the attack feels as if it is "about to land", and pressing later feels uneasy; a short wind-up leaves no time for that feeling. A very short wind-up (about 0.5 s) might push the mean press later; not tested.
Next: Make wind-up length continuous so that press offset can be plotted against it.
Files / commits: `f7dfdf4` to `a04ee22`; `iterations.md`, `rules/`, `tuning-history.md`, `decisions.md`.

### Stage 5  (v5; first play by other people)
What I did: Built v5, with optional wind-ups spread over 0.5–2 s and the original sounds kept locked to the impact; checked it with automated rounds. Three friends (jin, alex and Jiang) played v5, and two of them (alex and Jiang) were interviewed. Wrote down the origin of the name *Finding* (the original authors' working title).
What I observed / decided: This first play was used to improve the prototype. Short wind-ups were parried precisely far more often than long ones; the first hit of a string was missed most; with a narrow window almost no staggers happened, so the player gets little chance to attack; normal and precise parries sounded the same. Decided to ask for satisfaction, frustration and engagement after every round and to read them as change within one person.
What went wrong or surprised me: One friend's laptop ran at 110–120 fps instead of 165. Each friend chose levels freely, so the sessions are not comparable.
Next: Fix what the first play showed (v6).
Files / commits: `8320b97`, `51d7ed8`; `iterations.md` v5; `research-directions.md`.

### Stage 6  (v6 to v8.2)
What I did: Recorded the findings of the first play. Built v6 (same final approach for every ring, distinct feedback, codes, ratings in the game), v7 (one shared ring curve, blue and red attacks, counter, tutorial), v7.1 (English interface), v8 (original ring path and big disc, mandatory tutorial, original-style title), v8.1 (tutorial in eight restartable modules) and v8.2 (parry while charging, constant normal band, cue sounds for every attack). Jiang and jin played again, and I played v7.1 to v8.2. I also replayed the original: its tutorial has very few bilingual lines, a square turning once a second, and a background disc that shrinks and lightens when the player succeeds (the feedback that shows they got it). The research tutorial was redesigned after it.
What I observed / decided: The slow-down in v6 felt jarring; v8 returns to the original ring start and ease, and accepts that fast attacks reach the zone faster (a speed effect to be reported). Principle: stay faithful to the original and change only what the study needs.
What went wrong or surprised me: The automated tour used for checks bypassed the code screen, so the Enter bug was missed until I played it.
Next: Sounds and particles (v8.3 onwards).
Files / commits: `ead0280`, `32da822`, `f7f6ae5`, `1b334d9`, `e57102b`, `a1fd6bc`, `659084a`, `c475c19`; `iterations.md`; `rules/rules-v6.md` to `rules-v8.2.md`.

### Stage 7  (ethics, v8.3–v8.10, more testers, research question reworded)
What I did: Submitted the ethics check. Built v8.3 to v8.7 (particle hold cue instead of the turning triangle, sounds from my own files, precise-parry sound by attack type, red hold 0.75 s, red attacks isolated). Wrote a packaging script so that a tester's build does not contain earlier logs. v8.7 was played by me and by Sean, jin, alex, Jiang and Wzk (Wzk for the first time). Then v8.8 (the interface says parry), v8.9 (blue accepts both keys in either order) and v8.10 (blue start-up 1.0–2.5 s). Reworded the research question around press timing.
What I observed / decided: Players read the information and consent before they play. First-time players had trouble in the tutorial: Wzk left it three times at the very first lesson (module 1, the ten-point strike); jin and alex failed that lesson (holding the attack too long, so 20–30 energy went out instead of 10); Sean restarted modules 52 times and skipped module 6 (counter after a normal parry) four times. The first three testers picked the narrowest window in 24 of their 25 complete rounds; recorded in `research-directions.md`, section 6. Many ratings are 3/3/3, some given within seconds. Some rounds are not comparable because options (specials, wind-up mode) changed between rounds. Decision (`decisions.md`): window duration is the only manipulated variable; other options are player-chosen and logged; analysis compares only rounds with identical settings.
What went wrong or surprised me: Wzk, after being taught each kind of parry, forgot how to parry when the counter lessons came.
Next: Viva; decide which rounds are comparable.
Files / commits: `5a6b64e` to `03e6d49`, `b2a47cd`, `dc08565`, `711f78a`; `tools/package_for_tester.ps1`; `decisions.md`.

### Stage 8  (v8.11–v8.13, viva, browser build v9.0)
What I did: v8.11 (clearer tutorial lines; counter modules repeat how to parry), v8.12 (key icons, shorter lines), v8.13 (my own tutorial wording, icons removed). Made the A4 poster and the talk script; gave the viva. jin played v8.13 (three rounds). Built v9.0: a WebGL browser version with a data download button, because testers would not unzip a package and some have no Windows computer.
What I observed / decided: The supervisor noticed after the viva that the poster title (press timing) differs from the ethics application (learning to parry), and asked whether there will be enough data about learning. My reason for the change: learning is hard to measure with parrying, since new attacks must be learned again and a fixed pattern says little once learned. In jin's rounds the press time moved earlier at the wide window (a hint only).
Next: Browser build for remote testers; a standard second wave.
Files / commits: `0af4fff`, `bd6d01e`, `ef87cbd`, `56bff7b`; `docs/poster/`.

### Stage 9  (v9.1–v10.0, wave-2 protocol)
What I did: v9.1 (browser-stamped key presses), v9.2 (log folder fallback, warning when run from inside a zip), then v9.3–v9.9 for the browser build (picture size, sound levels, download fixes) and v10.0 (automatic saving to a receiving script). Wrote the wave-2 protocol draft and a data-coverage tool. Recorded that the window level is visible to players (a limitation). More testers played the Windows build: Sean (v9.2), P098 (v8.7), lanyu and yyzz (v8.13).
What I observed / decided: Wave 1 is uneven (players chose levels and options, one round per level, different builds), so wave 2 needs one standard session: six orders of the three windows, two rounds per window, the same attack sequence at each round number. The many 3/3/3 ratings are typed choices (the rating page has no default).
Next: Build the study page and test it remotely.
Files / commits: `e2f15ea`, `c4e7de5`, `a1f1615`, `85683ed`, `3790294`, `2e420d6`; `docs/protocol-wave2-draft.md`.

### Stage 10  (v10.1, iPad test, wave 2 v20.0 launched, results, write-up)
What I did: The original authors replied and support the project. Remote web testing only behind a password. Tested on an iPad in the WeChat browser: the attack key and downloads did not work, so phones and tablets are now blocked. Built **v20.0**, the study page for wave 2: nickname, balanced order from the receiving script, six fixed rounds, four ratings, free play after six; then fixed the text boxes. Friends played, and Daniel Howe allowed a recruitment post in the CCI Slack #general channel. v20.1 (safer uploads) was built but not released. Analysed the data and made the wave-2 figures; redrew the wave-1 figures with all wave-1 data (10 players, 70 rounds). Fixed a data cut-off, re-ran the scripts on the final data and wrote the thesis.
What I observed / decided: Several people played only one round because they did not know six were needed; one player switched tabs and lost four rounds. Rule: rounds with a frame longer than 1000 ms count as interrupted and are left out. Results (participants with all three windows): mashing was higher at the narrow window for every one of them; press timing showed no common direction; a longer startup led to an earlier press in almost every round; nobody chose the narrow window as the best. Changed the press-timing measure from the accepted press to the nearest press, because late presses are never accepted at a narrow window.
Next: Submit.
Files / commits: `667d3ea`, `5edf79e`, `0a85372`, `16250a3`, `6b373f3`, `3166d06`, `14041a9`; `tools/wave2_rounds.py`, `tools/wave2_figures.py`; `docs/figures/wave1/`, `docs/figures/wave2/`.
