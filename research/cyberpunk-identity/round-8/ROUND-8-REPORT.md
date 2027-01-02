# Round 8: fixes, the construction, and the play as a window

Date: 2027-01-02. Tags: VERIFIED / INFERRED / UNKNOWN / NOT RUN.

## The owner's words (2027-01-02 02:32 UTC, the parts about EasyFlix)

> there are some things that are still wrong. the easyflix logo is glitched in the beggining, that isnt supposed to happen. the tv must flicker at least twice before exploding. when the tv is off, both when the tv is turned off and when the tv is flickering, the "easyflix" logo should not be displayed on the surface, neither should the gloom, nor the glow, nor any other light except the light on the antena. there is a small circle on the top right of the tv, that should not be there, theres no reason for that to be there. [...] try to make the logo more balanced according to this: [golden ratio, grids, symmetry, psychological geometry, negative space, Bézier curves, kerning and overshoot, modular type design] all parts of the logo must follow these rules.
> when the play sign explodes from the tv, i want it to jump out from the screen of the tv itself, popping glass shards outwards. make sure the play sign and the lines inside it are transparently mapped so that the app can show up from behind it as if the app is inside those lines.
> btw, modify our script to make this so that claude code can make an animation with current info that we chose.

## Fixes

| Problem | Cause | Fix |
|---|---|---|
| The title showed glitched at the start | In the round-7 page, the "broken title" layers were set to full from time 0 until the breakout, because their timing list began at the breakout (VERIFIED in the code) | The glitch only exists at 760–860 ms, and a test checks that it is 0 before the breakout |
| A small circle on the top right of the TV | The antenna's hex joint | Removed. The antenna now enters the side of the housing with no visible joint |
| Light while off or flickering | The room light followed the flicker | Only the glass flickers. The room, beam, title, stand lights, LED and play lines are exactly 0 until the TV has caught (400 ms). The antenna light is the only other light |
| Flicker | Two very short flickers (40–50 ms) | Two clear flickers (90 and 80 ms) with dark between them; still within the flash limit |

`prototype/test-dark.mjs` runs the opening for every millisecond and checks all four (VERIFIED: 1,361 frames, 2 flickers, nothing lit but the antenna while the glass is off).

## New

- **The construction:** `CONSTRUCTION.md`, with the overlay `logo/r8/construction.png`, the ratio table and sources. It covers the golden-ratio chain, the equilateral play on its centroid, one stroke unit, the corner rule, symmetry, and the wordmark's optical spacing and overshoot.
- **The breakout:** the glass cracks from the play's centre, the play jumps out of the screen, and shards fly outward from the glass. The TV kicks back and the antenna whips.
- **The window:** the play's seven bars are a mask. As they grow toward the camera, you see the colour storm through them while the app loads, then the app itself, as if it were inside the lines. Then the gaps close.
- **The script:** `CUE-SHEET.md` has everything Claude Code needs to build its own version from the current choices alone.

## Not done here (NOT RUN)

- Playing the page in a real browser, and hearing the sound.
- Measuring the start on a normal desktop.
