# Research-mode rules and parameters: version v7.1

Build: Git tag `v7.1`. **Game rules, numbers and logging are identical to [rules-v7.md](rules-v7.md).** Only the screens changed. Log folders end in `_v7.1`.

## Changes from v7

1. **Enter on the code screen works.** In v7 the text field swallowed the Enter key, so I could not get past the first screen. The automated tour had bypassed that screen, which is why the bug was not caught. The key is now read in the game loop, and a clickable "continue" sits under the field. Not yet confirmed by a person.
2. **All new on-screen text is in English** (my request): title, code entry, menu, settings, sound audition, researcher panel, tutorial, pause, ratings and end card. The rating anchors are the protocol's English wording.
3. **Style matched to the original game.** The original shows only centred text in its own font (Kozuka Mincho), light grey, with no frames or buttons. The overlays now follow that:
   - the same font and colour;
   - letter-spaced headings ("S E T T I N G S", "E N D");
   - text-only options that brighten on hover, with a dot marking the chosen one;
   - thin line sliders and a plain underline under the code field;
   - no Unity default grey boxes.
4. The title card reads "PARRY / a study of timing · working title". It is a placeholder until I name the game. The end card's credit line reads "after Sword Zen by Zitao Ye and Xichen Shen".

Checked by a screenshot tour: all screens render in English without clipping, at 165 fps.
