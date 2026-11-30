# Terminology

One set of words for every document about this project. If a word here conflicts with an older file, this file wins. Later entries in `decisions.md` can change it.

## People (testers)

Use the **English nicknames**, which are also the participant codes in the logs. Do not use the Chinese nicknames.

| Use | Also known as | Notes |
|---|---|---|
| jin | 润 | played several times |
| alex | 硕哥 | played twice (once in person) |
| Jiang | 姜 | played several times |
| Sean | – | played remotely |
| Wzk | – | new to the game |
| xu | I | participant code for my own play |

The informal first play is reported only as exploratory background (wave 1).

## Study words

| English | 中文 | Meaning |
|---|---|---|
| parry window duration | 弹反窗口时长 | the study variable, in milliseconds; three levels: narrow ±30, medium ±60, wide ±120 ms (half-window) |
| **press timing** | **按键时机** | what the research question is about: bias, consistency, early or late errors, mashing, and how they change over repeated attempts. Do not write "timing behaviour" / 计时行为 / 即时行为 |
| round | 一轮 | one non-tutorial block of play (normally 100 attacks, or until the player quits). The log calls it a *block*; tutorial blocks have `condition = tutorial` and are not rounds |
| mashing | 乱按 | a guard press with `mash_k ≥ 1`, i.e. another press in the preceding 0.5 s |
| **startup** | **抬手** | how long an attack winds up before it lands (0.5–2 s for normal attacks; red 2–3 s, blue 1–2.5 s). Term from Sun & Zagal (2026): startup, active, recovery. Log field `startup_s`. Older documents and the in-game option ("continuous wind-up mode") say *wind-up*; it means the same thing. New text uses *startup* only |
| stagger | 失衡 | 3 s stun of the enemy after every hit of a string of 2+ hits was parried precisely |
| covariate | 协变量 | something not manipulated that changes along with the window (reward rate, deaths) and is reported next to it |
| `params` | 设置快照 | event written at the start of each block with all its settings; analysis compares only rounds with identical settings |
| study type | 研究类型 | exploratory, practice-based; window duration is the only manipulated variable, other options are player-chosen and logged |

## Tutorial

Tutorial → **part** (A, B, C) → **module** (1–8). The word *step* appears only as a log field (`tutorial_step`, `step=` is numbered 1–11, counting the opening text as step 1). Do not call a module a "block" or a "step".

| Part | Module | Content | Log `step` |
|---|---|---|---|
| (opening) | 0 | read the text, the enemy is silent | 1 |
| **A attack** | 1 | a ten-point strike, then the remaining twenty in one full charge | 2, 3 |
| | 2 | three short strikes, then three full charges | 4, 5 |
| **B parry** | 3 | precise parry ×3 | 6 |
| | 4 | blue ×3 | 7 |
| | 5 | red ×3 | 8 |
| **C counter after a parry** | 6 | after a normal-attack parry ×3 | 9 |
| | 7 | after a blue parry ×3 | 10 |
| | 8 | after a red parry ×3 | 11 |

## Ratings

Satisfaction, frustration and engagement (1–5) after each round. A rating is **flagged** when all three numbers are equal and it was given within a few seconds of the round end. All ratings are reported; flagged ones are listed separately, as "possibly not considered". Repeating the same three questions after every round is a limitation.
