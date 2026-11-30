# Browser build (v9.0)

A WebGL build of the same project, so participants only open a link (no zip, any computer with a keyboard and mouse, Windows not required).

## Build

```
Unity 2019.4.40f1 (WebGL module installed)
  -executeMethod ResearchWebSetup.PrepareAudio # once: copies the game's sounds (not in git) from the extracted-audio folder
  -executeMethod ResearchWebSetup.BuildWebGL -researchBuildDir Builds/ParryWeb
```

Output: `Builds/ParryWeb/` (about 50 MB, plain static files; `index.html` is the page). Put the folder on any static web host, or test locally with
`python -m http.server 8765` inside the folder and open `http://127.0.0.1:8765/index.html`.

## What differs from the Windows build

| | Windows | Browser |
|---|---|---|
| Sound | Wwise | Wwise cannot run in a browser; each event plays one of its own recordings (picked at random, like the original random containers); the rain/drone/wind ambience loops until its Stop event. **Adaptive music, music states and breathing RTPCs are not reproduced.** My precise-parry and red-cue files play as in Windows. |
| Key timing | polled about every 1 ms on a thread | (v9.1) the browser stamps Space and the left mouse button with performance.now() when they happen (a listener in `ResearchWeb.jslib`) and the game reads that clock, so a press is timed when it is made, not at the next frame; a low frame rate still delays the picture and the judgement, but not the recorded press time |
| Logs | `ParryLogs/` next to the exe | a virtual folder in the browser; the menu has **D · 下載資料 download my data**, which saves one text file `session_….txt` |
| Display | fixed pixel ratio | the page forces a pixel ratio of 1 (a loader problem in 2019.4) |

## Getting the data back

Participants press D in the menu after a round and send the downloaded `.txt`. Split it into the usual files with

```
python tools/split_web_data.py <session>.txt # -> data/web/<session>/attacks.csv, presses.csv, ...
```

Data are lost if the participant closes the page without downloading.

## v9.1 fixes (after my first try)

- Presses were timed per frame, so a slow frame could make a correct press miss: now stamped by the browser.
- Many original sounds were silent: only one of the eight `PostEvent` forms was forwarded; now all string and numeric-id forms are (`tools/webgl_patch_wwise.py`, `Assets/Resources/webaudio_map.txt` carries event ids).

## Not done / open

- No server, no automatic upload (needs an account I own).
- Not tested on Safari, Firefox or phones (a phone has no Space key and left button).
- First test (Chrome in the app's browser pane, software rendering): loads in about 20 s, tutorial runs, about 20 frames per second in that pane (a real GPU is expected to be faster, not measured).
- Ethics and the original authors' consent must be settled before the link is shared (the build contains the original's art and sounds).
