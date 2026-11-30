# Prototype iterations

What changed in each version. Full rules of each version are in [rules/](rules/); the decisions behind them are in [decisions.md](decisions.md).

## v0: original game *Sword Zen* (baseline, not my work)

- The reconstructed original, kept unchanged as a baseline. See [rules/rules-v0.md](rules/rules-v0.md).

## v1

- The original judgement replaced by a parry on Space: active at once for 0.5 s, then a 0.5 s cooldown.
- Precise parry within ±30, ±60 or ±120 ms of the impact (three window levels); normal parry if the parry is already active at the impact; otherwise a hit.
- Random attacks, seeded per round: the original arrow (2 s startup) and sword (1 s startup).
- Energy works as health and as the resource for a charged attack.
- Every key press logged with a high-resolution clock (about 1 ms).

## v2

- Attacks come in strings with random intervals; a stagger only after a fully precise string.
- The cooldown replaced by a shrinking precise window for repeated presses within 0.5 s.

## v3

- Strings of 2–6 hits; a precise parry gives +2 energy (was +5).

## v4

- Feedback particles shortened (precise 1.2 s, hit 0.8 s, attack 2.5 s).
- Found in pilot play: arrows (long startup) were pressed earlier than swords (short startup) in every session.

## v5

- Optional continuous startups between 0.5 and 2 s; the original sounds start part-way so that they still end at the impact.
- Satisfaction, frustration and engagement rated after every round.

## v6

- Every ring makes the same final approach to the player shape.
- Participant codes, distinct feedback for precise and normal parries, ratings inside the game.

## v7

- One shared accelerating ring curve.
- Optional blue and red special attacks, quick counter and stagger threshold.
- Researcher panel, first tutorial, title card.

## v7.1

- English interface; screens restyled like the original; Enter on the code screen fixed.

## v8

- Ring: the original start position and ease; impact at the player shape's vertices.
- Player triangle enlarged; the big disc behaves as in the original (grey and size follow health).
- New tutorial (attack, precise parry, blue, red, counter), title in the original's style, bilingual menu and settings.
- No pause; Esc twice leaves a round.
- Quick counter feedback, original particle colours, red attacks spaced, distinct default parry sounds.

## v8.1

- Tutorial in eight restartable modules; tutorial can be redone from the menu; hit particle colour follows the background.

## v8.2

- Tutorial pacing and skip; counter on by default with a longer window; longer red startup; a cue sound for every attack; parry allowed while charging.

## v8.3

- Opening ring shown at once; the turning triangle replaced by a particle hold cue; red startup 2–3 s; precise-parry and red-cue sounds from files.

## v8.4

- Precise-parry sound by attack type; blue back to the normal cue.

## v8.5

- Hold-cue particles drawn in only to the triangle's vertices.

## v8.6

- Red hold 1 s; blue answered by holding Space and clicking.

## v8.7

- Red hold 0.75 s; red attacks isolated (nothing else spawns or lands during one); quick-counter toggle removed from Settings.

## v8.8

- Interface wording: Space is "彈反 / parry" instead of "格擋 / guard".

## v8.9

- Blue: both keys count in either order near a blue landing; no mash penalty on the blue press.

## v8.10

- Blue startup 1.0–2.5 s.

## v8.11

- Clearer tutorial lines for blue and red; counter modules repeat how to parry.

## v8.12

- Key icons and shorter tutorial lines; "the moment the attack lands" replaces "the ring touches the corners".

## v8.13

- Icons removed; tutorial lines reworded; counter modules in two line pairs.

## v9.0

- Browser (WebGL) build of the same project, with a data download button. See [web-build.md](web-build.md).

## v9.1

- Browser build: key presses stamped by the browser.

## v9.2

- Log folder fallback; data location shown; warning when run from inside a zip.

## v9.3 and v9.4 (browser build)

- Fixed 16:9 picture with black bars; default picture size 1920×1080.
- Recordings included in the browser build (they had been missing); loudness of the sound effects evened out.

## v9.5 (browser build)

- Mouse position matches the picture.

## v9.6

- Windows and browser builds always built together with the same version number.

## v9.7

- The code-entry page shows only the version number.
- After a data download the menu shows for 10 s whether it worked.

## v9.8

- Data download fixed (log files read while still open).

## v9.9

- Download: one clear line for the player.
- Sound levels in the browser build corrected; precise-parry sound slightly louder than the others.

## v10.0

- Data saved automatically after every round to a receiving script, so players do not have to send files.

## v10.1

- Automatic saving tested end to end.
- Found on an iPad: the attack key and downloads do not work, so phones and tablets are not supported.

## v20.0 (the study page for the second wave)

- Nickname page; the receiving script gives each nickname one of six balanced orders of the three windows.
- Six fixed rounds, two per window; the same attack sequence at each round number.
- Four ratings after every round; "Which window felt best?" after the sixth; free play after six.
- Phones and tablets blocked.
- Taller text boxes on the nickname page.

## v20.1 (built, not given to participants)

- Uploads time out and retry by themselves; the status line says when data are still being saved.
- The log records the start time in UTC and the consent notice.
