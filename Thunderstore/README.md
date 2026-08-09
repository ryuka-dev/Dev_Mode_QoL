# Dev Mode QoL

Quality of life fixes for SULFUR's developer overlay (`F3`). Developer mode only - without it the
mod stays inert.

## The free camera keeps the view direction

Vanilla drops the view direction on both sides of the F3 transition, so the free camera starts
facing wherever it was left and the player comes back facing wherever they left. Both hand-overs
now work:

- Entering the free camera continues from the direction the player was looking at.
- Leaving the free camera **after teleporting with `T`** makes the player look where the free
  camera was looking at the moment the overlay closed.
- Leaving the free camera **without** a teleport changes nothing: the player returns to the
  original spot with the original view direction, because the free camera can be far away from it.

The teleport is remembered per free camera session and forgotten every time the overlay opens.

## Escape leaves the overlay

Vanilla only closes the overlay with `F3`. Escape now backs out one layer at a time.

1. Level select list open - the game's own cancel closes the list, as before.
2. Spawn menu open - Escape closes the spawn menu.
3. Free camera only - Escape closes the overlay, exactly like `F3`.

Gamepad cancel behaviour is unchanged.

The game binds both `Escape` and `Backspace` to the same UI cancel. While the spawn menu's search
box has focus those keys belong to the box: `Backspace` deletes a character and `Escape` leaves the
box, and neither closes a menu.

## The overlay follows the game language

The game is fully localized; the developer overlay is not. It labels spawn menu buttons with the
untranslated authoring name - even though it already *sorts* them by the translated one - and level
buttons with the level's authoring identifier only.

- Spawn menu item buttons and the "selected" label now show the item name in the game's language,
  the same one the inventory shows.
- Level select buttons keep their identifier line (`Act_01_Caves 2: MakerSet_Caves_B`) and gain a
  second line with the name the player sees in game (`Caves II`).
- The search box now finds an item by its name in **any** language the game has loaded, as well as
  by its internal asset name. Type `bandage`, `绷带` or `Verband` and the same button shows up.
- Chinese names are also found by their pinyin, so there is no need to switch input method - see
  below.
- Everything is rebuilt when the language is switched.

The overlay also never had the game's font localization, so its labels use a latin-only font and a
Chinese, Japanese, Korean or Cyrillic name draws blank. A label that cannot draw the text it was
given is handed the font the game uses for the current language; a label that already copes keeps
the overlay's original font, so an English game looks exactly as before.

Names come from the game's own localization terms, so they always agree with the rest of the game.
Unit, attribute and mutation buttons, the category buttons and the overlay readouts carry no
translation in the game's data and keep the game's own labels.

## Pinyin search

Typing a Chinese name into the search box means switching input method for one word and switching
back. The search accepts the latin spelling instead, typed the way a Chinese keyboard is typed.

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
over rather than typed, and `qiang` finds 手枪 as well - the match works anywhere in the name. Only
a query written in latin letters is treated as pinyin; a query that already contains Chinese goes
through plain text search.

## Configuration

Settings live in `BepInEx/config/ryuka.sulfur.dev_mode_qol.cfg`.

### InheritOrientationOnEnter

Entering the free camera keeps the direction the player was looking at.

```ini
[1 - Free Camera]
InheritOrientationOnEnter = true
```

### InheritOrientationOnExit

Leaving the free camera hands the camera direction back to the player, but only when the player
was teleported with `T` during that session.

```ini
[1 - Free Camera]
InheritOrientationOnExit = true
```

### CloseWithEscape

Escape closes the spawn menu and the developer overlay.

```ini
[2 - Menu]
CloseWithEscape = true
```

### LocalizeItemNames

Spawn menu item buttons show the item name in the language the game is set to. Turn this off to see
the authoring names instead.

```ini
[2 - Menu]
LocalizeItemNames = true
```

### SearchEveryLanguage

The search box matches an item name in any language the game has loaded, as well as its internal
asset name. Turn this off to search the visible names only.

```ini
[2 - Menu]
SearchEveryLanguage = true
```

### PinyinSearch

The search box also matches Chinese names by how they are pronounced. Only applies to a query typed
in latin letters.

```ini
[2 - Menu]
PinyinSearch = true
```

### ShowLevelNames

Level select buttons get a second line with the level name the player sees in game.

```ini
[2 - Menu]
ShowLevelNames = true
```

### VerboseLogging

Logs every camera hand-over, overlay close and localization pass. Diagnostics only, it does not
change behaviour.

```ini
[3 - Diagnostics]
VerboseLogging = false
```

## Compatibility

Only touches the developer overlay, so it does not interact with gameplay mods. It patches
`DevToolsManager` and the developer level list, reads the game's localization data, and adds
nothing to the normal game loop.

## Credits

Pinyin readings are derived from the Unicode Han Database (Unicode License). The pinyin search
behaviour follows [Just Enough Characters](https://modrinth.com/mod/justenoughcharacters).
