# START HERE: the EasyFlix identity study, conclusion first

Branch `prep/offload-2027-01-02`, made 2027-01-02 from `research/cyberpunk-identity-2027-01-01` at `366094f`. The whole study is in this folder. If that research branch has newer commits, they win over this copy.
Tags: VERIFIED / INFERRED / UNKNOWN / NOT RUN. Nothing here is built (NOT RUN). The app still shows the old film-reel icon.

## 1. The conclusion (read this, then build)

**Logo:** a steel CRT monitor on a black set (`#05060A`). Its play button is 7 light lines that start white and turn into a cyberpunk spectrum (`#35D3FF #3D7BFF #7B6CFF #B14DFF #FF4FD8 #FF2E88 #FFB23E`, no green), with cyan/magenta fringes. One cute detail: a cyan power LED. Files: `logo/final-crt/`. Owner approved the direction; show him the logo once more before the app icon changes.
**New since round 2 (owner, 2027-01-02):** robot legs replace the neck and base, and the screen's light lights the room. See section 2. This changes the logo drawing and the OPEN timeline.

**Why it works (INFERRED from the Netflix ident, VERIFIED sources in `round-2/ROUND-2-REPORT.md`):** the logo is made of colour lines, and the animation reveals what it is made of. Zoom until the play's own lines open into a spectrum. Colour comes from inside the logo, never added from outside.

**Motion, all three skippable and reduced-motion aware:**
- **OPEN 1.65 s** (later launches the same day ~0.9 s): monitor off, flickers on, lines draw in, the play breaks the glass, camera flies into the lines, a ray storm with heavy chromatic split, the app appears inside it. If the library is still loading at 1.0 s, the storm drifts until ready. The app is never shown half-loaded, and startup never waits on the animation.
- **CLOSE 0.65 s:** lines sweep over the app, gather into the play, fly back into the monitor, CRT switch-off (a line, then a dot).
- **PLAYER 0.38 s:** a burst of spectrum lines while mpv starts. Never delays playback.

**Hard rules for the build:** no new NuGet packages; first run and `--import-handoff` unchanged; one small shader at most; new branch, no merge. Full list: `pass-4/CLAUDE-CODE-HANDOFF.md` section 0.

## 2. Owner's new wishes (2027-01-02), his words

> the crt monitor logo could have like cyberpunk robot legs maybe instead of a regular stand, and the logo could use those legs to be more animated and more fun, the legs can make the tv jump and can add some mobility to the logo, they need skeletal framing and they need to be cyberpunk themed and they need to react to our currently existing animation adequately to make the logo seem alive. bouncing and nodding around is cute too. pixar lamp vibes from the pixar movie intros is cute. lets maintain our idea that we have decided on tho. make sure the tv flickers to be turned on, and that the light from the tv makes the entire screen and surroundings glow with volumetric lighting, the glow only is emited when the tv is on, so when its flickering, the glow should disapear while the tv is off, it should act like a real display in that sence, where the light being emited is coming from the display itself.

### 2a. What that means for the logo (INFERRED design notes, to check with the owner)
- Two legs, each three rigid parts (upper, lower, foot) with visible hinge joints and thin pistons: "skeletal framing". Steel ramp `#F2F5FB → #B9C1D0 → #6F788B`, dark joints, a tiny cyan light at each knee. No green, no circuit-board texture (IDENTITY-GUIDE "not" list).
- Keep the monitor, prism play and LED exactly as chosen. Legs replace only the neck and base.
- At 16 to 48 px the legs are dropped, as the stand already is at 16 to 24 px. The app icon stays the monitor alone unless the owner asks otherwise.
- Character, not a mascot face: the screen never gets eyes. Its "face" is the way it tilts.

### 2b. What that means for OPEN (keep the 1.65 s budget)
| Time | Beat | Legs | Light |
|---|---|---|---|
| 0.00 to 0.15 | Monitor sits, crouched a little | Knees bent (anticipation) | Screen off: room dark, no glow |
| 0.15 to 0.45 | Flicker on: 2 to 3 off/on blinks | A small startled straighten on the first blink | Glow follows the screen exactly: off when the screen is off |
| 0.45 to 0.70 | Lines draw in | One curious head tilt (nod), about 8° | Glow steady, tinted by the lines |
| 0.70 to 0.95 | Play breaks the glass | A hop with squash on landing, the existing "one small spring" recoil | Brightest moment |
| 0.95 to 1.65 | Camera flies in, storm, app appears | Out of frame | Storm is the light |
- CLOSE: after the switch-off dot, no leg move (the glow dies with the screen). PLAYER: no legs (0.38 s is too short).
- Reduced motion: no hop, no tilt; a simple fade-on, and the glow still appears only with the screen.
- Pixar lamp feel = anticipation before each move, overshoot and settle, the head leads and the body follows. Use `emil-design-eng` / `apple-design` springs, one per move.

### 2c. "The light comes from the display" (engineering rule, INFERRED)
- One value, `screenEmission` 0 to 1, drives the screen brightness, the room glow and any light on the legs and floor. Flicker = animate only that value. Then the glow can never be on while the screen is off.
- Volumetric look without a heavy renderer: a soft cone or radial falloff in front of the glass, an additive blurred copy of the screen, and a faint floor pool, each with opacity = `screenEmission` times its own strength. Check the cost on the owner's laptop on battery (the plan measured 51 to 78 % of frames there).
- NOT RUN: any of this on Windows.

## 3. Reading order for the full study
1. `pass-4/CLAUDE-CODE-HANDOFF.md` (v2): the build spec. Section 2 of this file adds legs and light.
2. `round-2/ROUND-2-REPORT.md`: owner's words, how the Netflix zoom works.
3. `pass-4/IDENTITY-GUIDE.md`: colours, logo files, rules.
4. `storyboard-v2/open|close|player/FRAMES.md`: frames to match. They have no legs yet.
5. `logo/final-crt/`: SVGs, ICO, `brand-geometry.json`. Legs not drawn yet.
6. History: `pass-1` to `pass-3`, `pass-1b`, `SOURCES.md`, `comparison/index.html`.

## 4. Still open
- Legs drawn as SVG and shown to the owner: NOT DONE.
- Storyboard frames with legs and glow: NOT DONE.
- Exact Netflix ident length: UNKNOWN.
