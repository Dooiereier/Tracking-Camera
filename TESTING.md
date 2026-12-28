# Testing the prototype

## Build

1. Quit Juno. In Unity Hub, open this folder (2022.3.62f3) and let it compile.
2. Open the Mod Builder window and choose "Save Mod (Debug)".
3. In the save dialog, remove the second `.sr2-mod` from the name, and save in Juno's `Mods` folder.
4. In Juno, turn on Tracking Camera. For this test turn off InGameFovChanger, which also changes the field of view.

Use any rocket that reaches 100 km. All settings are in the mod's own panel in flight.

## 1. Menu and icons, on the pad

1. Is there a tracking camera icon (a lens on a pedestal) at the end of the flight button bar, and the same one in the
   camera list of the view panel? Are they sharp, and do they change color like the icons beside them?
2. Click the flight button. Does the panel open, with eight arrows and a ring in the middle? Is the ring greyed out?
3. Press Pad. Does the view look at the rocket? Is the flight button lit while the panel is open?
4. Change Near, close the panel and restart Juno: is the setting kept? Are the pad's distance and bearing also
   in the game's settings menu, under Mods, and do changes there and in the panel follow each other?

## 2. Zoom loss, the Pad position

1. Press Pad, launch, and don't touch the zoom until the craft is at least 50 km away. Does the zoom stay steady?
   It used to jump at about 7.5, 27 and 47 km.
2. Drop a stage: does the zoom stay exactly as you set it? Also when the launch tower lets go.
   Does the picture glide to the rest of the craft, without a jump?
3. Watch the rocket and flame at about 7 km and 10 km distance: any cut or flicker?
4. In space, turn time warp on for a few seconds and off again. Does the zoom stay steady?

## 3. The positions, in flight

1. At a few km altitude press each arrow. Up is the direction of travel. Is the camera on the side the arrow says?
   From Forward the craft should come towards you, from Aft fly away.
2. Press the ring. Does it look straight up, with the direction of travel at the top? Does the picture turn upright
   smoothly as the craft flies away?
3. Turn on Far and press Abeam right. Are the craft and flame complete, is the picture steady, and does the ground look
   normal? Please take a screenshot. Low craft are behind the horizon at first (below about 7 km on Earth).
4. Pause, press another arrow and use the zoom slider. Does the picture change while paused?

## 4. Zoom slider, in the panel

1. Hold it to the right for closer and to the left for wider. Is further faster?
2. Let go: does it spring back to the middle, and does the zoom stay? Does the mouse wheel change the same zoom?
3. Zoom in as far as it goes on a distant craft. Is it close enough, and how much does the picture shake?
4. Press Fit Craft with the engines burning, before and after staging. Does the craft itself, without its flame,
   fit in the picture? Also with a craft that has loose parts far away, such as pad cameras.

5. Turn on Compact at the top of the panel. Does a small window with only the zoom slider and the arrows appear at the
   same spot, and do both work? Resize it and turn Compact off: is the full panel back, at its old size? Close and
   open the panel while compact: is it still compact?

## 5. Focus

1. Zoom in and press each of the eight Focus arrows a few times. Does the view move 0.5 m per press in that direction,
   smoothly, also with quick presses?
2. Aim at a spot on the upper stage, then let the rocket turn and drop a stage. Does the camera stay on that spot,
   without shaking?
3. Hold an arrow: does it keep moving, and faster after 2 seconds? Put a far rocket in a corner so the plume shows.
   Does it stay in that corner while it turns, stages and while you zoom?
4. Press the middle button: does it glide back to the center?

## 6. Camera drift

First do the steps above with it off, so the plain tracking is known to be steady.

1. Turn on Drift, under Camera Drift, at 100% and launch. Does the camera fall behind gently and catch up, without a jerk?
2. In flight: does the rocket float slowly around its spot? There should be no shake and no sudden corrections, also
   zoomed in far. Which strength is right?
3. Is there almost no movement zoomed out wide, and more when zoomed in or when the camera turns faster?
   Is the drift there from Pad, Aft left and a far position alike, from the start and without a jolt at the change?
4. Drop a stage: does the camera wait a moment and then move calmly to the rest?
5. Pause, time warp, and turn it off: is the picture still when paused, and exact again about 2 s after the other two?

## 7. Other situations

Quickload, switch craft, go on EVA and destroy the craft, each while in this view. After a quickload or EVA the game
shows one of its own views: press a position to come back.

Quit the game normally afterwards. The measurements are in `Player.log`, on lines starting with `[TrackingCamera]`.
The `radius` there should change only when the craft does; it used to jump from about 134 m to 2300 to 4000 m.
