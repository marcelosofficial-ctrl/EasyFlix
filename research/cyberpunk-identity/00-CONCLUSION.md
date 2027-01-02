# EasyFlix identity and intro: the conclusion (read this first)

Updated 2027-01-02. This is the result of the whole study. The study itself is linked at the bottom.
- Nothing is built yet. The EasyFlix Claude Code chat builds everything from `pass-4/CLAUDE-CODE-HANDOFF.md`.
- Tags: VERIFIED / INFERRED / UNKNOWN / NOT RUN.

## 1. The logo: "Broadcast", a CRT monitor on two crab legs

- A steel CRT monitor whose play button is **7 light lines turning from white into a cyberpunk spectrum**, with cyan and magenta fringes. It stands on two **short, pointed crab legs**, one at each bottom corner. Each has an armoured arm that rises to a high knee with a barb, and a steel blade that drops to a sharp tip. The joints are hexagons with cyan cores, and a magenta light edge runs down each blade.
- The cute part comes from its body language (it squats, springs and tilts) and the cyan power LED. It has no face.
- Files: `logo/final-crt-crab/` (the round-3 legs in `logo/final-crt-legs/` are set aside):

| File | What it is |
|---|---|
| `mark.svg` | The logo |
| `mark-off.svg` | The logo switched off |
| `pose-*.svg`, `pose-sheet.png` | The six poses |
| `icon-*.png`, `EasyFlix-CRT-Crab.ico` | App icons |
| `hero-dark.png` | Hero image |
| `lockup-stacked.svg`, `wordmark.svg` | Stacked lockup, and the wordmark as outlines |
| `rig.json` | The leg rig, for the build |
| `light/` | Glow textures |
| `../../web/` | The same rig, marks and masks for the browser version |

- At 16–24 px the icon uses the leg-free drawing (`logo/final-crt/icon-tile-small.svg`).
- Wordmark: Geist (OFL) at weight 620, with a round cyan dot on the i.

## 2. Palette (HEX)

| Role | Value |
|---|---|
| Set (background) | `#05060A` |
| Glass | `#07080E` |
| Steel | `#F2F5FB` → `#B9C1D0` → `#6F788B` |
| Legs | graphite `#2A2F3B` / `#20242E` and steel; joints `#35D3FF`; blade edge `#FF4FD8` |
| Spectrum, top to bottom | `#35D3FF` `#3D7BFF` `#7B6CFF` `#B14DFF` `#FF4FD8` `#FF2E88` `#FFB23E` (no green) |
| Room light (screen glow) | `#9670FF` when on; `#AAC8FF` in the flicker; `#C85AF0` at the breakout |
| Text / muted | `#F8FAFF` / `#8E9AAD` |

## 3. The three animations

Stills: `storyboard-v4/open`, `storyboard-v4/close` and `storyboard-v2/player`, each with a `FRAMES.md`.

| Version | Length | What happens |
|---|---|---|
| **OPEN** (app start) | 1.65 s; holds in the colour storm until the library is loaded | Off (the monitor sits in the dark) → it flickers on, lighting the room only while the glass is lit → it rises on its blades and tilts → the prism light draws in → it squats → it springs as the play button breaks out of the glass → the camera dives into the play's colour lines (the Netflix N principle) → a ray storm with heavy chromatic aberration → the app appears inside the storm |
| **CLOSE** (app exit) | 0.65 s | The lines sweep over the app and gather into the play → it flies home → the monitor lands, nods goodbye, and switches off to a line, a dot, then dark |
| **PLAYER** (Play pressed) | 0.38 s | A burst of spectrum lines while the player starts; it never delays playback |
| **WEB OPEN** (a friend opens a movie-night room link in a browser) | Same as OPEN | The same opening in the web player while it joins the room and gets the picture ready. After 2.5 s in a waiting room it shows the calm waiting screen instead. No CLOSE or PLAYER on the web |

## 4. Key rules

1. **The display is the only light.** The room glows only while the glass is lit, and goes dark when it flickers off. One brightness value drives both.
2. **Colour comes from inside the logo** (the Netflix principle). The zoom reveals the lines the play is made of.
3. **A distraction, not a wait.** The first second plays at once, the storm holds until the library is loaded, and the app never appears half-loaded. Any key or click skips. Later launches the same day are compressed to about 0.9 s.
4. **Safety:** at most 3 flashes in any second (WCAG 2.3.1, VERIFIED). With Windows animations off, OPEN is a 0.2 s fade, and CLOSE and PLAYER don't play.
5. **Build:** vector layers, transforms, one OpacityMask, pre-made glow textures and one small ps_2_0 channel-split shader. No new packages. On the web: HTML layers with WAAPI, masks and `mix-blend-mode` for the colour split, and the ready-made `web/rig.js`. First-run and `--import-handoff` are untouched.
6. **Don'ts:** no white beam entering a triangle with a rainbow leaving it (the *Dark Side of the Moon* cover), no green, no mascot face, no rounded bubble shapes.

## 5. Read next

1. `pass-4/CLAUDE-CODE-HANDOFF.md` (version 4): **the build spec**: architecture, timelines, leg rig, light, the web version (section 2c), lifecycle and acceptance tests.
2. `pass-4/IDENTITY-GUIDE.md`: brand rules.
3. `round-4/ROUND-4-REPORT.md`, `round-3/ROUND-3-REPORT.md`, `round-2/ROUND-2-REPORT.md`, `pass-1b/`: the owner's words and the changes in each round.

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
| `round-4/` | Crab legs and the browser version |
| `web/` | Ready-made parts for the browser version |
| `SOURCES.md` | Every link |
| `comparison/` | The visual comparison page |
| `tools/` | Scripts that rebuild every image |
