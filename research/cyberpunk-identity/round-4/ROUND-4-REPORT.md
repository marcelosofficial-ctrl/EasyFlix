# Round 4: crab legs, and the intro in the browser

Date: 2027-01-02. Tags: VERIFIED / INFERRED / UNKNOWN / NOT RUN.

## The owner's words (2027-01-02 01:07 UTC, the parts about EasyFlix)

> in addition, this animation should be played for users who are launching it on browsers as well from links sent by room masters.

> i do not like the new robot legs we have, i want them to be shorter, and for it to resemble a crab, only 2 legs , one on each corner, they need to be pointy and be more cyberpunk. the one that you made is too cartooney and too sloppy.

## What changed

| Item | Round 3 | Round 4 |
|---|---|---|
| Legs | Long skeletal legs with pistons, round joints and padded feet | Two short crab legs at the bottom corners: an armoured arm to a high knee with a barb, a steel blade to a sharp point, hexagon joints |
| Leg height | Body 29 units above the floor | 16 units; the knees stay level with or above the hips |
| Lights on the legs | Cyan joints, magenta toe strips | Cyan joint cores, a magenta light edge down each blade; both off when the screen is off |
| Files | `logo/final-crt-legs/` (set aside) | `logo/final-crt-crab/` |
| Storyboards | `storyboard-v3/` | `storyboard-v4/` (same beats and light, new legs) |
| Browser | None | The OPEN intro plays in the web player for room links (handoff section 2c) |

The concept, palette, beats, timings, flash pattern and the screen-as-only-light rule are unchanged.

## Checks

- `tools/make_crab.py` asserts that every pose keeps its bone lengths, that the knees fold outward, and that grounded knees stay high (VERIFIED, runs).
- `web/rig.test.mjs` checks the web rig against `rig.json` in all six poses (VERIFIED, passes on Node).
- The web intro itself, a browser recording and the Windows build: NOT RUN (the EasyFlix Claude Code chat builds them).
- How the legs read on a real desktop icon at 32 to 48 px: NOT RUN.

## Where the browser intro fits

The watch-together plan (`docs/superpowers/plans/2027-01-01-watch-together.md` on `build/movie-night-2027-01-01`) gives friends a web player on any system. The intro is that player's first screen. It comes after the plan's first milestone and never blocks it.
