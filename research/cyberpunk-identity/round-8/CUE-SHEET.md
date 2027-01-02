# EasyFlix OPEN: the script (round 8, version A)

This is everything the EasyFlix Claude Code chat needs to build its own opening from the current choices: the beats, the light rules, the motion, the sound and the geometry. It doesn't need the older rounds. The playable concept is `../prototype/index.html`, and the same data is in `../prototype/cue-sheet.json`. The logo and its construction are in `../logo/r8/` and `CONSTRUCTION.md`.

## Timing

- A warm start of the real app is ready in about 1.0 to 1.2 s (measured); the app shows inside the lines from about 1.0 s when ready and is usable at 1.26 s. A cold first start (about 3 s) holds in the lines until ready.
- The gate is at 1000 ms. The app is usable at 1260 ms and clean at 1360 ms. On later launches the same day, skip both flickers and the title scan (about 0.8 s).

## Beats

| ms | What happens | Sound |
|---|---|---|
| 0 | Dark. Only the red antenna light and its glow. | crt-cold-start |
| 80 | Flicker 1: the glass flashes like an old bulb. Nothing else lights. | flicker-buzz |
| 170 | Dark again, antenna light only. |  |
| 260 | Flicker 2. | flicker-buzz |
| 340 | Dark again. |  |
| 400 | It catches: the glass ramps on, and with it the room, the stand lights and the LED. |  |
| 460 | The beam leaves the whole glass and EASYFLIX scans onto the floor, far to near (120 ms). |  |
| 580 | The prism play lines draw in on the glass (100 ms). The TV holds still. |  |
| 700 | Charged: everything swells toward violet. |  |
| 760 | Breakout: the glass cracks and the play jumps out of it, throwing shards outward. The TV kicks back, the antenna whips, the beam dies, the title tears like a broken projector. | glass-break + electric-burst |
| 800 | The dive: the play grows toward the camera. Its lines are windows: through them you see the storm, and then the app behind. | light-swell + dive-wind |
| 1000 | Gate: if the app is still loading, hold here, lines filling the screen, the storm drifting inside them. | hold-loop while holding |
| 1000 | When ready: the app shows through the lines (120 ms), then the gaps close (140 ms). |  |
| 1260 | Usable. |  |
| 1360 | Clean. |  |

## Light rules (tested in `../prototype/test-dark.mjs`)

- Only the antenna light (and its red glow) shows before 400 ms, during the two flickers, and after the breakout. The room, beam, title, stand lights and play lines are exactly 0 whenever the glass is not steadily on.
- The two flickers light the glass only (80-170 and 260-340 ms): nothing around it.
- The title never shows glitched before the breakout; the broken-projector glitch is only 760-860 ms.
- Exactly 3 flashes in the first second: the two flickers and the breakout.
- Glass brightness keyframes (ms, value): `[[0, 0], [80, 0], [80, 0.75], [170, 0.75], [170, 0], [260, 0], [260, 0.85], [340, 0.85], [340, 0], [400, 0], [400, 0.55], [460, 0.85], [580, 0.9], [700, 1.1], [760, 1.2], [761, 0]]`. The room, beam, title, stand lights, LED and play lines follow it only from 400 ms; before that, they are 0.

## Motion

- TV: still, except a 1.2 degree shudder on each flicker; at 760 it kicks back 4 degrees and drops 1.4 units, settling on a damped spring (3 Hz), while it fades by 900.
- Antenna: whips up 16 degrees at 760 and swings back past its rest on a damped spring (5 Hz); the red light rides on its tip.
- Play: jumps out of the glass at 760 (scale 1 to 1.5 and up 2% in 60 ms), then grows to about 14x by 1000, centred on its centroid.
- Shards: 28 triangles from the glass, each launched outward from the glass centre with its own speed and spin, toward the camera, with a little gravity; they fade by 1,000.
- Title 760-860: torn slices slip sideways, the frame is knocked and skewed, prism colours split, then it fades.

## The window into the app

- The play's 7 bars are a **mask**. After the breakout, the bars grow toward the camera and become windows.
- Through the windows you see the colour storm while the app is still loading, and the app itself once it is ready, as if the app is inside the lines.
- The bars' own colours and their cyan and magenta fringes fade as they grow, so the lines turn from light into glass. Then the gaps between them close and the app fills the screen.
- In WPF: an `OpacityMask` built from the 7 bar polygons (`construction.json` → `bars`), with a `ScaleTransform` about the centroid, over the storm and the app. On the web: `mask-image` with the same polygons.

## Sound (optional)

- off; a setting "Opening sound" turns it on. Never with reduced motion. All sounds are synthesised from scratch (`tools/make_r7.py`); replace them only with CC0 or self-made ones. Never use the PlayStation 2 sound or anything close to it.

| ms | File | Gain | What |
|---|---|---|---|
| 0 | `crt-cold-start.wav` | 0.8 | relay thunk, degauss hum, flyback whine |
| 80 | `flicker-buzz.wav` | 0.6 | old-bulb buzz, flicker 1 |
| 260 | `flicker-buzz.wav` | 0.6 | old-bulb buzz, flicker 2 |
| 755 | `glass-break.wav` | 0.9 | the glass breaks |
| 760 | `electric-burst.wav` | 0.8 | electric explosion |
| 800 | `light-swell.wav` | 0.7 | original console-style swell as the lines pass |
| 800 | `dive-wind.wav` | 0.6 | wind rush during the dive |
| on HOLD | `hold-loop.wav` | 0.4 | only while still loading; fades out over 200 ms at ready |
