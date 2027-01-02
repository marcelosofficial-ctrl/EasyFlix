# EasyFlix identity guide (Pass 4, updated for round 5)

This is the identity for the new logo and intro. The logo still needs the owner's final yes. Until then, nothing in the app changes.

## 1. The idea in one line

**A CRT monitor whose play button is made of light turning into a cyberpunk spectrum.**
- Steel and glass carry the premium feel.
- The spectrum lines and the cyan/magenta split carry the cyberpunk.
- The cyan power LED and the title projected out of the screen carry the fun.

## 2. Logo

| Use | File (`logo/final-crt/`) | Rule |
|---|---|---|
| App icon, 32 px and up | `icon-tile.svg`, `icon-32.png` … `icon-1024.png` | Opaque near-black tile with a 7.5% radius. The violet top light line appears at 48 px and up only. |
| App icon, 16–24 px | `icon-tile-small.svg`, `icon-16/20/24.png` | No stand, five thick lines. |
| Windows ICO | `EasyFlix-CRT.ico` | 16, 20, 24, 32, 40, 48, 64, 128, 256, each rendered from vector. |
| Hero, splash, website | `../final-crt-stand/hero-dark.png` | The monitor on its stand projecting EASYFLIX onto the floor. This is the main lockup from round 5. |
| Flat title (where nothing is projected) | `../final-crt-stand/title/wordmark-tanker.svg` | The Tanker outlines. |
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
- No glitch on the flat title in stills. The projected title keeps its colour split, because that is the look.

## 2b. Stand, title and light (round 5)

- **Stand:** the legs are scrapped. The monitor sits on a cyberpunk stand, all hard polygons:
  - a hex pivot and a chamfered yoke under the housing;
  - a faceted spine with a cyan light slot;
  - two steel tension struts;
  - a wide chamfered plinth with a magenta underglow.
  - Files: `logo/final-crt-stand/` (`mark.svg`, icons, `stand.json`). At 16–24 px, use the stand-free drawing.
- **Title:** EASYFLIX in **Tanker**, projected out of the glass as a cone of light onto the floor in front of the monitor. It is upright for the viewer, in the spectrum with a white core, with CRT scanlines, heavy colour split, grain and soft focus, like an old projector. Geometry: `logo/final-crt-stand/title/projection.json`.
- **Movement:** only the housing moves, a few degrees on its pivot: a shudder in the flicker and a recoil at the breakout. It holds still while the title is projected. No face, no eyes.
- **Light:** the screen is the only light source. While the glass is lit it lights the room: bloom, volumetric shafts, a floor pool and a rim on the steel. When the glass is off, everything is dark, including the stand lights, the beam and the title. The light flickers on like an old bulb struggling to catch.

## 3. Colour (HEX)

| Token | HEX | Role |
|---|---|---|
| `Set` | `#05060A` | Background of the app and the intro |
| `Glass` | `#07080E` | Monitor screen |
| `Steel.Hi` / `Steel.Mid` / `Steel.Lo` | `#F2F5FB` / `#B9C1D0` / `#6F788B` | Monitor housing gradient (molten steel) |
| `Mark` | `#F8FAFF` | Rays' white core, wordmark |
| `Cyan` | `#35D3FF` | Left fringe, power LED, stand slot and pivot |
| `Magenta` | `#FF4FD8` | Right fringe (now part of the still logo, by the owner's choice) |
| `Spectrum` | `#35D3FF` `#3D7BFF` `#7B6CFF` `#B14DFF` `#FF4FD8` `#FF2E88` `#FFB23E` | The 7 prism lines, top to bottom; each fades in from white over its first 20%. No green. |
| `Violet` | `#7B6CFF` | Room light: screen glow, icon top line, intro bloom. Never a fill. |
| `Violet.Deep` | `#4B3FD6` | Accent on light backgrounds |
| `Muted` | `#8E9AAD` | Tagline, status line |
| `Legs` | `#2A2F3B` / `#20242E` graphite and steel; joints `#35D3FF`; blade edge `#FF4FD8` | Lights on only while the screen is lit |
| `Room light` | on `#9670FF`, flicker `#AAC8FF`, charged `#AF5FFF`, breakout `#C85AF0` | Emitted by the glass |

## 4. Typography

- **Title (round 5):** **Tanker** by Indian Type Foundry (Fontshare), free under the ITF Free Font License v2.0 for logos and wordmarks (VERIFIED from the licence text). Ship it only as outlines or images. The licence forbids modifying, subsetting, converting or redistributing the font files, so they are never committed or shipped. Backup: **Anton** (SIL OFL).
- **Old wordmark:** Geist at weight 620 with the cyan i dot (rounds 1–4). Retired by the owner's choice of Tanker.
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
