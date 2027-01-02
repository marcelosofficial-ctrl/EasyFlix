# Round 5: a cyberpunk stand, and the title projected out of the screen

Date: 2027-01-02. Tags: VERIFIED / INFERRED / UNKNOWN / NOT RUN.

## The owner's words (2027-01-02 01:25 UTC, the parts about EasyFlix)

> also, the robot legs look a bit sloppy and out of place.

> the easyflix logo could be written in this font: "https://www.fontshare.com/fonts/tanker" or similar. attatched. i do not want to pay tho, is this font free? find free alternative is possible. the title must be more fun and more crative too it could maybe come out of the tv as a projection from the monitor. the title would be being shot out of the tv when the display is on and would be displayed on the surface beneath the tv (it would be an invisible surface) you would need to do geometry and map out where the letters would be, you would need to make it a cone shape to make it look like its naturally being shot out of the tv. the letters and the glow and the display light and colour would be displayed in sinc. the light would flicker as if it was an old light bulb struggling to be turned on, than, the play button would explode out of the tv and do its thing like we have already determined. lets scrap the robot legs. we could go back to a unique crt leg stand, make it cyberpunk and interesting while not being too cartoony and sloppy. the logo should still have a bit of movement, but we need to be careful with the text coming out of the tv.
> the text "easyflix" should be displayed under the tv. shot out like a projection coming from the tv, it should follow the cyberpunk colour pallete but it should also have a lot of chromatic abberation and should look sort of vintage.

## What changed

| Item | Round 4 | Round 5 |
|---|---|---|
| Under the monitor | Crab legs | A cyberpunk stand: hex pivot, yoke, faceted spine with a cyan slot, two struts, plinth with a magenta underglow (`logo/final-crt-stand/`) |
| Movement | Legs act the whole time | Only the housing tilts a few degrees on the pivot; it holds still while the title is projected |
| Title | Geist wordmark with a cyan i dot, under the logo | EASYFLIX in Tanker, projected from the glass as a cone of light onto the floor, with colour split, scanlines and grain |
| Flicker | Two flashes and a ramp | Two flashes, a small "struggling" flutter like an old bulb, then a ramp |
| OPEN | 1.65 s | 1.7 s (the title needs its beat); input from 1.55 s; holds at 1.15 s until ready |
| Storyboards | `storyboard-v4/` | `storyboard-v5/open`, `close` and `browser` |

## The font (VERIFIED from the licence in the owner's download)

- Tanker is free under the ITF Free Font License v2.0, for personal and commercial use.
- It allows logos and wordmarks made with the font, and images and vector files of them. Those can even be registered as trademarks.
- It does not allow modifying, subsetting or converting the font files, or redistributing them. So the font files are not in this repo; only outlines (`wordmark-tanker.svg`) and images are. Set `TANKER_OTF` to a local copy to rebuild.
- Free backup: Anton (Google Fonts, SIL OFL).

## Checks

- `tools/make_projection.py` checks that every ray leaves through the glass and that the homography lands the title on its floor corners (VERIFIED, runs).
- Stand, title and frames are rendered stills; the animation itself, on Windows and in a browser: NOT RUN.
- Readability of the projected title on a real screen at 100% and 200%: NOT RUN.
