# Pass 1b: the retro-TV logo (the owner's direction)

Date: 2027-01-01. This pass follows the owner's answer to Pass 1 (23:13 UTC).

## The owner's brief, in his words

> "E · Light Trail" is cool, but i want more chromatic and aberration, much more, like a glitch, and i want the trail to have more lines that look like a glitch … that "play" logo could come from somewhere in our logo … we could mix molten metal and liquid glass from apple too. the logo could be a retro tv emitting a chromatic aberration group of rays, groupped in a play button shape, than the animation would be that playbutton being shot out from the retro tv and the rays behind the play button being zoomed into, going into the chromatic abeerration rays, spreading to the entire screen, and the app would appear behind those rays … i want this animated by my claude code, not you (claude duet)

So the E Monogram from Pass 1 is set aside and kept in `logo/final/` for comparison. The logo is now a TV. Pass 1's rule "no colour split in the still logo" is overruled by the owner: the split is now part of the mark. It stays controlled: there are fringes on the ray edges only, in brand cyan and magenta, and the silhouette stays clean.

## Three directions

Each is in `logo/T*/` with its mark, tile, hero and size sheet.

| Direction | What it is | Verdict |
|---|---|---|
| **T2 · Broadcast** (pick for the logo and icon) | A minimal retro CRT in molten steel. Its glass screen shows the play button as seven scan-line rays, each split cyan/magenta, two knocked sideways like a bad signal. Thin antennas; one ends in a cyan dot (the cute touch). | The clearest "retro TV + chromatic play" read, and it stays a TV at 16 px. It is the logo the intro starts from. |
| **T3 · Breakout** (pick for the intro's key frame) | The same TV, but the play button is too big for the screen and bursts through the bezel toward you. | The intro's launch moment frozen. Too busy for an icon, right for a poster or a hero. |
| T1 · Glitch Trail | Pass 1's Light Trail, pushed as he asked: nine ray bars with heavy splits, glitch shifts and fading trail lines. | The best pure-motion motif. It becomes the rays of the intro. On its own it loses "TV". |

## Design decisions (INFERRED unless noted)

- **Rays keep the triangle's slanted ends.** The first try used flat-ended bars and read as a hamburger menu. Cutting each bar from the triangle keeps "play" legible even with big glitch shifts.
- **Minimal TV, not clip art.** The first TV had knobs and a chunky bezel and looked like an emoji. The final has one body, one screen, tight corners (9% radius), no knobs and asymmetric antennas. Pass 1's research on 2077's "kitsch vs neomilitarism" still applies to the body.
- **Molten steel and liquid glass, in flat form for the icon.**
  - The body is a three-stop steel gradient.
  - The screen is near-black glass with a violet inner glow and a 16% white diagonal sheen.
  - The intro makes the materials move: a specular sweep over the steel, and a glass rim on the flying play button. Apple's WWDC25 Liquid Glass notes are in `pass-2/research-intro.md` §4 (VERIFIED).
- **Small sizes get their own drawing.**
  - At 16–24 px (`mark-small.svg`) the antennas go and five thick rays remain.
  - Checked on Windows dark and light backgrounds in `logo/final-tv/size-sheet.png`.
  - Not yet seen on a real desktop: NOT RUN.
- **Wordmark unchanged from Pass 1:** Geist 620, with a round cyan dot on the i that matches the antenna tip.

## Files (`logo/final-tv/`)

| File | What it is |
|---|---|
| `mark.svg` | The TV mark. |
| `mark-small.svg` | The 16–24 px drawing. |
| `mark-breakout.svg` (and `.png`) | The intro's hit frame (T3). |
| `wordmark.svg` | The wordmark. |
| `lockup-horizontal` | Horizontal lockup, `.svg` and `.png`. |
| `lockup-stacked` | Stacked lockup for the startup overlay, `.svg` and `.png`. |
| `icon-tile.svg`, `icon-tile-small.svg` | Icon tiles. |
| `icon-16.png` … `icon-1024.png` | Icon PNGs. |
| `EasyFlix-TV.ico` | 9 sizes, each rendered from vector. |
| `hero-dark.png`, `size-sheet.png` | Hero image and size sheet. |
| `brand-geometry.json` | Every rectangle, polygon and colour in mark space, for the WPF build. |

## Open questions

1. T2 as the logo and T3 as the key frame: confirm, or swap.
2. Trademark search for a TV-plus-play mark. It is a common idea, so a search matters more than for the E. UNKNOWN.
3. A real desktop check of `EasyFlix-TV.ico` at 100%, 125% and 150%. NOT RUN.
