# v6 plan

Planned after the informal play of v5 (see `iterations.md`). **** "A" = my idea, "C" = a suggestion I accepted, "P" = a pilot player's. Items marked **[decide]** still needed a decision.

## Scope by priority

| Priority | Items |
|---|---|
| **Must** (data quality) | 1 ring path and impact point · 2 distinct outcome feedback · 3 enemy disc stays dark, stagger flash · 4 continuous wind-up as default · 5 participant code and version in log folder names · 6 frame-rate display · 7 end-of-round screen with stats and rating prompt |
| **Should** | 8 tutorial (skippable) · 9 settings panel and pause rules · 10 title screen · 11 sound audition tool (needed for item 2) |
| **[decide]** mechanics | 12 quick counter after a precise parry · 13 blue attacks · 14 red attacks · 15 stagger threshold · 16 fixed combo modules |
| **Later** | 17 boss mode · 18 timing-range diagram in settings · 19 custom window slider |

Time is limited. Each extra mechanic adds code, tests, tutorial steps and analysis.

## 1. Ring path and impact point (A + C)

- **Judgement stays time-based**: precise = press within ±h ms of impact (h = 30 / 60 / 120); normal = guard up at impact (press within 0.5 s before). This keeps the study variable in milliseconds.
- **Impact point = a circle round the player shape**, of radius = the distance from the shape's centre to its farthest vertex. It works for any shape (triangle now; circle or polygon later) (A). It is not drawn (A); the triangle's corners show where it is.
- **Two-phase path** (C, with A's "cotton" idea):
  - **Final phase**, the last ~0.3 s: every attack follows **the same accelerating curve**, from an outer radius to the impact circle. So at any given time before impact the ring is at the same place for every attack, and the precise zone looks the same for fast and slow attacks.
  - **First phase**: from spawn to the outer radius, taking the rest of the wind-up. Fast attacks come in fast and slow attacks slowly.
  - **No sudden speed change** (A): the first phase is shaped so that its end speed equals the start speed of the final phase. A fast attack gradually slows into the final phase (like hitting cotton); a slow one speeds up into it.
- A wider window does **not** move any circle: the impact circle is the same for all levels. The precise zone simply starts a little earlier (ring slightly further out) and lasts a little after impact. Moving the energy ring with the window (A's question) would show the participant which level is active and change the picture between levels, so it is not done.
- Note for the discussion: a decelerating approach may itself affect timing (Millslagle, 2008, abstract: largest errors for decelerating stimuli; to be checked). Here the deceleration happens before the final phase, where timing is judged.
- Exact radii and the final-phase length are set by measuring on screen.

## 2. Distinct outcome feedback (P, A)

- **Sound**: normal and precise parries currently play the same sound. Target: normal = dull "dang", precise = bright, ringing "ding" (like *Sekiro*'s deflect against block). Use the audition tool (item 11) to pick or layer sounds from the original bank. If nothing fits, make a new sound and record it in `provenance.md`. *Sekiro*'s files are **not** extracted (licence; not needed): I can compare by listening in the game or in public videos.
- **Hit particles**: black particles vanish on the black disc. Try a difference (invert) blend: black on white, white on black (A). Fall back to dark red if it looks wrong.
- No early/late indicator (it would change how timing is learned).

## 3. Enemy disc and stagger (P, A)

- The disc stays one dark colour and shows health only by its size (no more greying). This also stops the contrast behind the rings changing during a round.
- On a stagger, the background flashes dark red once (A).

## 4. Continuous wind-up as default (A)

Wind-ups drawn from 0.5–2 s for every attack. Fixed mode stays in the code for reproducing v1–v5.

## 5. Participant code and version (A)

- Code entered at the start (e.g. P01); advise codes, not names. Any list linking codes to people is kept separately.
- Log folder: `session_YYYYMMDD_HHMMSS_<code>_v6`. Code and version are also in `meta.txt` and every row.

## 6. Frame rate (A)

Show the measured frame rate and the display's refresh rate in the menu. Warn if below target (e.g. a laptop on battery, as happened in one pilot). A target frame rate is set in settings and logged.

## 7. End-of-round screen (A, P)

- Styled after the original's ending card ("终") (A), with a one-line thanks to the original authors (A).
- Stats in plain words:
  - precise / normal parries;
  - **hits taken** (the old "hit" confused players: it means the player was hit);
  - deaths and enemies defeated;
  - if specials are on, blue and red results.
- Then the three ratings (satisfaction, frustration, engagement) and "press Enter to continue". Ratings are entered before the stats are shown, if possible.

## 8. Tutorial (A)

- Like the original's: short text at the bottom; each step needs 3 successes. Steps: normal guard → precise parry → charged attack → (if specials are on) blue → red.
- Always medium window. Logged as `tutorial`, not study data.
- "Skip tutorial" in settings for returning players.

## 9. Settings panel and pause (A + C)

- Opened with Esc/Tab, hidden otherwise.
- Contents: window level, specials on/off, mode (study round / boss), skip tutorial, frame-rate target, quit.
- **During a study round**: Esc pauses and asks "continue this round / end this round (logged as interrupted)". Continuing is allowed; the pause and its length are logged. Changing any setting needs the round to be ended first, and the panel says so (A).
- **Boss mode**: pause freely; not study data (A).

## 10. Title screen (A)

In the style of the original's opening (words appearing with weight), with **our own title**, not *Sword Zen*'s. No extra text in the game (A); the credit is on the end screen, in the thesis and in the repo.

## 11. Sound audition tool (C)

A menu page that plays candidate sounds from the bank one by one (block sword / arrow, whoosh, draw-sword, draw-sword-final, attack impact, UI) and simple layers of them, so I can choose the normal and precise sounds by ear.

## 12. [decide] Quick counter after a precise parry (A, P)

Proposed:

- Left mouse within **300 ms after a precise parry** → an instant counter for **5 damage**, no charge, no energy cost, one per precise parry.
- Not after a normal parry.
- A left press used as a counter does not start a charge.

Effect:

- Every precise parry can be rewarded, so the narrow window no longer means "almost never attack".
- The enemy dies more often, hence the "enemies defeated" count.
- This changes the reward structure, so it must be the same in all conditions and fixed before study data.

## 13. [decide] Blue attacks (A)

| Rule | Proposal |
|---|---|
| Look | Blue ring from spawn |
| Damage | 7 (normal attacks 5) |
| Response | Guard and attack keys both down. The judged moment is when the second key goes down, in either order |
| Judgement | Same window as normal parries (±h, and normal if the both-keys moment is earlier but within 0.5 s) |
| Space alone on a blue attack | Fails → hit |
| Both keys on a normal attack | Not a guard → hit (A) |
| Charging | A both-keys press cancels the charge sequence (no energy spent). Other charge rules unchanged: a hit interrupts the charge; the key must be released before charging again (A) |
| Repeated-press penalty | A both-keys press counts as a guard press |
| Clash with quick counter | A left press within 300 ms after a precise parry is a counter, not half of a both-keys press |
| Share of attacks | To decide (e.g. 15%) |

## 14. [decide] Red attacks (A)

| Rule | Proposal |
|---|---|
| Look | Red ring from spawn |
| Wind-up | 1.5–2 s |
| Response | Hold Space at least 0.5 s, then release. The release moment is judged with the same window (±h); a release within 0.5 s before is normal |
| Hold cue | When 0.5 s is reached, the player triangle's outline changes colour (no text) |
| Press | Pressing Space also acts as an ordinary guard press for other attacks and counts for the repeated-press penalty |
| Damage | 7 (to confirm) |
| Share of attacks | To decide |

## 15. [decide] Stagger threshold (P, C)

The current rule is that every hit of a string of 2+ must be precise. Options, all without extra UI:

- a percentage threshold (e.g. 80%, rounded down);
- "no hits taken and at most one normal parry";
- keep it as it is.

Whichever is chosen is a researcher setting, the same for every condition, logged. With a quick counter (12) this matters less.

## 16. [decide] Fixed combo modules (A)

- 2–3 named combos with fixed internal timing, inserted at random between random strings, each about 5 times per round.
- Every attack is logged with its kind (`random`, `combo:<name>`, `blue`, `red`). The main analysis uses random attacks; the others are a second layer, e.g. "does the window change how fast a fixed combo is learned?" (A agreed).

## 17. Later: boss mode (A)

No attack count; ends when the enemy dies; pause allowed. Logged as `mode=boss` and excluded from study data.

## 18. Later: timing-range diagram (A)

A researcher-only settings page with a nested picture:

- each string drawn as a bracket containing its hits;
- the gaps inside a bracket = the within-string interval;
- the space between brackets = the pause before the next string;
- a shrinking-ring icon before each hit = the wind-up.

Each range has a two-handle slider, so the picture explains itself without text. All values are logged. Participants do not change these.

## 19. Later: custom window slider (A)

- Researcher-only, logged with the exact value.
- **Study rounds use the three fixed levels.** If the window varied freely, each person and round would have a different value and learning curves could not be compared. If players chose it themselves, their choice would mix with skill and taste (one pilot player always chose the hardest).
- The three-way analysis I suggested (window level × wind-up length × press offset) works with the three levels.
