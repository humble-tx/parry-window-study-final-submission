# Data

Raw logs go in `data/raw/`. **Never edit raw files by hand**; derived files go elsewhere and say how they were made.

## Where the game writes logs

The research build writes one folder per run next to the game: `ParryLogs/session_YYYYMMDD_HHMMSS/` (in the editor: `<project>/ParryLogs/`). Copy whole session folders into `data/raw/` unchanged.

Each folder has:

- `meta.txt`: build commit, screen and refresh rate, vsync, input mode, all game parameters.
- `attacks.csv`: one row per enemy attack.
- `presses.csv`: one row per key press or release.
- `events.csv`: block start and end, deaths, new lives, attacks fired, enemy defeated, etc.

Times are in **seconds since the start of the block**. Offsets are in **milliseconds, press time minus impact time** (negative = early, positive = late). `pilot = 1` marks tuning play, which is **not study data**. `source = bot` rows come from the developer autotest and are never study data.

## `attacks.csv`

| Column | Meaning |
|---|---|
| block, condition, precise_half_ms, pilot | Block number in this session, condition label (narrow / medium / wide), precise half-window in ms, pilot flag |
| attack_idx | Attack number within the block (1…N) |
| string_id, string_pos, string_len | Which string (combo) the attack belongs to, its position in it, and the string length |
| life, enemy_round | Which player life and which enemy (both restart after a death; enemy_round also increases when the enemy is defeated) |
| type, startup_s | Sound family (arrow or sword) and the wind-up in seconds. Fixed mode: arrow 2 s, sword 1 s. Continuous mode (from v5): wind-up drawn from 0.5–2 s; up to 1 s uses the sword sound, longer the arrow sound |
| windup_mode, cue_seek_ms | `fixed` or `continuous` (from v5). How many ms the wind-up sound was started into its recording so that it still ends at the impact (wind-up shortened, plus any frame delay) |
| gap_s, after_stagger | Time from the previous impact to this impact; 1 if this string followed a stagger (3 s) |
| spawn_t, land_t | Wind-up start and impact time |
| outcome, resolve_t | precise / normal / hit, and when it was decided (a hit is decided at impact + half-window) |
| accepted_press_t, accepted_offset_ms, accepted_half_ms | The guard press that counted (precise, or the press whose guard was up for a normal parry), and the precise half-window in force for a precise press after any repeated-press shrink |
| first_press_offset_ms, guard_presses | First guard press of any kind during this attack, and how many guard presses there were (including ignored ones): basis for the mashing measure |
| state_at_land | guard / charging / idle at the moment of impact (blank if a precise press resolved the attack before impact) |
| energy_before, energy_after, enemy_hp_after | Resources around this attack |

## `presses.csv`

| Column | Meaning |
|---|---|
| t, frame_t, source | Press time from the ~1 ms poller (`raw`) or the frame (`frame`); frame_t = frame in which the game processed it |
| key, action | guard (Space) / attack (left mouse); down / up |
| status | guard: precise, guard (no precise parry from this press), ignored_charging, ignored_dead, release; attack: charge_start, fire, charge_cancel, ignored_no_energy, ignored_need_release, release (automatic release at 3 s is in events.csv) |
| mash_k, effective_half_ms | Number of guard presses in the previous 0.5 s, and the precise half-window this press got after the repeated-press shrink |
| ref_attack_idx, ref_type, offset_ms | Nearest attack in time and the press offset from its impact |
| energy, charging, life | State when the press happened |

## Measures (planned)

- Success rate = precise parries / attacks, per block and over attack number (learning curve, RQ1). Normal parries reported separately.
- Constant error = mean accepted_offset_ms (early or late tendency); variable error = its standard deviation (Sanders, 2011) (RQ2).
- Mashing: guard_presses per attack and presses with mash_k > 0 (RQ2).
- Attacks needed to reach N consecutive precise parries (RQ3; N to be fixed before data collection).
- Self-ratings are written in the research log after each block, not in these files.

### Cue events (from v5)

`events.csv` also gets two rows per attack from the audio engine:

- `cue_duration`: the length of the sound variant that was played (`sound_ms`).
- `cue_end`: when the engine reported the end of the sound (`end_minus_impact_ms`; frame resolution, can be late after a frame hitch).

They are only for checking that the sound stays locked to the impact. In autotests, `end_minus_impact_ms` was about 770 ms for the sword sound and 365 ms for the arrow sound whatever the wind-up: the recordings run on past the impact by those amounts.

### From v6

- **Folder name**: `session_YYYYMMDD_HHMMSS_<participant code>_v6`.
- **`ratings.csv`**: one row per round.
  - Columns: `block`, `condition`, `precise_half_ms`, `pilot`, `participant`, `windup_mode`, `end_reason`, `satisfaction`, `frustration`, `engagement` (each 1–5) and `local_time`.
  - The ratings are typed in the game after the round, before the results are shown.
- **Events**:
  - `pause_start` and `pause_end` (`paused_s`; `ended_round=1` if the round was ended from the pause);
  - `ratings`;
  - `block_end` gains `pauses` and `paused_s`.
- **Times**: a pause shows as a gap in the times. All scheduled times after it are shifted by the pause length.

### From v7

- **`attacks.csv`**: new `kind` column after `type` (`normal`, `blue` or `red`).
- **Conditions**:
  - `custom`: researcher half-window;
  - `tutorial`: tutorial rounds. These are not study data.
- **Events**:
  - `params`: all settings, at the start of each round;
  - `researcher_change`;
  - `counter`;
  - `tutorial_start` and `tutorial_step_done`.
- **`block_end`** adds `counters` and the blue and red results.
- **`presses.csv` statuses**: `both_keys`, `both_keys_precise`, `red_release`, `red_release_precise`, `release_held`, `counter`.

### From v8

- **Events**: `tutorial_step` (step, type), `title_start`, `title_layout`, `menu_open`, `idle` (`no_input_s`, `count`), `idle_end` (`silent_s`), `counter` gains `after_kind`.
- **`block_end`**: reason `quit_midround` when the round is left with Esc twice; the fields `pauses` and `paused_s` are gone, `idle_logs` is added. No ratings row for such a round.
- **Tutorial rounds** (condition `tutorial`) contain precise, blue, red parries and counters; not study data.
- **Ring geometry**: not in the logs; judging is by time. `meta.txt` describes the ring path, shape size and sounds.

### From v8.1

- **Events**: `tutorial_fail`, `tutorial_module_restart`, `tutorial_redone`; `tutorial_step` gains `module` and `restart=1`.
- Tutorial rounds now include deaths and enemy resets like normal rounds. Still not study data.

### From v8.2

- **Events**: `cue_special` (blue/red cue: clip length, delay, seek), `cue_failed`, `tutorial_skipped`; `idle` as in v8.
- **`state_at_land`** may be `guard_charging`; guard presses while charging are no longer `ignored_charging`.
- **meta.txt** lists the cue-sound files in use.
