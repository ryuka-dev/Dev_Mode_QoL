# Changelog

## 1.2.0

- The spawn menu search now finds Chinese item names by their pinyin, typed the way a Chinese
  keyboard is typed: full syllables (`shouqiang`), initials (`sq`), the two mixed (`shouq`,
  `sqiang`), a syllable left half-typed (`shouqia`), and `zh`/`ch`/`sh` typed in full (`shq`).
  Characters read several ways match on any of them, so both `xdq` and `sdq` find 霰弹枪.

## 1.1.0

- The developer overlay now follows the game language.
  - Spawn menu item buttons and the selected entry label show the translated item name.
  - Level select buttons keep their identifier line and gain a second line with the level name the
    player sees in game.
  - Labels are rebuilt when the language is switched.
  - Labels whose own font cannot draw the translated name - the overlay ships a latin-only font,
    so Chinese, Japanese, Korean and Cyrillic names came out blank - are given the font the game
    uses for the current language. Labels that already cope are left alone.
- The spawn menu search now finds an item by its name in any language the game has loaded, as well
  as by its internal asset name.
- Fixed: `Backspace` in the spawn menu search box closed the menu instead of deleting a character.
  While a text field has focus, `Escape` and `Backspace` now belong to the field.

## 1.0.0

- The developer free camera (`F3`) now continues from the direction the player was looking at.
- After teleporting with `T`, leaving the free camera hands the camera direction back to the player.
  Without a teleport the player keeps the original view direction.
- Escape closes the developer overlay, and closes the spawn menu first when it is open.
