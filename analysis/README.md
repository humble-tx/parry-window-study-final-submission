# Analysis (planned)

Convention: **one script per figure**, named by figure; robustness checks live in separate, clearly named scripts. Each script reads from `data/raw/` and writes to `figures/`. No scripts have been written yet; the tool (spreadsheet, R, etc.) is not decided.

| Planned file | Purpose |
|---|---|
| `fig1_learning_curve` | Success rate against attempt number, one line per window duration |
| `fig2_offset_over_time` | Distribution of signed press offsets early vs late in practice, per window duration |
| `fig3_mashing_index` | Presses per attack over practice, per window duration |
| `check_*` | Robustness checks (e.g. changing the success criterion N, excluding the first attempts) |
| `sup_*` | Optional extras (e.g. early variability of offsets vs later success) |
| `sup_offset_by_type` | Signed press offsets for arrows (2 s wind-up) vs swords (1 s), per window duration. Exploratory: added after pilot data (see `docs/decisions.md`) |

Keep to these three figures first; add the optional ones only if time allows.

Analysis choices must be written in [../docs/decisions.md](../docs/decisions.md) **before** looking at the results.
