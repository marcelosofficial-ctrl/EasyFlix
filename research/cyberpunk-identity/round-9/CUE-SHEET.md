# EasyFlix OPEN: the script (round 9, version A, the dive into the play)

This is everything the EasyFlix Claude Code chat needs to build its own opening from the current choices: the beats, the light rules, the motion, the sound and the geometry. It doesn't need the older rounds. The playable concept is `../prototype/index.html`, and the same data is in `../prototype/cue-sheet.json`. The logo and its construction are in `../logo/r8/` and `CONSTRUCTION.md`.

## Timing

- A warm start of the real app is ready in about 1.0 to 1.2 s (measured). The app is visible inside and behind the lines from the breakout (760 ms) and is usable at 1.26 s. A cold first start (about 3 s) holds inside the lines until ready.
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
| 760 | Breakout: the glass cracks and the play jumps out of it, throwing shards outward. The TV kicks back, the antenna whips, the beam dies, the title tears like a broken projector. The play is now its strands: each of its 7 stripes is a bundle of thin scanline strands at different depths, still lined up so it looks exactly like the play. | electric-burst |
| 800 | The dive: we fly into the play. The strands separate in depth (near ones grow faster), their colour thins, and through them you see the app, as if it is inside the lines. Behind them, the app shows dimly. | dive-wind |
| 840 | The play opens: its triangle outline widens faster than the strands, so the strands are seen to continue far past it as long scanlines: the lines come out of the play. |  |
| 960 | Inside: strands rush past the camera on all sides; the app fills every line. |  |
| 1000 | Gate: if the app is still loading, hold here inside the lines (no flashes). | hold-loop while holding |
| 1000 | When ready: the strands thicken until they merge, so the app is fully there (260 ms). No fade from black. |  |
| 1260 | Usable. |  |
| 1360 | Clean. |  |

## Light rules (tested in `../prototype/test-dark.mjs`)

- Only the antenna light (and its red glow) shows before 400 ms, during the two flickers, and after the breakout. The room, beam, title, stand lights and play lines are exactly 0 whenever the glass is not steadily on.
- The two flickers light the glass only (80-170 and 260-340 ms): nothing around it.
- The title never shows glitched before the breakout; the broken-projector glitch is only 760-860 ms.
- Exactly 3 flashes in the first second: the two flickers and the breakout.
- From the breakout on, the centre of the frame is never black: the app is always visible through the strands or dimly behind them (tested).
- No fade to the app: the strands thicken until they cover the frame, so the last frame of the dive is the app itself.
- Glass brightness keyframes (ms, value): `[[0, 0], [80, 0], [80, 0.75], [170, 0.75], [170, 0], [260, 0], [260, 0.85], [340, 0.85], [340, 0], [400, 0], [400, 0.55], [460, 0.85], [580, 0.9], [700, 1.1], [760, 1.2], [761, 0]]`. The room, beam, title, stand lights, LED and play lines follow it only from 400 ms; before that, they are 0.

## Motion

- TV: still, except a 1.2 degree shudder on each flicker; at 760 it kicks back 4 degrees and drops 1.4 units, settling on a damped spring (3 Hz), while it fades by 900.
- Antenna: whips up 16 degrees at 760 and swings back past its rest on a damped spring (5 Hz); the red light rides on its tip.
- The dive is a camera move through the play own strands: 56 strands (8 per stripe) on 7 depth layers, d = 0, 0.06, 0.14, 0.25, 0.38, 0.52, 0.7, all lined up at 760 so it reads as one flat play. A log-zoom L runs from 0 to ln 1.5 by 820 (the jump out), to ln 60 by 1000 (slight ease-in: slow, then a steady rush) and to ln 400 by 1260. Layer k scales by exp(L / (1 + 3 d_k)), so far strands lag (parallax). A layer fades as it passes the camera (scale 35 to 70).
- The play outline (the aperture) scales by exp(1.15 L), a little faster than the nearest strands, covering the frame by about 985, so the strands are revealed as long scanlines that come out of the play.
- Strand colour (the play spectrum, white at the left end) is full at 760 to 840, thins to 35% by 960 and to 0 by 1200, so the app inside the strands takes over.
- The app behind the strands: 22% from the breakout at 760 (hidden by the crack and the shards), 50% by 1000, 100% by 1260. Strands are windows onto the app at 100%.
- From 1000 the strands thicken (a stroke that grows to 900 screen px by 1260, ease-in) until they cover the frame: the app is fully there.
- Shards: 28 triangles from the glass, each launched outward from the glass centre with its own speed and spin, toward the camera, with a little gravity; they fade by 1,000.
- Title 760-860: torn slices slip sideways, the frame is knocked and skewed, prism colours split, then it fades.

## The dive into the play (round 9)

- **The play is made of its strands.** Each of its 7 stripes is a bundle of 8 thin scanline strands, and each strand sits on one of 7 depth layers (data: `../prototype/cue-sheet.json` → `dive.strands`, `[y0, y1, layer, stripe]` in frame pixels). At 760 ms all layers line up, so it looks exactly like the play.
- **The camera flies into it.** A log-zoom drives every layer; far layers lag (parallax), near ones grow, rush past and fade as they pass the camera. It is a fly-through, not a picture being scaled.
- **The lines come out of the play.** The triangle outline opens a little faster than its strands, so the strands are seen to continue past it as long scanlines (white-hot at their left ends, the spectrum to the right).
- **The app is inside and behind the lines.** Strands are windows onto the app at full brightness; between them the app shows dimly (22% at 760, 50% by 1000). Strand colour thins from 840 so the app takes over inside them.
- **No fade.** From 1000 the strands thicken (a stroke growing to 900 screen px by 1260) until they cover the frame, so the last dive frame is the app itself. The test checks that the centre is never black and that the frame is fully covered before the switch.
- Frames: `frames/`. The numbers and the SVG for each frame come from `dive()` and `diveSVG()` in the prototype, so the frames and the prototype are the same code.
- In WPF (INFERRED): a `DrawingGroup` of strand rectangles per layer, each with its own `ScaleTransform` about the centroid, used as the app's `OpacityMask`; a second copy filled with the spectrum brushes on top at the tint opacity; the triangle as a `Clip` with its own scale. Or pre-render it (the research's pass C question, now the Claude Code chat's).

## Sound (optional)

- off; a setting "Opening sound" turns it on. Never with reduced motion. All sounds are synthesised from scratch (`tools/make_r7.py`); replace them only with CC0 or self-made ones. Never use the PlayStation 2 sound or anything close to it. No glass-break sound (the owner removed it).

| ms | File | Gain | What |
|---|---|---|---|
| 0 | `crt-cold-start.wav` | 0.8 | relay thunk, degauss hum, flyback whine |
| 80 | `flicker-buzz.wav` | 0.6 | old-bulb buzz, flicker 1 |
| 260 | `flicker-buzz.wav` | 0.6 | old-bulb buzz, flicker 2 |
| 400 | `tv-static.wav` | 0.55 | TV static as the set catches (the owner asked for static instead of the pew) |
| 760 | `electric-burst.wav` | 0.8 | electric crackle and a low thump, no falling zap |
| 800 | `dive-wind.wav` | 0.6 | wind rush during the dive |
| on HOLD | `hold-loop.wav` | 0.4 | only while still loading; fades out over 200 ms at ready |
