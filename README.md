# Tracking Camera

A mod for [Juno: New Origins](https://www.simplerockets.com/) that adds a ground camera, like the ones that film real rocket launches. It stands at a fixed place on the ground, follows your craft and zooms by itself, so the craft stays about the same size in the picture as it flies away.

The mod is still in development and has no release yet. To use it now, build it yourself (see [Building](#building)). It has been flown on Juno 1.4.203, on a Mac.

## Using it

Press the tracking camera button in the flight button bar to open the panel. Pressing a position also switches to the camera. It is in the game's own list of camera views too, and you leave it like any other view. Craft don't need the mod, and the game's own views stay as they are.

### Position

- **Eight arrows** put the camera on the ground around the craft. Up is the direction of travel, or the launch heading when the craft is slow. **Far** switches them between a near and a far distance.
- **The button in the middle** puts the camera on the ground below the craft, looking up. It works from 500 m above the ground.
- **Pad** puts the camera at a set distance and direction from the launch pad.

The camera stays where you put it. Press an arrow again to position it anew.

### Zoom

- Hold the slider to the right for closer or to the left for wider. Further is faster, and letting go keeps the zoom. The mouse wheel works too.
- **Fit Craft** makes the whole craft fit in the picture again and aims at its center.
- Staging doesn't change the zoom you set. Parts that stand far away from the craft, such as pad cameras built as parts of a rocket, don't count for its size.

### Focus

- The arrows move the point the camera aims at, 0.5 m per press. Hold one to keep moving.
- After 2 seconds the movement speeds up and moves the craft within the picture. That way you can keep a distant rocket in a corner with its plume in view.
- The button in the middle goes back to the craft's center.

### Camera Drift

Off by default. With **Drift** on, the craft floats slowly around its spot and the camera falls behind a little when it speeds up, as if someone aims it by hand. **Amount** sets how far. There is more drift when zoomed in and when the camera has to follow faster, and hardly any when zoomed out wide.

### Compact

The switch at the top of the panel leaves only the zoom slider and the focus arrows, in a smaller window.

## Settings

All settings are in the panel and are remembered between flights.

| Setting | Default |
|---|---|
| Pad Distance | 3 km |
| Pad Bearing: compass direction from the pad to the camera | 180° (south) |
| Near | 10 km |
| Far | 300 km |
| Forward Angle: how far ahead of sideways the two forward diagonals are | 65° |
| Aft Angle: how far behind sideways the two aft diagonals are | 55° |
| Zoom Speed | 1.5x per second |

Pad Distance and Pad Bearing are also in the game's settings menu, under Mods.

## Good to know

- When the craft is below the horizon, the camera waits at the horizon and picks the craft up again when it rises.
- The camera works on the planet it stands on. If you switch to a craft on another planet, the game goes back to a normal view.
- Very far away and zoomed in, small craft can shake slightly, because of the limited precision of positions in the game.
- Mods that change the field of view, such as InGameFovChanger, can get in the way of the zoom.

## Building

You need Unity 2022.3.62f3 and the Juno ModTools, which are not in this repository. Import the ModTools into the project, then save the mod from the Mod Builder window. The mod doesn't need Harmony.

On a Mac with Unity and the Steam version of Juno in their usual places, and after opening the project in Unity once, these check the code without Unity:

```bash
tools/check.sh
```

```bash
tools/test.sh
```

The first compiles the mod against the game and the ModTools, the second runs the maths tests. How it all works is in [DESIGN.md](DESIGN.md) and [DESIGN_POSITIONS.md](DESIGN_POSITIONS.md), and the steps for a test flight are in [TESTING.md](TESTING.md).

## Credits

By Dooiereier.
