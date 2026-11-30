# Provenance: baseline vs. my additions

This project must always make clear **what is the original game and what is my own work**. Update this file whenever something is added or changed.

## Baseline (not my work)

| Component | Source | Notes |
|---|---|---|
| Game *Sword Zen* (劍入禪境): design, art, audio, code | Zitao Ye (叶梓涛, code and design) and Xichen Shen (沈希辰, audio), 2021 Global Game Jam, NExT Studios site; free on itch.io (https://yezi.itch.io/sz) | Reconstructed into a Unity project with AssetRipper. The reconstruction is a tool-generated copy, not original authorship. *Finding* was the authors' working title: the original Wwise project inside the build is named `Finding_WwiseProject`, in a folder named after the 2021 jam theme "Lost and Found" (see `StreamingAssets/Audio/GeneratedSoundBanks/Windows/SoundBank.txt`). The released title is *Sword Zen*, used. |
| Music | *Crouching Tiger, Hidden Dragon* soundtrack (Tan Dun, Yo-Yo Ma et al.), as credited by the original authors | Part of the original game's audio; played unchanged in research mode. Third-party copyright. |
| Shapes 4.6.0 | Third-party Unity asset | Paid, licensed to me for local use. |
| Post Processing 3.0.3 | Unity package | |
| Wwise 2019.2.7 | Audio middleware | Audio library under `Plugins/x86_64`. |
| Baseline copy | `D:\game\剑入禅境_复刻\导出\ExportedProject` | Do not modify. |

## My additions (to fill in as they are made)

| What | File(s) | Commit |
|---|---|---|
| **Research mode** (new scripts only; no original script edited). Runs only in the scene `ParryResearch`, a tool-made copy of the original scene. Switches off the original breathing (`BreathManager`) and scene timeline (`TickTimeline`) and replaces them with a parry practice loop. | `Assets/Research/*.cs` | see git log |
| Enemy attacks in strings (combos) with random intervals; stagger only after a fully precise string; guard cooldown replaced by a Sekiro-like shrinking precise window for repeated presses; autotest bot. Supersedes parts of the two rows below. | `ParryResearchController.cs`, `ResearchLogger.cs` | |
| Guard on Space, active immediately for 0.5 s then 0.5 s cooldown; precise parry = press within ± a set half-window of impact (the study variable); normal parry = guard already up at impact; otherwise hit. *Replaces* the original rule (left click, ±0.15 s around impact, input accepted only from 0.4 s before impact, silent failure for earlier clicks). | `ParryResearchController.cs` | |
| Enemy schedule: random mix of the original arrow (2 s wind-up) and sword (1 s wind-up) attacks, random gaps, 3 s stagger after a precise parry, seeded per block. *Replaces* the original fixed tick-based sets. | `ParryResearchController.cs` | |
| Energy (0–30) as both attack resource and health; charged attack on left mouse (2–3 s, releases full groups of 10); enemy health 100; death restarts a new life within the block. New mechanics, not in the original. | `ParryResearchController.cs` | |
| Triangle energy display (30 slots) replacing the original rotating square; slow continuous rotation (12°/s) replacing the original 45°-per-second tick. The original background disc (which showed breathing error) now shows enemy health using the original size and grey-level mapping. | `EnergyTriangle.cs`, `ParryResearchController.cs` | |
| Logging: high-resolution clock and ~1 ms background key poller (Windows `GetAsyncKeyState`); CSV logs of every press, every attack and game events. | `ResearchInput.cs`, `ResearchLogger.cs` | |
| Editor helper to create the research scene and build a Windows player that records its git commit. | `Assets/Research/Editor/ResearchSetup.cs` | |
| Optional continuous wind-up mode (menu key W): each attack's wind-up drawn from 0.5–2 s. The ring shrinks over that time, and the original wind-up sound (sword up to 1 s, arrow above) is started part-way through so that it ends at the impact. The original sounds are reused, only cut at the start. Also in both modes: the start of the sound absorbs the frame delay, so it stays locked to the impact. | `ParryResearchController.cs`, `ResearchLogger.cs` | v5 |
| v6: ring path anchored to the player shape (same final approach for every attack, smooth speed); invert-blend shader for hit particles (`Resources/InvertParticle.shader`, new); fixed dark enemy disc and stagger flash; participant code and version in log folder names; pause; in-game ratings (`ratings.csv`); settings panel with frame-rate display and target; sound audition for choosing parry sounds from the original bank. | `ParryResearchV6.cs` (new), `ParryResearchController.cs`, `ResearchLogger.cs`, `EnergyTriangle.cs` | v6 |
| v7: one shared accelerating ring curve (fast attacks appear closer, fade in); white hit particles (invert shader removed); optional blue/red attacks, quick counter, stagger threshold; researcher panel; tutorial; title card (placeholder text); screenshot tours for checks. | `ParryResearchV7.cs` (new), `ParryResearchV6.cs`, `ParryResearchController.cs`, `ResearchLogger.cs`, `EnergyTriangle.cs` | v7 |
| v7.1: English interface; overlays restyled to the original (font, colour, text-only links); Enter on the code screen fixed. | `ParryResearchV6.cs`, `ParryResearchV7.cs`, `ParryResearchController.cs` | v7.1 |

Reused unchanged from the original: the ring prefab and its shrinking curve (re-implemented from DOTween `InCirc`), ring colour, all sounds (wind-up, block, impact, attack, music), particles, background disc, fonts and text objects.

Not yet made: analysis scripts.

Existing helper scripts in `Assets/Editor` (`PlayTest.cs`, `ProjectAudit.cs`) were created during the reconstruction and are tooling, not research code.

## What is published *(proposal, not decided)*

- Local: the full project.
- Submitted repository: only my own scripts, data, analysis and documents; baseline assets not redistributed. The README states where the baseline comes from.
- To confirm with the supervisor / course coordinator: whether this is acceptable, and whether an exemption from sharing code on the university Git applies.

## Rule for the thesis

Any description of the game must say it is a reconstruction of an existing game by other authors (*Sword Zen*, a free Game Jam game, not a commercial one), with my contribution limited to the items listed above.

## About the original game

Developers' own pages, not academic sources:

- itch.io page: https://yezi.itch.io/sz (description, credits, the note to play with headphones and sometimes with eyes closed).
- Bilibili trailer and full playthrough, posted by the 落日间 account: https://www.bilibili.com/video/BV1Lt4y1B7xz/ (no subtitles).
- Post-mortem page and podcast, 落日间 episode 18 (Ye, 2021): https://docs.xpaidia.com/update/podcast/e18 . States that Ye wrote the code, and that the basic play was far too hard until Xichen suggested adding visual cues. The podcast audio has not been listened to.
- Ye, "Re-Reunion: Audio-Gameplay Design" (talk text, June 2021): https://docs.xpaidia.com/ficstruction/undo/re-reunion . Sums up the game as a breathing parameter driving the sound so that "a well-controlled breath sharpens perception"; gives Xichen's full name.
- Xichen's development vlog #037 on Bilibili: https://www.bilibili.com/video/BV16v411s7i6/ (18 min 36 s, no subtitles; marked "no reposting without permission"). Not yet transcribed. Any transcript is kept locally as a research note and is not published here.

## Contact with the original authors

- no contact yet. A short message informing Zitao Ye of this use has been drafted (kept with the thesis notes, not in this repository). Record here when it is sent and any reply.
- Original game's particle prefabs and scene (AttackParticle and EndingParticle start colours, OpenTitle1/2 text objects, tutorial text object) read directly from the game's project files for v8; the title layout was compared with a screenshot of the original's own title in our build.
- Sounds for v8.3, supplied by me from their own collection (D:game音效; the original game or mod it comes from is still to be confirmed by me and written here) (C_Steam 199999980b.wav for precise parries; s000600035.wav for the red cue). Local research use only; they are not committed to this repository and must not be redistributed. The hold-cue design was inspired by my clip of the long-press parry in *Nine Sols* (frames viewed, nothing copied).

## Browser build edits to the original decompiled scripts (v9.0)

`Assets/Scripts/Assembly-CSharp/AkSoundEnginePINVOKE.cs` (each native import also has a managed no-op stub under `UNITY_WEBGL`) and `AkSoundEngine.cs` (four methods forward to `WebAudio` under `UNITY_WEBGL`). Nothing changes for the Windows build.
