# Wave 2 protocol: one standard session for every participant

**Why.** The data collected so far (8 participants, 34 rounds after the ethics approval) are uneven: each person played the levels in a different order, with specials on in some rounds and off in others, once per level, on two builds, and many ratings are the untouched default 3/3/3. That is enough for an exploratory look, not for comparing levels. This draft fixes those points. **Nothing here is decided: items marked ▢ need my choice.** Changes to the study design after data collection starts go in [decisions.md](decisions.md).

## The session (about 30 minutes)

1. Consent form read and signed **before** playing (signed copy on the UAL OneDrive; not in the repository). The participant gets a code (P01, P02, ...). No names in the game or in the log folders.
2. Standard tutorial (as in the build).
3. Six rounds of 100 attacks, two for each window level, **in blocks of two rounds per level**: for example narrow, narrow, medium, medium, wide, wide.
4. After every round, the three ratings (satisfaction, frustration, engagement, 1-5), typed by the participant (the build has no pre-selected value; each key press is a choice). Optional: one sentence of reason, asked by the experimenter and written down (the game has no field for it).
5. Short interview afterwards (notes; audio only if the consent form is ticked for it).

## Fixed for everyone

- Same build for the whole wave (▢ choose the version; later builds are not mixed in).
- Specials: the same for everyone ▢ (to confirm). Recommended **on** (more like the real game), with the timing measures computed on normal attacks only; see decisions.md when decided.
- Quick counter on, string lengths, intervals and attack rules as in the build; the same seed per round number so every participant sees the same attack sequence at each position.
- Same instructions text, read from a sheet, not improvised (ask nothing leading; see `thesis/` and the interview notes for the wording to avoid).
- Same kind of device where possible (Windows, keyboard and mouse); record any difference.

## Order of the levels (counterbalanced)

The six possible orders of three levels are each used equally often, so that "played first" (fresh, learning) and "played last" (practised, tired) do not belong to one level:

| Order | Rounds 1-2 | Rounds 3-4 | Rounds 5-6 |
|---|---|---|---|
| A | ±30 | ±60 | ±120 |
| B | ±30 | ±120 | ±60 |
| C | ±60 | ±30 | ±120 |
| D | ±60 | ±120 | ±30 |
| E | ±120 | ±30 | ±60 |
| F | ±120 | ±60 | ±30 |

Participant codes are assigned to orders in turn (P01 = A, P02 = B, ... P07 = A again).

## How many participants

▢ **12** (two per order). Reason: it is the smallest number that fills the six orders evenly twice. With this number the study stays **exploratory**: per-person plots and simple counts ("in how many of the 12 people is the narrow level the hardest?"), not claims of statistical significance. The 8 people already tested may be added as a second, separate group (different procedure), reported separately.

## What is measured and how it will be analysed (stated before the data)

- **Press bias** = median of the press offsets (ms before or after the impact; negative = early), using only the accepted press within ±250 ms of the impact.
- **Press stability (spread)** = interquartile range of the same offsets (smaller = steadier).
- **Precise-parry rate** = precise parries / attacks (reported, but it mostly mirrors the window width).
- **Change over rounds** = round 1 against round 2 of each level, and first third against last third inside a round.
- Ratings per level (with the sentence if collected). Many ratings in wave 1 were exactly 3/3/3 (13 of 32 rounds, three people only 3s); the interview should ask whether 3 meant "no opinion".
- Descriptive per participant first; then the same quantities pooled across participants with the order effect shown. No claim that a level is "best".

## Changes to the game this needs (not built yet; v10)

1. The code entry fixes the order of the levels from the code (no free choice of level in wave 2), and the menu shows only "next round".
2. (Removed: the rating page already has no default value; the many 3/3/3 are typed choices. See the note in research-directions.md.)
3. Log folders named by code only.
4. Specials locked off and the seed tied to the round number.
5. A flag in `meta.txt` marking the session as wave 2.

## Open questions for me ▢

- Specials off for everyone: yes or no?
- Two rounds per level (as above) or three?
- Is it acceptable that participants cannot choose the level in wave 2 (earlier testers did, and tended to prefer the narrow level)?
- Remote (web build, needs consent text inside the page) or in person?
