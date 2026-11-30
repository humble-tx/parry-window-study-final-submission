# Rules v9.2

No rule change. Logging safety, after a tester reported that no ParryLogs folder appeared:

- The game checks that the `ParryLogs` folder next to the exe can be written; if not, it writes to `Documents\ParryLogs` instead.
- The menu now shows where the data are saved.
- If the exe runs from a temporary folder or from inside a zip (Windows then runs it from a temporary copy that is deleted afterwards, the most likely cause), the code page warns the participant to unzip first (shown in Chinese and English; not checked on screen in this build).
