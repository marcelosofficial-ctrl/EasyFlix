# EasyFlix OPEN: the script (round 7 concept, version A)

This is the reference for the playable concept in `../prototype/index.html` and for the EasyFlix Claude Code chat, which makes its own version to compare. The machine-readable copy is `../prototype/cue-sheet.json`.

## Timing

- **Usable at 1300 ms**, clean at 1400 ms. The storm gate is at 1000 ms: if the app is still loading there, it holds calmly (no flashes) until ready.
- A warm start of the real app is ready in about 1.0 to 1.2 s (measured, see ROUND-7-REPORT.md), so the reveal lands at about 1.2 s and input works at 1.3 s. A cold first start (about 3 s) holds calmly in the storm until ready.
- Later launches the same day: skip the flicker and the title scan (about 0.8 s).

## Beats

| ms | Beat | Light | Sound |
|---|---|---|---|
| 0 | Dark. Only the antenna's red light glows | all screen light 0 | CRT cold start: thunk, degauss hum, whine |
| 60–110 | Flicker 1: only the glass flashes; the room stays dark | glass only | buzz |
| 150–190 | Flicker 2 | glass only | buzz |
| 230–330 | The struggle: low, unsteady, then it catches | room, stand lights on from here | quieter buzz |
| 330–450 | The beam leaves the whole glass and EASYFLIX scans onto the floor, far to near | beam and title follow brightness | (whine continues) |
| 450–560 | The prism play lines draw in on the glass; the TV holds still | | |
| 560–660 | Charged: everything swells toward violet | brightness to 1.2 | |
| 660 | Breakout: the play explodes out; the TV kicks back; the antenna whips; shards fly | flash 3 | glass break + electric burst |
| 660–760 | Broken projector: the title tears, slips and splits into prism colours, then the beam dies | | |
| 720–900 | The dive into the light lines | | original swell, wind rush |
| 900–1,000 | The storm | | |
| 1,000 | Gate: hold here until ready | | quiet loop only while holding |
| 1,070–1,170 | Overwhelm: a smooth swell, the app shows through the gaps | | |
| 1,170–1,300 | Reveal | | |
| 1,300 | Input on | | |
| 1,400 | Clean | | |

## Light

- glass flicker steps 60-230 light only the glass; room, beam, title and stand lights follow brightness only from 230 on (they are 0 before).
- Brightness keyframes (ms, value): `[[0, 0], [60, 0], [60, 0.7], [110, 0.7], [110, 0], [150, 0], [150, 0.8], [190, 0.8], [190, 0], [230, 0], [230, 0.5], [330, 0.85], [560, 0.95], [650, 1.15], [660, 1.2], [740, 0.6], [800, 0]]`
- exactly 3 in the first second: glass flicker at 60 and 150 (small area; the room stays dark), breakout at 660. Overwhelm at 1,070 to 1,170 is a smooth swell, more than 1 s after the first flash.
- The antenna's red light (`#FF3B5C`) and its glow are always on, even with the TV off.

## Motion

- tv: shudder +-1.5 deg on each flicker step (60, 150); still from 330 until the breakout
- breakout 660: tv kicks back -4 deg and bobs 1.4 units, settles on a spring (bounce 0.2) while it fades by 800
- antenna: whips +14 deg at 660, swings back past the rest (-10) at 740, settles by 900 (a damped spring, ~6 Hz)
- shards carry momentum: each keeps its launch velocity, with spin, and fades by 900
- title 660-760: torn slices slip sideways, the frame is knocked and skewed, prism colours separate, then the beam dies

## Layers (prototype)

| File | Blend | Note |
|---|---|---|
| `antenna-glow.jpg` | screen | always on |
| `tv-off.png` | normal |  |
| `tv-flicker.png` | normal |  |
| `room.jpg` | screen |  |
| `tv-on.png` | normal |  |
| `beam.jpg` | screen |  |
| `title.jpg` | screen | scans in far to near |
| `play.png` | normal |  |
| `title-broken-1.jpg` | screen |  |
| `title-broken-2.jpg` | screen |  |
| `burst.jpg` | screen | scale 1 to 1.35 toward the camera |
| `dive.jpg` | normal | scale 1 to 2.2 (the camera dives in) |
| `storm.jpg` | normal | drifts left; holds here until ready |
| `overwhelm.jpg` | normal |  |
| `reveal.jpg` | normal |  |
| `app.jpg` | normal | scale 1.02 to 1.00 |

## Sound (optional)

- off; a setting "Opening sound" turns it on (Settings > Look and feel). Never plays with reduced motion or when the system is muted.
- Every sound is synthesised by `tools/make_r7.py` from scratch, so there is nothing to license. They are rough placeholders: replace them with better ones if you like, under the rules below.

| ms | File | Gain | What |
|---|---|---|---|
| 0 | `crt-cold-start.wav` | 0.8 | relay thunk, degauss hum, flyback whine |
| 60 | `flicker-buzz.wav` | 0.6 | old-bulb buzz |
| 150 | `flicker-buzz.wav` | 0.5 | old-bulb buzz |
| 240 | `flicker-buzz.wav` | 0.25 | the struggle, quieter |
| 655 | `glass-break.wav` | 0.9 | the play breaks the glass |
| 660 | `electric-burst.wav` | 0.8 | electric explosion |
| 720 | `light-swell.wav` | 0.7 | original console-style swell while the lines pass |
| 740 | `dive-wind.wav` | 0.6 | wind rush during the dive |
| on HOLD | `hold-loop.wav` | 0.4 | quiet loop only while still loading; fades out over 200 ms at ready |

**Rules for any other sound:**
- Don't use the PlayStation 2 start-up sound or anything close to it: it is Sony's and copyrighted. The swell here is an original in the same spirit.
- Only CC0 or self-made files. On Freesound, filter by the "Creative Commons 0" licence and check each file's own licence line before using it; keep the link in `SOURCES.md`.
