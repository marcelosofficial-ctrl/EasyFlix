# EasyFlix identity and intro: the conclusion (read this first)

Updated 2027-01-02. This is the result of the whole study. The study itself is linked at the bottom.
- Nothing is built yet. The EasyFlix Claude Code chat builds everything from `pass-4/CLAUDE-CODE-HANDOFF.md`.
- Tags: VERIFIED / INFERRED / UNKNOWN / NOT RUN.

## 0. Round 9 and the hand-off (read this part first)

Design and animation now move to the EasyFlix Claude Code chat. Everything here is reference for it: improve it, don't trace it.

- **Opening, round 9** (`round-9/CUE-SHEET.md`, playable at `prototype/index.html`, frames in `round-9/frames/`):
  - dark except the antenna light; two flickers of the glass only; TV static as it catches (no "pew");
  - EASYFLIX projected from the whole glass; the play bursts out of the glass with shards;
  - **the dive:** the play's 7 stripes are bundles of thin scanline strands at 7 depths; the camera flies through them, near strands pass it, far ones lag; the play outline opens and the strands continue past it, so the lines come out of the play;
  - **the app is inside and behind the lines:** strands are windows onto the app, the app shows dimly between them, and the strands thicken until the app is fully there; no black centre and no fade (tested);
  - usable at about 1.26 s on a warm start.
- **The key finding from the deep dive** (`deep-dive/`): in the Netflix Originals ident the colours come from *inside* the N because its strokes are made of the lines; red is what they look like packed together. So **an EasyFlix mark must be made of lines from its own world**: a CRT screen is made of scanlines and phosphor stripes, and the play already has 7 spectrum stripes. Don't copy Netflix's vertical ribbons, red or sound.
- **The owner's critique:** the TV "is plain and boring without the lights and the effects". The mark must be interesting on its own, unlit and at 16 px.
- **Logo directions for the Claude Code chat to explore** (short notes, INFERRED; not rendered here):
  1. **A. Futuristic CRT** (today's): recognisable; plain when unlit. Give the body its own line structure (scan grooves, a phosphor-stripe screen) so it is never just a box.
  2. **B. TV as a portal:** the screen is the aperture the camera enters; best animation fit; simplify to screen outline plus play for the icon.
  3. **C. E + play + screen:** the E's three arms are three strand bundles; strong at small sizes and ties to the name.
  4. **D. Ribbon symbol:** strong in motion, but the closest to Netflix; risky.
  5. **E. Abstract symbol:** timeless, but loses the TV and the name link.
  6. **F. Hybrid:** a CRT silhouette whose screen holds an E or play built from scanlines. Suggested first to try.
  - Judge each on: made of lines (can it split into strands?), unlit interest, 16 px icon, mono version, link to "EasyFlix".
- **Tested:** `prototype/test-dark.mjs` (light rules, two flickers, glitch timing, the centre never black, full cover before the app).

## 0b. Round 8 (still holds where round 9 doesn't change it)

- **Logo:** version A, rebuilt on one construction (`round-8/CONSTRUCTION.md`, overlay `logo/r8/construction.png`):
  - the glass is a golden rectangle, and every other size comes from it by powers of phi;
  - an equilateral play sits with its centroid on the glass centre;
  - one stroke unit and one corner rule, and a symmetric body;
  - the antenna at 42.5 degrees (180 minus the golden angle), with its red light always on and no joint circle;
  - legs dropping housing / phi^2;
  - the title spaced optically.
  - Files: `logo/r8/`.
- **Opening** (`round-8/CUE-SHEET.md`, playable at `prototype/index.html`):
  - dark except the antenna light, then two clear flickers of the glass only, with nothing else lit;
  - it catches, and EASYFLIX is projected from the whole glass;
  - the play bursts out of the glass, throwing shards outward;
  - its lines become windows onto the app, which appears inside them;
  - usable at about 1.26 s on a warm start.
- **Tested:** `prototype/test-dark.mjs` checks every millisecond that nothing but the antenna is lit while the glass is off, that the glitch only appears at the breakout, and that there are two flickers.
- **Next:** the EasyFlix Claude Code chat builds its own version from the cue sheet and the construction, and the owner compares it with ours.

## 0c. Round 7 (still holds where round 8 doesn't change it)

- **The pick is version A**, the monitor on four short splayed legs (`logo/r6/A-legs/`), now with a **red light on the antenna tip** that glows and stays on the whole time, even with the TV off.
- **The beam has no lines**: a soft, wide glow from the whole glass down to EASYFLIX on the floor.
- **No light at all** while the TV is off or flickering. Only the glass flickers; the room, beam, title and stand lights come on when it catches.
- **Length fitted to the real start:** a warm start is ready in about 1.0 to 1.2 s (measured), so the app appears at about 1.2 s and works at 1.3 s. A cold first start (about 3 s) holds in the storm until ready.
- **Sound is optional** (a setting): CRT cold start, bulb buzz, electric burst (no glass-break sound: the owner removed it), an original console-style swell (not the PlayStation sound) and a wind rush.
- **Playable concept:** `prototype/index.html` (with and without sound). **Script:** `round-7/CUE-SHEET.md`.
- **Next:** the EasyFlix Claude Code chat makes its own version from this reference, and the owner compares both and picks one.

## 0b. Round 6 (still holds where round 7 doesn't change it)

This is the last concept round. **The EasyFlix Claude Code chat now does the final logo files and all the motion**, and should improve on these mockups, not trace them.

- **Two versions for the owner to choose from** (`logo/r6/`):
  - **A, legs:** four short, splayed, tapered legs with cyan collar lights and magenta tips (`A-legs/hero.jpg`).
  - **B, stand:** the round-5 stand (`B-stand/hero.jpg`).
- **Both** have a telescopic antenna that comes out of the right side and leans in over the top.
- **The beam leaves the whole glass, edge to edge**: a hard-edged, faceted frustum from the four glass corners down to EASYFLIX on the floor (`logo/r6/projection-r6.json`).
- **The breakout** makes the title glitch like a broken projector: torn slices, a knocked frame and prism colours, while the housing kicks back and the antenna whips. Stills: `storyboard-v6/A` and `storyboard-v6/B`; the rest of the opening is unchanged from `storyboard-v5/open`.
- **Fonts:** Tanker now; try Array beside it (its licence still needs checking on its page, see `round-6/ROUND-6-REPORT.md`). Never commit either font file.
- Sections 1 to 4 below describe round 5 and still hold, except where this section differs.

## 1. The logo: "Broadcast", a CRT monitor that projects its own name

- A steel CRT monitor whose play button is **7 light lines turning from white into a cyberpunk spectrum**, with cyan and magenta fringes.
- It sits on a **cyberpunk stand**: a hex pivot, a yoke, a faceted spine with a cyan light slot, two steel struts and a chamfered plinth with a magenta underglow. The legs of rounds 3 and 4 are scrapped.
- **The title is projected out of the screen.** The glass throws a cone of light onto an invisible floor in front of it, and EASYFLIX lands there in **Tanker**, in the spectrum, with scanlines, grain and heavy chromatic aberration, like an old projector.
- Files: `logo/final-crt-stand/`:

| File | What it is |
|---|---|
| `hero-dark.png` | The main lockup: the monitor projecting its title |
| `mark.svg`, `mark-off.svg` | The monitor on its stand, on and off |
| `icon-*.png`, `EasyFlix-CRT-Stand.ico` | App icons (16–24 px use the stand-free drawing) |
| `stand.json` | The stand and its movement limits |
| `title/projection.json` | The cone and floor geometry, with the ready homography and CSS `matrix3d` |
| `title/title-texture.png`, `title/wordmark-tanker.svg` | The projected title texture and the flat title outlines |
| `light/` | Glow textures |
| `../../web/` | The same parts for the browser version |

- **Font licence:** Tanker is free for logos under the ITF Free Font License (VERIFIED). Ship only outlines and images, **never the font files**. Backup: Anton (SIL OFL).

## 2. Palette (HEX)

| Role | Value |
|---|---|
| Set (background) | `#05060A` |
| Glass | `#07080E` |
| Steel | `#F2F5FB` → `#B9C1D0` → `#6F788B` |
| Stand | graphite `#2A2F3B` / `#20242E` and steel; slot and pivot `#35D3FF`; underglow `#FF4FD8` |
| Spectrum, top to bottom | `#35D3FF` `#3D7BFF` `#7B6CFF` `#B14DFF` `#FF4FD8` `#FF2E88` `#FFB23E` (no green) |
| Room light (screen glow) | `#9670FF` when on; `#AAC8FF` in the flicker; `#C85AF0` at the breakout |
| Text / muted | `#F8FAFF` / `#8E9AAD` |

## 3. The three animations

Stills: `storyboard-v5/open`, `storyboard-v5/close`, `storyboard-v5/browser` and `storyboard-v2/player`, each with a `FRAMES.md`.

| Version | Length | What happens |
|---|---|---|
| **OPEN** (app start) | 1.7 s; holds in the colour storm until the library is loaded | Off → the light flickers on like an old bulb struggling to catch, lighting the room only while the glass is lit → the glass projects EASYFLIX onto the floor (the monitor holds still) → the prism light draws in → everything swells → the play button explodes out of the glass, the beam cuts and the title tears apart → the camera dives into the play's colour lines (the Netflix N principle) → a ray storm with heavy chromatic aberration → the app appears inside the storm |
| **CLOSE** (app exit) | 0.65 s | The lines sweep over the app and gather into the play → it flies home → the title is projected for a beat → the CRT switches off to a line, a dot, then dark, taking the beam and the title with it |
| **PLAYER** (Play pressed) | 0.38 s | A burst of spectrum lines while the player starts; it never delays playback |
| **WEB OPEN** (a friend opens a movie-night room link in a browser) | Same as OPEN (1.7 s) | The same opening in the web player while it joins the room and gets the picture ready. After 2.5 s in a waiting room it shows the calm waiting screen instead. No CLOSE or PLAYER on the web |

## 4. Key rules

1. **The display is the only light.** The room, the stand lights, the beam and the projected title glow only while the glass is lit, and go dark when it flickers off. One brightness value drives them all.
2. **Careful with the text.** The monitor holds still while the title is projected, and the projection is keystone-corrected so the letters stay readable.
3. **Colour comes from inside the logo** (the Netflix principle). The zoom reveals the lines the play is made of.
4. **A distraction, not a wait.** The first second plays at once, the storm holds until the library is loaded, and the app never appears half-loaded. Any key or click skips. Later launches the same day are compressed to about 1.0 s.
5. **Safety:** at most 3 flashes in any second (WCAG 2.3.1, VERIFIED). With Windows animations off, OPEN is a 0.2 s fade, and CLOSE and PLAYER don't play.
6. **Build:** vector layers, transforms, one OpacityMask, pre-made glow textures and one small ps_2_0 channel-split shader. No new packages. On the web: HTML layers with WAAPI, masks, `mix-blend-mode` for the colour split, and a ready CSS `matrix3d` for the floor. First-run and `--import-handoff` are untouched.
7. **Don'ts:** no white beam entering a triangle with a rainbow leaving it (the *Dark Side of the Moon* cover), no green, no mascot face, no rounded bubble shapes, no legs, and never the Tanker font file in the repo.

## 5. Read next

1. `pass-4/CLAUDE-CODE-HANDOFF.md` (version 5): **the build spec**: architecture, timelines, the stand, light, the web version (2c), the projected title (2d), lifecycle and acceptance tests.
2. `pass-4/IDENTITY-GUIDE.md`: brand rules.
3. `round-5/ROUND-5-REPORT.md`, `round-4/ROUND-4-REPORT.md`, `round-3/ROUND-3-REPORT.md`, `round-2/ROUND-2-REPORT.md`, `pass-1b/`: the owner's words and the changes in each round.

## 6. The full study, oldest first

| Part | What it covers |
|---|---|
| `pass-1/` | Cyberpunk research (about 60 sources) and the first logo round (E Monogram and 6 alternatives) |
| `pass-1b/` | The retro-TV direction |
| `pass-2/` | Intro research (about 30 sources) and the first storyboard |
| `pass-3/` | Tools, skills, plugins, and the AI logo sites from the owner's search screenshot |
| `pass-4/` | Identity guide and handoff |
| `round-2/` | CRT, prism, Netflix zoom, and the open/close/player versions |
| `round-3/` | The first legs (set aside) and the screen as the only light |
| `round-4/` | Crab legs (set aside) and the browser version |
| `round-5/` | The stand, the projected title in Tanker, the old-bulb flicker |
| `web/` | Ready-made parts for the browser version |
| `SOURCES.md` | Every link |
| `comparison/` | The visual comparison page |
| `tools/` | Scripts that rebuild every image |
