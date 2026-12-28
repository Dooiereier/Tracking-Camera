# Tracking Camera: design note

Status: prototype written, not yet tried in the game. Game code read: the installed Juno (files of 18 Nov 2026).
**Read** = seen in the game's code. **Calculated** = modelled outside the game. **To test** = only the
game can tell; the prototype below covers these.

## In short

- It can be a real camera view of the game, without Harmony. The game's `CameraController` class is
  public and made to be extended; `CameraManagerScript.AddCameraMode` is public. A small test class with
  everything below compiles against the game's own DLLs.
- The game draws crafts up to 100,000 km from the camera, so distance itself is not the limit.
- The game does not limit the field of view. Our own limit is 0.001°, a picture about 2 m high at 100 km.
  Far below 0.01° the picture shakes: 0.1% of its height at 0.018° and 172 km (measured in flight).
- The main thing left to test is how the ground near the camera looks when the craft is far away.

## How it works

| Piece | Native mechanism |
|---|---|
| The view | Our own `CameraController`, added as a `CameraMode`. The closest stock view is "Fly By - Stationary" (`FlyByCameraController`), whose structure it follows. |
| Per-frame work | The view's own `Update`, called by the game at the start of each frame, also when paused. |
| Settings | `ModSettings`: distance, bearing. Remembered between flights. |
| Panel | The game's inspector panel (`CreateInspectorPanel`) with three sliders and a status line. Shown while the view is selected. |
| Button in the view panel | A build action that adds a button to the game's `ViewPanel` layout, then the public `RegisterCameraButton`. The hook also runs for this nested layout (read). The view keys reach the view either way. |

Stock views, parts and crafts are not changed. Leaving the view restores the normal field of view.

## Your seven questions

**1. A camera many kilometres from the craft**
- *Origin (read):* follows the player's craft, not the camera. Good: the craft stays precise.
- *Drawing the craft (read):* a near camera draws to 10 km and a far camera from there to 100,000 km; both
  draw crafts. To keep the craft from being cut at the 10 km seam, the seam moves to 5 km once the craft is
  more than 7 km away (`NearClipOverride`, a public setting of the view).
- *Ground detail (read):* follows the view's *target*, normally the craft. A view may supply its own target,
  so ours can put the detail where it is needed: at the craft while it is near the ground, otherwise at the
  camera. This changes only what is drawn; collision ground stays at the crafts.
- *Ground switched off (read):* from the craft's altitude. Somewhere above the atmosphere's height the
  detailed ground fades into the simple planet ball. We can't change that without a patch.
- *Shadows (read):* none beyond 2 km from the camera (800 or 200 m on lower quality). A distant craft is
  lit by the sun but has no shadows on itself.
- *Effects (read):* one re-entry effect stops 30 km from the camera. Engine flames and smoke: to test.
- *Sound (read):* the listener is on the camera, so a distant craft goes quiet. No sound delay.

**2. Field of view and precision**
- *Limits (read):* none in the game, and other views don't overwrite it while ours is selected.
- *Jitter (calculated, 32-bit numbers, 1080 lines, craft filling 60%):*

| Distance | 10 m craft, typical / worst | 50 m craft, typical / worst |
|---|---|---|
| 50 km | 0.3 / 1.3 px | 0.1 / 0.3 px |
| 100 km | 0.6 / 2.5 px | 0.1 / 0.5 px |
| 200 km | 1.3 / 4.3 px | 0.3 / 0.9 px |
| 1000 km | 6 / 28 px | 1.3 / 5.5 px |

  The whole picture shifts; the craft itself doesn't deform. Beyond the 0.005° limit the craft simply gets
  smaller. The widest view is the player's own field of view setting.
- The game's camera shake is left out: at these angles it would throw the craft out of the picture.

**3. The camera's place.** Kept in planet surface coordinates (double precision) and converted each time the
view updates. The game also calls the view again right after it moves its origin, so nothing in frame
coordinates is kept. Height: the game's terrain height at that spot, or sea level if higher, plus 3 m. The
game's own check lifts the camera if it still ends up in the ground.

**4. When to place and aim.** In the view's normal update. Crafts move only in physics steps, which come
before it, so the craft is already where it will be drawn (read). A drood moved late in the frame by another
mod could lag one frame. The *background* may move unevenly when the frame rate and physics rate differ, as
in stock views (to test).

**5. Special cases**

| Case | What it does |
|---|---|
| Below the horizon | From 3 m high the horizon is only about 2.8 km away on a planet of Droo's size, so on flat ground a rocket up to about 20 m tall on the pad is hidden from 10 km. The camera stops at the horizon in the craft's direction and eases to a normal view. It picks the craft up again when it rises. |
| Orbit | Same rule. Beyond the framing distance the craft gets smaller. |
| Another planet | The game loads only one planet's ground. The view hands over to the normal view with a message, and is available again on the pad's planet. |
| Staging, undocking, craft change | Follows the player's craft; the pad stays. The zoom stays as it is; Fit Craft fits the new size. |
| Drood (EVA) | The game switches other views off for droods; ours is switched back on. |
| Quickload | The scene is rebuilt; the pad is found again (question 7). |
| Paused | Works; the panel can still move the camera. |
| Time warp | Works (the craft is moved before the view updates). |
| Craft destroyed | Stays on the last place, fixed to the ground. |
| Map open | The game doesn't update views then; nothing to do. |

**6. The craft's size.** The radius around the aim point that contains every connected part, from part
own colliders. The game's own size calculation also counts the exhaust of burning engines (read), so it isn't used. A radius doesn't change when the craft turns, so the zoom
stays steady. The zoom uses the radius from the first look in a flight, or from the last Fit Craft; the present
radius only decides when the craft is below the horizon. Measured again when the craft's structure changes and about once a second, and eased over about
half a second. An open parachute may not count (to test). Not measured in the extra update while the game moves its
origin: the colliders are still at their old place then (read).

**7. "Launch pad".** In this order:
1. The craft's start point as recorded in this game session (also after a quickload).
2. The launch site stored in the craft's own save data, if that site is on the ground and still exists. This
   makes a resumed flight use the real pad.
3. The ground straight below the craft when the flight scene starts. This covers new starts in the air or in
   orbit.

1 and 2 only count if that place is on the planet the craft is at now; otherwise 3 applies.
Loaded in orbit with a known pad, the craft is usually below that pad's horizon at first: the camera waits at the
horizon as in question 5. With 3, the craft starts almost overhead and sets as it flies on.

## Panel

See `DESIGN_POSITIONS.md`: nine places around the craft, the flight menu and the zoom slider.
Zoom 1x: the craft fills 60% of the picture's height. First-time pad place: 3 km, bearing 180° (due south).

## Project setup

I can make the whole project from files: the ModTools package matches the one in your Auto Exposure project,
file for file. You would only open this folder in Unity 2022.3.62f3 and save the mod.

## First step: a prototype

The view with log lines, no panel; distance, bearing and zoom are in the mod's settings for now. The mouse wheel
also zooms. One flight answers what is still open:
1. The ground around the camera, with the craft on the pad 10 km away, and at 5, 30 and 100 km altitude.
2. Passing the near/far seam: any flicker or cut in the craft or its flame.
3. Steadiness of the picture at 20, 50 and 100 km or more.
4. Engine flame, smoke and parachute at long range.
5. Whether the button appears in the view panel.

If the ground fails, the fallback is a shorter maximum distance, not a patch.
