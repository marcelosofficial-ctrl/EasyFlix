# EasyFlix identity and intro: the conclusion (read this first)

Updated 2027-01-02. This is the result of the whole study. The study itself is linked at the bottom.
- Nothing is built yet. The EasyFlix Claude Code chat builds everything from `pass-4/CLAUDE-CODE-HANDOFF.md`.
- Tags: VERIFIED / INFERRED / UNKNOWN / NOT RUN.

## 1. The logo: "Broadcast", a CRT monitor on robot legs

- A steel CRT monitor whose play button is **7 light lines turning from white into a cyberpunk spectrum**, with cyan and magenta fringes. It stands on two **skeletal cyberpunk robot legs** with cyan joint lights and magenta toe strips.
- The cute part comes from its body language (Pixar-lamp hops and nods) and the cyan power LED. It has no face.
- Files: `logo/final-crt-legs/`:

| File | What it is |
|---|---|
| `mark.svg` | The logo |
| `mark-off.svg` | The logo switched off |
| `pose-*.svg`, `pose-sheet.png` | The six poses |
| `icon-*.png`, `EasyFlix-CRT-Legs.ico` | App icons |
| `hero-dark.png` | Hero image |
| `lockup-stacked.svg` | Stacked lockup |
| `rig.json` | The leg rig, for the build |
| `light/` | Glow textures |

- At 16–24 px the icon uses the leg-free drawing (`logo/final-crt/icon-tile-small.svg`).
- Wordmark: Geist (OFL) at weight 620, with a round cyan dot on the i.

## 2. Palette (HEX)

| Role | Value |
|---|---|
| Set (background) | `#05060A` |
| Glass | `#07080E` |
| Steel | `#F2F5FB` → `#B9C1D0` → `#6F788B` |
| Legs | graphite `#3A4050` / `#20242E`; joints `#35D3FF`; toes `#FF4FD8` |
| Spectrum, top to bottom | `#35D3FF` `#3D7BFF` `#7B6CFF` `#B14DFF` `#FF4FD8` `#FF2E88` `#FFB23E` (no green) |
| Room light (screen glow) | `#9670FF` when on; `#AAC8FF` in the flicker; `#C85AF0` at the breakout |
| Text / muted | `#F8FAFF` / `#8E9AAD` |

## 3. The three animations

Stills: `storyboard-v3/open`, `storyboard-v3/close` and `storyboard-v2/player`, each with a `FRAMES.md`.

| Version | Length | What happens |
|---|---|---|
| **OPEN** (app start) | 1.65 s; holds in the colour storm until the library is loaded | Off (the monitor sits in the dark) → it flickers on, lighting the room only while the glass is lit → stands and nods → the prism light draws in → crouches → hops as the play button breaks out of the glass → the camera dives into the play's colour lines (the Netflix N principle) → a ray storm with heavy chromatic aberration → the app appears inside the storm |
| **CLOSE** (app exit) | 0.65 s | The lines sweep over the app and gather into the play → it flies home → the monitor lands, nods goodbye, and switches off to a line, a dot, then dark |
| **PLAYER** (Play pressed) | 0.38 s | A burst of spectrum lines while the player starts; it never delays playback |

## 4. Key rules

1. **The display is the only light.** The room glows only while the glass is lit, and goes dark when it flickers off. One brightness value drives both.
2. **Colour comes from inside the logo** (the Netflix principle). The zoom reveals the lines the play is made of.
3. **A distraction, not a wait.** The first second plays at once, the storm holds until the library is loaded, and the app never appears half-loaded. Any key or click skips. Later launches the same day are compressed to about 0.9 s.
4. **Safety:** at most 3 flashes in any second (WCAG 2.3.1, VERIFIED). With Windows animations off, OPEN is a 0.2 s fade, and CLOSE and PLAYER don't play.
5. **Build:** vector layers, transforms, one OpacityMask, pre-made glow textures and one small ps_2_0 channel-split shader. No new packages. First-run and `--import-handoff` are untouched.
6. **Don'ts:** no white beam entering a triangle with a rainbow leaving it (the *Dark Side of the Moon* cover), no green, no mascot face, no rounded bubble shapes.

## 5. Read next

1. `pass-4/CLAUDE-CODE-HANDOFF.md`: **the build spec**: architecture, timelines, leg rig, light, lifecycle and acceptance tests.
2. `pass-4/IDENTITY-GUIDE.md`: brand rules.
3. `round-3/ROUND-3-REPORT.md`, `round-2/ROUND-2-REPORT.md`, `pass-1b/`: the owner's words and the changes in each round.

## 6. The full study, oldest first

| Part | What it covers |
|---|---|
| `pass-1/` | Cyberpunk research (about 60 sources) and the first logo round (E Monogram and 6 alternatives) |
| `pass-1b/` | The retro-TV direction |
| `pass-2/` | Intro research (about 30 sources) and the first storyboard |
| `pass-3/` | Tools, skills, plugins, and the AI logo sites from the owner's search screenshot |
| `pass-4/` | Identity guide and handoff |
| `round-2/` | CRT, prism, Netflix zoom, and the open/close/player versions |
| `round-3/` | Legs and the screen as the only light |
| `SOURCES.md` | Every link |
| `comparison/` | The visual comparison page |
| `tools/` | Scripts that rebuild every image |
