# Dev Mode QoL

Quality of life fixes for SULFUR's developer overlay (`F3`, developer mode only).

## The free camera keeps the view direction

- Entering the free camera continues from the direction the player was looking at.
- Leaving the free camera **after teleporting with `T`** makes the player look where the free camera
  was looking at the moment the overlay closed.
- Leaving the free camera **without** a teleport changes nothing: the player returns to the original
  spot with the original view direction.

## Escape leaves the overlay

Vanilla only closes the overlay with `F3`. Escape now backs out one layer at a time: level select
list, spawn menu, overlay.

## Configuration

`BepInEx/config/ryuka.sulfur.dev_mode_qol.cfg`

| Key | Default |
| --- | --- |
| `InheritOrientationOnEnter` | `true` |
| `InheritOrientationOnExit` | `true` |
| `CloseWithEscape` | `true` |
| `VerboseLogging` | `false` |

Requires developer mode; without it the mod stays inert.
