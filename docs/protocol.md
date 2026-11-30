# Test protocol (DRAFT)

> **Ethics status:** approved through the Creative Computing Institute's ethics process; participants are informed and consent before taking part. The notes are kept with the thesis notes, not in this repository. The "no external participants" line at the end is superseded once clearance arrives.

All values marked **TBD** are undecided. Fill them in **before** collecting data, then do not change them. If a change is unavoidable, record it in [decisions.md](decisions.md) with the reason.

## Design in one paragraph

One player (I) practises parrying under three window durations in a fixed order, while every keypress is logged. Outcomes: learning curve (success per attempt), signed press offset, and button-mashing behaviour. Self-reported satisfaction and frustration are noted after each block. Only the window duration changes; everything else is held constant.

## Conditions

| Condition | Parry window | Notes |
|---|---|---|
| Narrow | TBD | |
| Original | 0.15 s *(full or half width: unverified)* | Baseline value |
| Wide | TBD | |

Held constant: all game parameters other than the precise window (enemy strings and intervals, guard duration and repeated-press penalty, energy and attack rules, stagger; see `meta.txt` of each session), audio and visual cues and feedback, build (git commit), computer, display refresh rate, window size, keyboard, mouse and headphones. If any of these must change (e.g. another computer), record it in the research log for that block and analyse it separately.

## Trials

| Item | Value |
|---|---|
| Attempts per condition | TBD |
| "Learned" criterion | N consecutive successes; N = TBD |
| Attack rhythms | 2–3 patterns; presentation order (blocked or random): TBD |
| Optional test block | Same standard window (original) after each condition, TBD attempts; may be dropped if time is short |
| Rest between conditions | TBD (record start and end times regardless) |
| Condition order | TBD (counterbalancing is limited with a single player; state this as a limitation) |

## After each block

Rate **immediately after the block, before looking at the results** (precise rate, offsets), so that the numbers do not steer the ratings. Write in `playtest-notes.md`, with the real date and time and the log folder. The same three questions every time, with the same anchors, so that blocks can be compared (single-case design: the ratings are read as change within one person, not averaged across people):

| Question | 1 | 3 | 5 |
|---|---|---|---|
| Satisfaction: how satisfying was this block? | not at all | so-so | very satisfying |
| Frustration: how frustrating was this block? | not at all | somewhat | I wanted to throw the keyboard |
| Engagement: how absorbed was I? | bored, mind wandering | half there | fully focused, time flew |

- One sentence on **why** these numbers (the most useful part).
- Anything unusual (interruptions, fatigue, a changed setup).

**Other participants only** (if ethical approval allows any): after the last planned block, say "you may stop now or play one more block if you like" and record the choice and how long they keep playing (a free-choice measure of motivation). Not used for me, whose motivation to keep playing is the research itself. With two or three people this is reported case by case, not as a statistic.

Analysis of the ratings: per-block plots next to the performance measures, described in words; no significance tests.

## Every session records

Date and time, build identifier (git commit hash), window duration, attack rhythm set, display refresh rate, and any deviation from this protocol.

## Known limitations to state in the thesis

- Single player, so learning effects and carry-over between conditions cannot be fully removed.
- I know the hypotheses, so the self-ratings are biased. Reduced, not removed, by rating before seeing results, fixed anchors and a one-sentence reason. Option not yet built: a hidden-condition mode in which the game draws the window level at random and does not show it (only the log records it); the levels may still be guessable from play.
- Massed practice within one or two days (practice spacing affects learning).
- Without a retention test, the main measure is **practice performance**, not long-term learning.
- No external participants (ethical approval timing). Present this honestly as a limitation, not as a design choice.
- **The window level is visible in the picture (reported by a tester).** The ring reaches the player shape's corners at the impact for every level; the window opens 30, 60 or 120 ms earlier, so at a given level the ring is at a different distance from the corners when a press starts to count (e.g. start-up 1 s: 2.2, 3.1 and 4.3 corner radii away at ±30, ±60, ±120 ms), and the ring has already closed into the centre 40 ms after impact, so the late part of the window is judged with no ring on screen. This is how a wider window looks, not a second variable; the same ring and speed are kept so that only the tolerance differs (changing ring speed would add ring speed as a variable). Limitation: players are not told the window and learn it from the ring and the precise-parry feedback, so part of the differences between levels may be how well they worked it out; at ±30 ms the window can only be anticipated. Handling: analyse the signed press offset (ms before/after impact) and report whether presses shift earlier in wider windows. No manipulation-check question: testers report spontaneously that ±120 is easy and ±30 is very hard (record in playtest-notes). Wording draft: `window-visual-cue.md`.
