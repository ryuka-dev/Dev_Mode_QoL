# Dev Mode QoL

Quality of life fixes for SULFUR's developer overlay (`F3`, developer mode only).

Built against SULFUR **v0.18.5** and BepInEx 5.

## Features

### 1. The free camera keeps the view direction

Vanilla copies the player camera rotation onto the dev camera when the overlay turns on, but the
camera controller keeps its own pitch/yaw state and overwrites the transform on the next frame, so
the free camera actually starts at whatever direction it was left at. Leaving the overlay caches the
player's look direction and then never restores it.

This mod makes the hand-over work in both directions:

| Situation | View direction on the way back |
| --- | --- |
| Entering the free camera (`F3`) | Continues from the direction the player was looking at. |
| Leaving the free camera after a teleport (`T`) | The player looks where the free camera was looking at the moment the overlay closed. |
| Leaving the free camera without a teleport | Unchanged - the player returns to the original spot and keeps the original view direction. |

The teleport flag is per free camera session: it is cleared every time the overlay turns on.

Directions are applied through the game's own `RotateTowardDirection`, which also updates the
controller's internal pitch/yaw, and are clamped to the target controller's own vertical limits so
the first mouse movement afterwards does not snap the camera back.

The player direction is read from the transform the player's camera controller rotates - the same
one `Player.DirectionLooking` reads through `cameraControls` - and not from `Player.cameraRoot`,
which the game samples when it places the dev camera but which only carries the animated camera bob.

### 2. Escape leaves the developer overlay

Vanilla only closes the overlay with `F3`. Escape now peels off one layer at a time:

1. Level select list open - closed by the game's own cancel handling (unchanged).
2. Spawn menu open - Escape closes the spawn menu.
3. Free camera only - Escape closes the overlay, exactly like `F3`.

Gamepad cancel behaviour is unchanged.

The game binds both `Escape` and `Backspace` to the same UI cancel, which is the event this mod
hooks. Two things follow from that, and both are handled:

- **`Backspace` never closes anything.** Peeling off a menu layer is `Escape`'s job. The game's own
  handling of the event is left alone, so `Backspace` still closes the level select list exactly as
  it did before this mod.
- **`Backspace` in the search box deletes one character.** A text field reads a cancel as "stop
  editing and put back the text you started with", so one `Backspace` used to throw away everything
  typed so far. The field deletes the character on its own; the cancel is simply stopped from
  undoing it, and only for the developer overlay's own search box.

`Escape` does reach a focused search box, which uses it to stop editing. Only once the box has let
go does `Escape` start closing menus.

### 3. The overlay follows the game language

The game is fully localized, but the developer overlay is not: it labels spawn menu buttons with the
untranslated authoring name even though it already *sorts* them by the translated one, and it labels
level buttons with the level's authoring identifier only.

| Element | Vanilla | With this mod |
| --- | --- | --- |
| Spawn menu item button | `Bandage` | The item name in the game's language, the same one the inventory shows. |
| Selected entry label | `Bandage` | Same. |
| Level select button | `Act_01_Caves 2: MakerSet_Caves_B` | Same line, plus a second line with the name the player sees in game (`Caves II`). |
| Search box | Matches the visible name | Matches the item name in **any** language the game has loaded, plus the internal asset name, plus how the Chinese name is pronounced. |

The level button keeps its identifier line because that is what a developer needs to find a specific
level; the translated name is added under it rather than replacing it.

Names come from the game's own localization terms (`Items/…`, `Environments/…`), so they always
agree with the rest of the game, and every label is rebuilt when the language is switched.

The overlay also predates the game's font localization: it carries no `FontLocalizer`, so its
labels keep the latin font baked into the prefab and a translated name draws blank in Chinese,
Japanese, Korean or Cyrillic. A label whose own font cannot draw the text it was given is handed
the font the game resolved for the current language (`AsyncAssetLoading.fontCache`, the same asset
`FontLocalizer` hands the rest of the UI). Labels that already cope keep the overlay's original
font, so an English game looks exactly as before.

Unit, attribute and mutation buttons carry no translated name in the game's data and keep the
game's own labels. So do the category buttons and the overlay's readouts, which are developer
strings with no translation to follow.

### 4. Pinyin search

Typing a Chinese name into the search box means switching input method for one word and switching
back. The search accepts the latin spelling instead, typed the way a Chinese keyboard is typed:

| Typed | Finds | Why |
| --- | --- | --- |
| `shouqiang` | 手枪 | full syllables |
| `sq` | 手枪 | initials |
| `shouq`, `sqiang` | 手枪 | the two mixed |
| `shouqia` | 手枪 | a syllable left half-typed |
| `shq` | 手枪 | `zh`/`ch`/`sh` typed in full |
| `xdq`, `sdq` | 霰弹枪 | 霰 reads *xiàn* or *sǎn*; either works |
| `lvjian`, `lujian` | 绿箭 | ü is spelled both ways |

A character with several readings matches on any of them, spaces and brackets in a name are stepped
over rather than typed, and the match is a substring match like the search it widens - `qiang`
finds 手枪 too. Only a query written in latin letters is treated as pinyin; a query that already
contains Chinese goes through plain text search.

Readings come from a table embedded in the assembly, generated by `Tools/generate_pinyin_table.py`
from data derived from the Unicode Han Database. It covers U+4E00–U+9FFF, which is simplified and
traditional Chinese; 20,924 characters carry 27,084 readings in 77 KB. A missing or unreadable
table costs pinyin search and nothing else.

`Tests/PinyinMatching` exercises the matcher without the game - the matcher and the table reader
only use the base class library, so they compile and run on their own.

### 5. Every item is in the spawn menu

Some items the game ships cannot be found in the spawn menu at all - `Dinner Jacket` is one of them.
The overlay never asks the item registry what exists. It asks the asset system for everything
carrying the `ItemDefinitions` label, sorts the results into categories, and then drops any item
whose `includedInEarlyAccess` flag is off before it builds the buttons.

That flag is read in exactly one place in the entire game: that filter. It changes no drop table, no
vendor, no recipe and no save. So an item that shipped without anyone flipping the flag back on is a
completely normal item that only the developer overlay refuses to list. In v0.18.5 that is 17 items:
`Dinner Jacket`, `Robot Cooking`, `ShopKey`, both `NotUse` weapons and twelve oils and scrolls.

This mod completes the list right before the game turns it into buttons:

| Step | What it does |
| --- | --- |
| Item registry sweep | Offers every item in `ItemDatabase` - the registry `ItemId` indexes - to the game's own categorisation. Anything the label pass missed gets filed under the category the game itself would pick. |
| Early access filter | Turned off for the length of that one method, by lifting the flag and putting it straight back afterwards. Nothing outside the overlay ever sees a value the game's data did not put there. |

Items the game leaves out **on purpose** stay out: a weapon flagged as not usable by the player is
still skipped, because the decision is still made by the game's own code. The demo filter next to
the early access one is left alone as well - in a demo build an excluded item really is absent, and
the game refuses to spawn it anyway.

Because the sweep starts from the registry rather than from a list of known names, an item added in
a future game build is picked up without changing this mod, whichever of the two gaps it falls into.

## Configuration

`BepInEx/config/ryuka.sulfur.dev_mode_qol.cfg`

| Key | Default | Meaning |
| --- | --- | --- |
| `1 - Free Camera / InheritOrientationOnEnter` | `true` | Inherit the player view direction when entering the free camera. |
| `1 - Free Camera / InheritOrientationOnExit` | `true` | Hand the free camera direction back to the player after a teleport. |
| `2 - Menu / CloseWithEscape` | `true` | Escape closes the spawn menu / the overlay. |
| `2 - Menu / ShowEveryItem` | `true` | The spawn menu lists every item in the game's item registry. |
| `2 - Menu / LocalizeItemNames` | `true` | Spawn menu item buttons show the translated item name. |
| `2 - Menu / SearchEveryLanguage` | `true` | The search box matches item names in any loaded language. |
| `2 - Menu / PinyinSearch` | `true` | The search box also matches Chinese names by their pinyin. |
| `2 - Menu / ShowLevelNames` | `true` | Level buttons get a second line with the in-game level name. |
| `3 - Diagnostics / VerboseLogging` | `false` | Log each hand-over and localization pass. Diagnostics only. |

## Building

The project is a legacy-style C# project targeting .NET Framework 4.7.2 and is built with MSBuild.

Paths are resolved through `Directory.Build.props` and can be overridden on the command line:

```
msbuild "Dev Mode QoL.csproj" /p:Configuration=Release
msbuild "Dev Mode QoL.csproj" /p:Configuration=Release /p:DeployToSulfurProfile=true
```

| Property | Default |
| --- | --- |
| `SulfurGameDir` | `D:\SteamLibrary\steamapps\common\SULFUR` |
| `SulfurGaleProfileDir` | the Gale profile used for mod development |

`DeployToSulfurProfile=true` copies the built assembly into the BepInEx profile and the
`Thunderstore` folder.

## Notes

- Developer mode only. Without it the overlay never turns on and the mod stays inert.
- Everything is driven by the dev tools lifecycle (`TurnOn`, `TurnOff`, `TeleportPlayer`,
  `ShowOptions`, `HideOptions`, `SpecialCancel`, `PopulateSpawnMenuItems`, `AfterListsPopulated`,
  `SetFilter`) and by the game's own language switch notification; no polling and no scene or
  object name guessing.
- The spawn menu is built once per game session, so `ShowEveryItem` applies from the next session.
  The flag it lifts is put back by a Harmony finalizer, so it is restored even if the game's own
  population throws.
- Every private field the plugin reads (`cameraController`, `levelPanel`, `selectorButtons`,
  `selectedText`, `filterInputField`, and the three on `SelectorButton`) is optional: if a future
  game build renames one, the affected step degrades instead of failing.
- The only patch outside the game's own code is a prefix on `TMP_InputField.OnCancel`. It answers
  for the developer overlay's search box and nothing else, and lets the cancel through whenever
  that cannot be established.
- The level list is filled from a closure, so there is no named method to hook. It is found by its
  signature at load time; a build without a match logs a warning and keeps the vanilla labels.
- Search across languages covers the languages the game currently has in memory. The game keeps all
  of them loaded by default, so in practice that is every language it ships.

## Third-party data

`Localization/PinyinTable.bin` is generated from character readings derived from the Unicode Han
Database (Unihan), which is distributed under the Unicode License. `Tools/generate_pinyin_table.py`
reads that data through [pypinyin](https://github.com/mozillazg/python-pinyin) (MIT); pypinyin is a
generation-time dependency only and is not shipped with the mod.
