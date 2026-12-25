# Testing the prototype

## Build

1. In Unity Hub: Add, Add project from disk, choose `/Users/Ik/Tracking Camera`, and open it (2022.3.62f3).
2. Open the Mod Builder window and choose "Save Mod (Debug)".
3. In the save dialog, remove the second `.sr2-mod` from the name, and save in Juno's `Mods` folder.
4. In Juno, turn on Tracking Camera. For this test turn off InGameFovChanger, which also changes the field of view.

## Flight 1: 3 km, about 5 minutes

Any rocket that reaches 100 km. Settings, Mods, Tracking Camera at their defaults (3 km, 180°, 1x).

1. On the pad, open the camera list in the view panel. Is there a magnifying glass, and does it select the view?
   If not, use the view keys until "Tracking Camera" appears.
2. Launch and stay in the view. Watch the rocket and flame at about 7 km and 10 km distance: any cut or flicker?
3. Drop a stage: does the zoom change smoothly?
4. Turn the mouse wheel: closer and wider. Zoom out at 5, 30 and 100 km: how does the ground look?
5. Pause for a few seconds, then change to another view and back.

## Flight 2: 10 km

Set Distance from Pad to 10 km, launch again. The planet is small: from 3 m high at 10 km a small rocket on the pad is
behind the horizon. The camera should look level at first and pick the rocket up as it climbs.

Quit the game normally afterwards. The measurements are in Player.log, on lines starting with `[TrackingCamera]`.
