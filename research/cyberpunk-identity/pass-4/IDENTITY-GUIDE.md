# EasyFlix identity guide (Pass 4, updated for round 2)

This is the identity for the new logo and intro. The logo still needs the owner's final yes. Until then, nothing in the app changes.

## 1. The idea in one line

**A CRT monitor whose play button is made of light turning into a cyberpunk spectrum.**
- Steel and glass carry the premium feel.
- The spectrum lines and the cyan/magenta split carry the cyberpunk.
- The cyan power LED and the cyan i dot carry the cute.

## 2. Logo

| Use | File (`logo/final-crt/`) | Rule |
|---|---|---|
| App icon, 32 px and up | `icon-tile.svg`, `icon-32.png` … `icon-1024.png` | Opaque near-black tile with a 7.5% radius. The violet top light line appears at 48 px and up only. |
| App icon, 16–24 px | `icon-tile-small.svg`, `icon-16/20/24.png` | No stand, five thick lines. |
| Windows ICO | `EasyFlix-CRT.ico` | 16, 20, 24, 32, 40, 48, 64, 128, 256, each rendered from vector. |
| Startup overlay, splash | `lockup-stacked.svg` | Monitor above the wordmark, with the tagline below in #8E9AAD. |
| Headers, website nav | `lockup-horizontal.svg` | The monitor is about 2.3× the cap height. |
| Poster, website hero | `mark-breakout.svg` | The intro's hit frame (the play bursting through the glass). |
| Intro first frame | `mark-off.svg` | The monitor switched off. |
| Build numbers | `brand-geometry.json` | Every shape and colour in 100-unit mark space. |

**Clear space:** keep at least the screen's inner padding (6.5 units) clear on every side.
**Minimum size:** 16 px, using the small drawing.

**Don'ts:**
- No outline-only or neon-stroke version.
- No gradient on the rays.
- Don't move the split into red/blue; use brand cyan/magenta only.
- Never draw a white beam entering a triangle with a rainbow fan leaving it: that is the *Dark Side of the Moon* cover.
- No rounded "bubble" monitor.
- No knobs or extra details.
- Don't rotate the play.
- No glitch on the wordmark in stills.

## 3. Colour (HEX)

| Token | HEX | Role |
|---|---|---|
| `Set` | `#05060A` | Background of the app and the intro |
| `Glass` | `#07080E` | Monitor screen |
| `Steel.Hi` / `Steel.Mid` / `Steel.Lo` | `#F2F5FB` / `#B9C1D0` / `#6F788B` | Monitor housing gradient (molten steel) |
| `Mark` | `#F8FAFF` | Rays' white core, wordmark |
| `Cyan` | `#35D3FF` | Left fringe, power LED, i dot |
| `Magenta` | `#FF4FD8` | Right fringe (now part of the still logo, by the owner's choice) |
| `Spectrum` | `#35D3FF` `#3D7BFF` `#7B6CFF` `#B14DFF` `#FF4FD8` `#FF2E88` `#FFB23E` | The 7 prism lines, top to bottom; each fades in from white over its first 20%. No green. |
| `Violet` | `#7B6CFF` | Room light: screen glow, icon top line, intro bloom. Never a fill. |
| `Violet.Deep` | `#4B3FD6` | Accent on light backgrounds |
| `Muted` | `#8E9AAD` | Tagline, status line |

## 4. Typography

- **Wordmark:** outlined from **Geist** at weight 620, tracking −1.8%. Source: google/fonts, SIL OFL 1.1; licence in `fonts/OFL.txt`. Ship it as outlines (path data), not as live text.
- **The i:** a dotless i with a round cyan dot, matching the power LED.
- **UI text:** unchanged; the app keeps its current font stack.

## 5. Light, effects and materials

- The monitor is the only light in the room. Violet bloom sits behind it, and the background stays near-black.
- **Chromatic split:** a cyan copy offset left and a magenta copy offset right, under a white core. Fringes appear only where the copies leave the shape.
  - Still logo: 1.4 units.
  - Motion: up to 32 px at a spike and 3% radial during the fly-through.
  - Back to 0 at rest.
- **Glitch:** whole scan-line bars shift sideways in 2–4 frame bursts, only on events.
- **Molten steel:** a three-stop gradient, plus in motion a specular highlight that sweeps once.
- **Liquid glass:** a 16% diagonal sheen on the screen, plus in motion a glass rim on the flying play button.

## 6. Design principles (from Passes 1–3)

1. One physical idea: the logo is made of light lines, and the animation reveals that (the Netflix principle). Every beat comes from it.
2. Spectacle has a job: it opens into the app, and the app is the destination.
3. Heavy glitch, used rarely: spikes on events, always settling to clean.
4. Hard geometry with one soft accent: the cyan dot.
5. Respect the user: brand on frame one, skippable, reduced-motion aware, never a fixed wait.
