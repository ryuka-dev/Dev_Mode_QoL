# Dev Mode QoL

Small fixes for SULFUR's developer overlay (`F3`). You need developer mode for any of this. Without it the mod does nothing.

Version 1.2.1 and up need game version 1.1 or newer.

## The free camera keeps your view direction

In vanilla, the free camera opens facing wherever you last left it, and your character's view doesn't follow it when you close it. With this mod:

- Opening the free camera starts from the direction you were looking.
- If you teleport with `T` and then close it, you keep looking where the camera was looking.
- If you close it without teleporting, you're back at your original spot with your original view.

## Escape closes the overlay

In vanilla only `F3` closes it. Now `Escape` does too, one step at a time:

1. If the level select list is open, it closes that (vanilla already did this).
2. If the spawn menu is open, it closes that.
3. Otherwise it closes the overlay, same as `F3`.

If you're typing in the search box, the first `Escape` just takes you out of the box.

`Backspace` is fixed as well. The game treats it as cancel, so it used to close the spawn menu, and pressing it in the search box wiped everything you had typed. Now it deletes one character and leaves the spawn menu open. It still closes the level select list like before.

Gamepad controls are unchanged.

## Hidden items in the spawn menu

The game leaves some items out of its own spawn menu. In 1.1 that's 33 unreleased items, including the `Beluga` weapon, and 5 more that are hidden from the developer tools. This mod lists them all.

You can't spawn the unreleased ones. The game blocks them, so clicking one does nothing. The other 5 spawn normally. None of this changes what shops sell or what enemies drop.

Weapons the player can't use, like enemy guns, are still left out.

## Item and level names in your language

The overlay normally shows internal English names even if you play in another language.

- Item buttons and the "selected" label use the same item names as your inventory.
- Level buttons keep their internal name (`Act_01_Caves 2: MakerSet_Caves_B`) and get a second line with the real one (`Caves II`).
- You can search for an item by its name in any language the game has loaded, or by its internal name. `bandage`, `绷带` and `Verband` all find the same item.
- Names update when you switch language.

The overlay's own font can't draw Chinese, Japanese, Korean or Cyrillic, so those names would come out blank. Labels that need it switch to the font the game uses for your language.

Units, attributes, mutations and category buttons stay in English because the game has no translations for them.

## Pinyin search

You can find Chinese item names by typing pinyin, so you don't have to switch input method for one word. All of these find 手枪:

```text
shouqiang    full syllables
sq           initials
shouq        full syllable, then an initial
sqiang       an initial, then a full syllable
shouqia      last syllable not finished
shq          zh / ch / sh typed in full
```

Characters with more than one reading match on any of them, and ü can be typed as v or u:

```text
xdq   sdq        both find 霰弹枪, because 霰 reads xian or san
zjq   cjq        both find 重机枪, because 重 reads zhong or chong
lvjian lujian    both find 绿箭
```

The match can start anywhere in the name, so `qiang` finds 手枪 too. You can skip spaces and brackets.

## Configuration

Settings are in `BepInEx/config/ryuka.sulfur.dev_mode_qol.cfg`.

### InheritOrientationOnEnter

The free camera starts from the direction you were looking.

```ini
[1 - Free Camera]
InheritOrientationOnEnter = true
```

### InheritOrientationOnExit

After a teleport with `T`, you keep the camera's direction when you close the free camera.

```ini
[1 - Free Camera]
InheritOrientationOnExit = true
```

### CloseWithEscape

`Escape` closes the spawn menu and the overlay.

```ini
[2 - Menu]
CloseWithEscape = true
```

### ShowEveryItem

Lists the items the game hides from the spawn menu. The menu is built the first time you open it, so restart the game after changing this.

```ini
[2 - Menu]
ShowEveryItem = true
```

### LocalizeItemNames

Shows item names in your language. Turn it off to see the internal names.

```ini
[2 - Menu]
LocalizeItemNames = true
```

### SearchEveryLanguage

Searches item names in every loaded language, plus the internal names. Turn it off to search only the names you see.

```ini
[2 - Menu]
SearchEveryLanguage = true
```

### PinyinSearch

Finds Chinese names by pinyin.

```ini
[2 - Menu]
PinyinSearch = true
```

### ShowLevelNames

Adds the in-game level name to the level select buttons.

```ini
[2 - Menu]
ShowLevelNames = true
```

### VerboseLogging

Writes extra details to the log. Only useful when reporting a bug.

```ini
[3 - Diagnostics]
VerboseLogging = false
```

## Compatibility

The mod only changes the developer overlay, so it shouldn't conflict with gameplay mods.

## Credits

Pinyin readings come from the Unicode Han Database (Unicode License). The pinyin search works like [Just Enough Characters](https://modrinth.com/mod/justenoughcharacters).
