# Tracking Camera (Juno: New Origins mod)

A ground-based tracking camera, like a launch-range telescope.

What the user asked for:
- The camera follows the player's craft from a fixed place on the ground.
- It zooms by itself, so the craft keeps about the same size in the picture.
- Its place is set relative to the launch pad: a distance and a bearing.
- A game-native panel in the flight scene controls the zoom (relative, not an absolute field of
  view), the distance and the bearing.

Defaults chosen for the first version (the user can change them):
- "Launch pad" is where the player's craft started this flight, kept as a planet-fixed point.
- Bearing in degrees from true north, clockwise, from the pad to the camera. Distance along the ground.
- The camera stands 3 m above the terrain (or the water).
- Zoom 1x frames the whole craft with some margin; 2x shows it twice as large.
- It is an extra entry among the game's own camera views, and leaves the others as they are.
- The settings are remembered between flights.
- No Harmony unless there is no native way.
