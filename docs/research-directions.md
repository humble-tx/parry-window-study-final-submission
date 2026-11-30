# Research directions noted during the project

Ideas and findings that go beyond the current study. Each says where it came from. They are for the discussion and future-work sections and for later projects, not for this study's analysis unless stated.

## 1. The parry window also sets the reward rate

**Observation.** In research mode a stagger, and so the chance to attack, needs every hit of a string to be parried precisely. A narrower precise window therefore lowers how often the player is rewarded, not only how often they parry precisely. In informal play (not study data) the narrow window gave 0–5 staggers per 100 attacks, and players described feeling passive and losing interest. See `iterations.md`, "Informal play of v5".

**Why it matters.** Window duration may change learning through two routes: directly (how precise the timing must be) and indirectly (how often success is rewarded, which affects motivation and effort). In commercial games the two are usually tied together too: in *Sekiro*, deflections build up the enemy's posture. This connects to the competence and reward literature (e.g. Ryan, Rigby and Przybylski, 2006) and to the reward-structure conditions set aside.

**Possible study.** Cross window duration with how strict the reward rule is: stagger after a fully precise string; after a string with no hits and at most one normal parry; or a small immediate counter after every precise parry. Then measure learning and engagement ratings.

**Player view (informal).** One player wanted the hardest window but a looser stagger rule. He separated "how hard the timing is" from "how often I am rewarded", and wanted the first high and the second not too low.

## 2. Wind-up length and press timing

Arrows (2 s) were pressed earlier than swords (1 s) in all pilot sessions, and long wind-ups were parried precisely less often. This matches coincidence-anticipation timing research: slow approaches lead to early responses, fast ones to late (Stolz et al., 2023, and the studies it cites). v5 added continuous wind-ups (0.5–2 s), so press offset can be plotted against wind-up.

Future questions:

- Does the window level change this bias?
- Does a decelerating or accelerating approach change it? Millslagle (2008) is reported to find the largest errors for decelerating stimuli; abstract only, to be checked.

## 3. Cue clarity and divided attention

*Sword Zen*'s authors added the visual rings because playing by sound alone was too hard, and the original splits attention between breathing and parrying. Research mode keeps the rings fully visible and removes breathing. Possible study: audio-only against audio-visual cues, and single against dual task, crossed with window duration.

## 4. Learning fixed patterns against learning timing

Players of *Sekiro*-like games describe their sense of achievement as coming from learning a boss's special moves and fixed combos over many deaths. Two kinds of learning are involved:

- **Timing calibration:** how precisely presses match impacts.
- **Pattern learning:** recognising and remembering a sequence.

If every attack is logged with its kind (random, named combo, special), the two can be analysed separately, and one can ask whether window duration affects them differently.

## 5. Where players look

Two players independently said they did best when looking at the centre and following the ring in peripheral vision. This could be studied with eye tracking (gaze on the target against gaze on the ring) across window levels.

## 6. Free choice of window level: testers drifted to the narrowest level

**Observation (informal, from logs).** In the first three testers' sessions on older builds, 24 of 25 complete rounds (at least 90 attacks, tutorial excluded) were played at the narrow level (±30 ms); the one exception was a single medium round. I report that testers started at the default medium level and, when offered the easier (wide) level, mostly did not want it and asked for something harder; most also turned the special attacks on. In the later v8.7 sessions the levels were played in other orders (e.g. medium → narrow → wide), so this is not a stable pattern across builds. To verify: whether the default level of those older builds really was medium.

**Why it may matter.** Medium may already be easy enough to cause a ceiling effect (precise-parry rates at medium were roughly 57–78% in v8.7 rounds). Other candidate explanations, none tested: self-selection (people who agree to test a parry game like challenge); playing in front of I (wanting to show skill); mastery drift (the same level gets boring once learned, cf. competence and flow); order of the levels offered.

**What could test it.** The rating data (satisfaction, frustration, engagement) per level, plus the order and length of play in each session. Many ratings in the logs are exactly 3/3/3. Correction: the rating page has no default value (the three numbers start at 0 and each is typed), so these are typed 3s, possibly "no opinion" or low effort; treat ratings with caution. Possible follow-up: let participants choose their level freely after a standard block and log the choice.
