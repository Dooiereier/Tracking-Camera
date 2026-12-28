# Nine positions, flight menu and zoom slider: design note

Status: approved with Near at 10 km; flown once, then changed as you asked: zoom slider in the
panel, closer zoom, no new fit at staging, launch pad values also in the game's settings menu. It adds to `DESIGN.md`, and replaces its
"Panel" section.
**Read** = seen in the game's code. **Calculated** = worked out outside the game. **To test** = only the game can tell.

## In short

- The view stays one camera view with its automatic zoom. New is that you choose where it stands: at the pad, as now,
  or at one of nine positions around the craft.
- A button in the flight button bar opens a panel with the positions and all settings.
- A slider that springs back to the middle sets how large the craft is in the picture.
- No Harmony. Stock views, parts and crafts are not changed.

## The positions

|  | Left | Middle | Right |
|---|---|---|---|
| **Ahead** | Fwd left, 25° left of forward | Fwd, 0° | Fwd right, 25° right |
| **Beside** | Abeam left, 90° left | Underneath | Abeam right, 90° right |
| **Behind** | Aft left, 145° left | Aft, 180° | Aft right, 145° right |

- **Forward** is the craft's direction of travel over the ground when you press the arrow. Below 30 m/s it is the launch
  heading, or east if there is none.
- **The camera stays where you put it.** It is fixed to the ground and follows the craft from there. Press the arrow
  again to position it afresh.
- **Near and Far** is one switch for the eight arrows. It applies at the next press.
- **Underneath** has no near or far: the camera stands on the ground below the craft and looks up, with the direction of
  travel at the top of the picture. As the craft flies off towards the horizon, the picture turns upright (between 60°
  and 30° above the horizon); otherwise it would end upside down. It is greyed out below 500 m, where the camera would be in the craft or its flame.
- **Pad** is the original position: a distance and bearing from the launch pad. It is greyed out on another planet.

## Distances

Your last flight was on a full-size Earth (radius 6371 km). My earlier advice used a planet of Droo's size, where far
more is hidden behind the horizon. From 3 m high, on flat ground, the craft is hidden below (calculated):

| Distance | Earth | Droo |
|---|---|---|
| 10 km | 1 m | 21 m |
| 30 km | 45 m | 291 m |
| 100 km | 691 m | 3711 m |
| 300 km | 6.8 km | 35 km |

- **Near: 10 km**, as you decided. 30 km would also work on Earth; the slider goes up to 50 km.
- **Far: 300 km**, as you asked. At that distance a craft low in its climb is still behind the horizon.
- Ranges in the panel: Near 1 to 50 km, Far 10 to 500 km, forward and aft diagonals 5 to 85° from abeam
  (65° forward, 55° aft).
- At 100 km a 10 m craft may shake by about 0.6 pixel, at worst 2.5; a 50 m craft by 0.1, at worst 0.5 (calculated).
  At 300 km it is about three times as much.
- While the craft is hidden, the camera waits at the horizon, as it does now.

## The panel

| Group | Contents |
|---|---|
| Position | The 3 x 3 arrows, Near/Far, Pad |
| Zoom | The zoom slider, Fit Craft |
| Focus | Eight arrows and a center button |
| Camera Drift | Drift on or off, and its amount |
| Settings | Pad distance, pad bearing, near, Far, forward angle, aft angle, zoom speed |

- Compact, a switch at the top, leaves only the zoom slider, the eight arrows and the center button, in a narrower
  window at the same spot. The same switch brings the full panel back. It is remembered between flights. The two are
  separate game panels, each with its own remembered size, so resizing one doesn't change the other.
- Pressing a position also selects the view. The game's own camera buttons lead back to other views.
- All settings are in this panel and remembered between flights. The launch pad's distance and bearing are also in the
  game's settings menu, under Mods.
- The flight button uses the tracking camera icon. The button in the camera list stays.

## Zoom

- The automatic zoom follows the distance. The slider changes the factor on top of it, up to 1000x or a view of 0.001°,
  whichever comes first: right is closer, left is wider, further is faster, and letting go holds it.
- The craft is fitted once per flight. Staging doesn't fit it again, because that undid the zoom you had set. Fit Craft
  does it when you want it.
- The size comes from the parts' own colliders, measured from the craft's center to the farthest one. Parts that stand
  apart don't count: a Falcon 9 with its pad cameras as parts, up to 849 m away, started at a 51° view. The search
  ends at the first gap of more than half the way so far plus 10 m.
- The mouse wheel changes the same factor. Every flight starts at 1x: a remembered zoom was wrong for the next craft.

## Focus

- Each press moves the point the camera aims at by 0.5 m in the picture, straight or diagonally. It glides there, and
  presses add up. The middle button goes back to the craft's center; so does Fit Craft.
- The point is kept relative to the active command pod, which the game keeps with the player's craft when it splits
  (read). So it stays at the same spot when the craft turns or stages. If that spot was on a dropped stage, the camera
  aims beside the craft until the focus is centered.
- When the center itself jumps, as at staging, the aim glides to the new center in about 2 seconds. A new position is a cut.
- Holding an arrow keeps moving, 0.5 m every 0.1 s, in one smooth movement. After 2 seconds it speeds up within 1.5 s to half a picture height per
  second. From then on it moves the craft over the picture, to at most 45% of the height and width from the middle. That
  part is kept as a share of the picture, so the craft stays in its corner when it turns or the zoom changes.
- Another craft starts at its own center. The focus isn't remembered between flights.

## Camera drift

A switch, off by default, with an amount of 0 to 200%. `OperatedCamera` sits between where to aim and turning the
camera; off, the view is exact as before. All sizes are shares of the picture's height.

- The craft floats slowly around its spot: up to about 4% off, at about 1% per second at most. It changes direction
  about every 6 to 12 seconds, without separate corrections.
- How much depends on the view and on how fast the camera has to follow, both followed over about 3 s:
  - Narrower view, more of everything: half at 5°, about a tenth at 50°.
  - Faster following, more drift: a quarter at rest, 75% when the craft would cross 0.4 picture heights per second, up
    to 125% when very fast. In degrees per second a far camera would hardly drift, though it is as hard to aim.
- While the craft speeds up, the camera falls behind gently, 8% at most, and catches up in 3 to 5 seconds.
- The automatic zoom follows about 1 s late, without steps. The slider and wheel work directly.
- At staging the aim waits 0.5 s and then glides to what is left of the craft in 3 to 4 seconds.
- New positions are cuts with the drift going on at once. Falling behind starts 1.5 to 4 s later: the game stutters at
  a cut, and that used to shift the craft by 5% for a moment. Pause holds the picture; time warp fades the drift out in 2 s.
- No shake: the drift depends on time alone. The craft's speed is taken from the command pod and smoothed over
  seconds, because the game moves the craft unevenly from frame to frame.
- The first version imitated a person's reactions. Flown, it shook: its corrections came every 2 to 5 s at up to 5% per
  second, and by calculation it also passed on the uneven movement.

## How it fits the game

| Piece | Mechanism |
|---|---|
| Positions | The existing view gets its position from a small object (`CameraPlace` in the code): a planet and a point on its ground. No second camera view. |
| Flight button | A build action on the game's `NavPanel` layout, as in Vizzy Studio. The game skips that panel's "rebuilt" callback, so the button is looked up afterwards (seen in flight). |
| Panel | The game's inspector panel, with its icon button rows. The panel loads icons only from the game's own files (read), so the drawn ones are put on the buttons once those exist. |
| Remembering | The game saves settings only from its own menu, so the mod calls the public `SaveSettings` when the panel closes and when the flight ends. |
| Zoom slider | The inspector panel's own slider, set back to the middle when the game reports that it was let go. |

The direction, distance and lever maths, and the arrow icons come from the version first written for Auto Exposure.

## Special cases

| Case | What it does |
|---|---|
| Pause | Positions, the panel and the zoom slider keep working. |
| Time warp | The position turns with the planet. The zoom slider uses real time. |
| Quickload, new flight | The game starts in its own view. The position is the pad again; settings are kept. |
| Staging, change to a nearby craft | The camera stays put, keeps its zoom and follows the player's craft. |
| Change to a craft that isn't loaded | The game reloads the flight scene (read), so this is like a quickload. |
| Drood (EVA) | The game picks one of its own views when a drood gets out or in (read). This view stays available: press a position again. |
| Craft destroyed | Keeps watching the last place. Arrows are greyed out. |
| Another planet | The view hands over to the normal view with a message. Arrows then work on the new planet, if it has ground. |
| Origin moves | Places are kept in planet coordinates, and nothing is measured in that update (the zoom fix). |
| Flight ends | Button and panel go with the scene. |
