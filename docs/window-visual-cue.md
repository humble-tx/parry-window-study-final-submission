# The window level and the picture

A tester noticed that the three precise-window levels (±30, ±60, ±120 ms) "work" at different ring positions. This is a property of the design, not a defect of a build (zipped or not):

- Judging is in milliseconds around the impact. The ring reaches the vertex circle (radius 0.99) at the impact for every level, with the original's ease `r(p) = R_end + (R0 − R_end) · sqrt(1 − p²)`.
- A wider window opens earlier, when the ring is still far out (table below), and ends later, after the ring has closed into the centre (it vanishes within 40 ms of impact).
- Distance of the ring beyond the corners when the window opens, in units of the corner radius:

| start-up | −30 ms | −60 ms | −120 ms |
|---|---|---|---|
| 0.5 s | 3.11 | 4.32 | 5.91 |
| 1.0 s | 2.21 | 3.11 | 4.32 |
| 2.0 s | 1.57 | 2.21 | 3.11 |
| 3.0 s | 1.28 | 1.81 | 2.55 |

## In plain words

- Every level shows the same ring at the same speed, and the ring always reaches the corners at the moment of impact. Only the tolerance differs: how early or late a press still counts.
- A wider window therefore *looks* different on screen (a press still counts while the ring is further from the corners). This is not a second variable; it is what a wider window looks like. Removing it would mean changing the ring speed, which would add a different variable (ring speed) that is easier or harder to time.
- Players are never told the window. They learn it by pressing and seeing whether the precise-parry particles appear. So part of the difference between levels comes from the window itself and part from how well the player has worked out the window. The two cannot be fully separated. This is the limitation. At ±30 ms the ring has already gone inside the corners, so the window can hardly be read from the picture and is mostly guessed ahead of time; this is itself a difference between levels.
- The limitation is smaller than it sounds, because the log holds, for every press, how many milliseconds it was before or after the impact. If players use a wide window by pressing earlier, that shows up directly in these numbers and is a result, not an error.
- Manipulation check (did players notice the window changed?): not added as a rating question. Testers report unprompted and consistently that ±120 feels easy and ±30 is very hard (new players); my frequent players find ±30 "okay". Record these remarks in `playtest-notes.md` as informal evidence.

## How to word it in the thesis (draft)

> The three conditions use the same ring animation and speed; the ring always reaches the player shape's corners at the moment of impact. Only the width of the precise window differs. A consequence is that a wider window starts to count while the ring is still further from the corners, so the window is partly visible in the picture, and participants were not blind to the manipulation. Participants were not told the window and could only infer it from the ring and from whether the precise-parry feedback appeared, so part of the difference between conditions may reflect how well participants worked out the window rather than the window alone. We therefore (a) report the timing of every press relative to impact (signed offset in ms) and examine whether participants shifted their presses earlier in wider windows, which we treat as a behavioural result, and (b) note that, at ±30 ms, the ring has closed past the corners and the window can only be anticipated. We did not equalise the visual distance across conditions by changing ring speed, because this would introduce ring speed as a second manipulated variable.

## Options

1. **Keep (current).** Same ring and speed in every condition; only the tolerance differs. The window is learnable from feedback in any design; the ring is the shared reference. State as a limitation; add a manipulation check.
2. **Normalise the visual to the window** (my suggestion): make the ring cover the same distance during the window for every level, i.e. change the speed of the ring's last approach in proportion to the window (±30 ms ring twice as fast as ±60 ms, ±120 ms half as fast). The window then always looks the same, but ring speed becomes a second manipulated variable (a slower ring is easier to time), so the effect of tolerance cannot be separated from the effect of speed. Needs a design decision and a rewrite of the ring path.
3. **Hide the information** (not possible: the ring is the cue).

Decision pending; option 1 is what v9.2 does.
