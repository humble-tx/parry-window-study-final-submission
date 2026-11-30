# How Parry Window Duration Shapes Press Timing

MSc Computing in the Creative Industries, Creative Computing Institute, UAL — 25/26 Creative Computing Final Project (IU000293).
Xu Tian · Supervisor: Marysia Tańska

The project adds a *research mode* to a reconstruction of the free Global Game Jam 2021 game *Sword Zen* (劍入禪境, Zitao Ye and Xichen Shen). The original game's art, audio and middleware are not included (see [docs/provenance.md](docs/provenance.md)). The original authors were informed and support the project.

Play the study build in a browser on a computer: https://parrywindowstudy.itch.io/parrypapi (password-protected; the password is given in the Moodle submission).

## Abstract

The parry, a defensive press timed to the moment an attack lands, has spread from fighting games to almost every genre, and designers increasingly tune the length of its window. This practice-based project asks how parry window duration changes players' press timing. I compared parry design in five commercial games and added an adjustable window and millisecond key logging to a reconstruction of the game-jam game *Sword Zen*, refining it over more than twenty versions. An exploratory wave of play-tests with ten players was followed by a standardised wave in which participants played narrow (±30 ms), medium (±60 ms) and wide (±120 ms) windows twice each, in balanced orders. In eight participants with complete data, the window changed how often players pressed rather than when: a narrow window led seven of the eight to more repeated presses after misses, while press timing moved in no consistent direction. Only one participant preferred the narrowest window. Across both waves, the longer an attack's startup, the earlier players pressed, by about 45 ms per extra second. Startup length, not only window duration, shapes how hard a parry is.

## The four submission elements

| Element | Where |
|---|---|
| 1. Project code and documentation | Unity research-mode scripts (C#): [`Assets/Research/`](Assets/Research/) (main file `ParryResearchController.cs`); analysis and figure scripts (Python): [`tools/`](tools/), [`docs/poster/make_figures.py`](docs/poster/make_figures.py); documentation: [`docs/`](docs/) |
| 2. Demo video | [`video/`](video/) |
| 3. Thesis | [`thesis/thesis.pdf`](thesis/thesis.pdf) |
| 4. Process development log | [`docs/research-log.md`](docs/research-log.md) (the work in stages), with [`docs/decisions.md`](docs/decisions.md) (design decisions and reasons), [`docs/iterations.md`](docs/iterations.md) (what changed in each version) and [`docs/rules/`](docs/rules/) (the full rules of each version) |
