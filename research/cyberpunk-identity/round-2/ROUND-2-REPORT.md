# Round 2: CRT monitor logo, prism play, and the open, close and player versions

Date: 2027-01-01, 23:37 UTC. This round follows the owner's answer to Pass 4.

## The owner's words (verbatim)

> keep broadcast, but the tv could look better, could be more like a crt monitor. the play button should be more colourful, like a prism effect, turning light into many colours, use a cyberpunk pallete of colours. study how the netflix logo works, i want it basically like that. the netflix logo zooms into the N and displays a bunch of colours that come from within the logo. i want it like that.
> we need a version for when the app opens and closes, and we need a faster version when users switch to player mode maybe? …
> the tv could start off, than it gets turned on with a flickering screen effect, than the play button shoots out of the tv, breaking the tv and the camera would pan in to zoom into the colour and light rays, overwhelming the entire app screen with colours and rays and crhomatic aberration. the animation shouldnt take long, and the app should be fully loaded while the animation plays out. the animation is there actually as a distraction while the app loads. i do not want users to feel like its too long. be thorough. and remmeber that claude code is making it, not you.

## 1. How the Netflix ident works

| Fact | Tag | Source |
|---|---|---|
| Imaginary Forces made it with Netflix's brand team: "Beams of colored light travel through space and converge to form the logo." | VERIFIED | https://imaginaryforces.com/project/netflix-originals |
| The idea: "turning this ribbon into vivid, colorful graphic beams of light", which "form an emotional and narrative spectrum". "The story is in the logo itself." | VERIFIED | https://imaginaryforces.com/post/netflix |
| Netflix: "the Netflix symbol breaks out into an array of colors"; a darker background sets "a cinematic mood"; the sound was kept. | VERIFIED | https://about.netflix.com/en/news/your-new-netflix-ident-animation-cue-netflix-sound |
| Short version, beat by beat (fan wiki, secondary): <br>• the N draws in from its left stroke to its right stroke <br>• the camera zooms into the N, which draws out as grouped lines <br>• the zoom continues into the lines of the left stroke "as their colors shift into various hues" <br>• it passes through the lines to black <br>Long version: coloured lines rain down, then turn out to be the inside of one red line that draws the N. | VERIFIED as the wiki's description; not an official breakdown | https://www.avid.wiki/Netflix_Originals |
| "The N rushes toward the viewer in a flurry of neon bands" — a "seconds-long piece of branding". | VERIFIED (press) | https://www.creativebloq.com/news/netflix-channels-the-magic-of-the-cinema-in-new-ident |
| Exact duration | UNKNOWN | — |

**The principle to copy** (INFERRED): the logo is *made of* colour lines, and the animation reveals what it is made of. You don't add colour from outside; you zoom until the logo's own lines open into a spectrum. For EasyFlix:
- the play button is drawn from 7 light lines;
- up close, each line is a bundle of thinner lines of neighbouring hues;
- the camera flies through them, and they become the storm that opens into the app.

That is "colours that come from within the logo".

## 2. The logo (`logo/final-crt/`)

- **CRT monitor, not a TV:**
  - Steel housing with a recessed inner bezel that gives the glass depth, and curved screen corners.
  - A chin with a vent slot and a **cyan power LED**. The LED takes over the antenna dot as the one cute detail.
  - A short neck and a base.
  - No antennas, which read as "TV".
- **Prism play:**
  - 7 lines; each starts as white light on the left and turns into its own colour of the spectrum by 20% of its length.
  - Thin cyan and magenta fringes keep the chromatic-aberration signature.
- **Cyberpunk spectrum**, top to bottom, cold to hot. No green, which would read as Matrix or hacker.

| Colour | HEX |
|---|---|
| Cyan | `#35D3FF` |
| Electric blue | `#3D7BFF` |
| Violet | `#7B6CFF` |
| Purple | `#B14DFF` |
| Magenta | `#FF4FD8` |
| Hot pink | `#FF2E88` |
| Amber | `#FFB23E` |

- **Small sizes:** 16–24 px drop the stand and use five thick lines. Checked on dark and light backgrounds (`size-sheet.png`). Not yet seen on a real desktop: NOT RUN.
- **Caution, INFERRED:** a white beam entering a triangle and a rainbow leaving it is the famous *Dark Side of the Moon* cover. Our play is *filled* with colour lines. Never draw a white beam going in and a rainbow fan coming out, in the logo or the intro.

## 3. Three versions

Stills are in `storyboard-v2/`. Each folder has its frames and a `FRAMES.md`.

| Version | When | Length | Beats |
|---|---|---|---|
| **OPEN** | App launch | 1.65 s if ready; holds in the storm while still loading | Off → flicker on → light draws in → charged → play breaks the glass → into the colour → ray storm (holds here until loaded) → overwhelm → reveal → clean |
| **CLOSE** | App exit | 0.65 s | App → lines sweep in → gather into the play → back into the monitor → CRT switch-off to a line → dot → closed |
| **PLAYER** | Pressing Play (mpv starts) | 0.38 s | Sweep of spectrum lines → full cover with a 2-frame play flash → streak off → the player window |

**"Distraction while loading"** (INFERRED): the open sequence runs its first second at once. If the library is still loading, it stays in the ray storm: lines keep drifting, with no new flashes, until loading is done. Only then does it reveal the app, so the app is always fully loaded when it appears. If the library loads fast, nothing waits and the open is 1.65 s.

**"Not too long"** (INFERRED):
- 1.65 s is under half of Xbox's 4 s boot, which was itself cut from 9 s (secondary source).
- Input works from 1.45 s.
- Any key or click skips.
- Later launches the same day run the compressed version (about 1 s).

## 4. Flash safety (WCAG 2.3.1, VERIFIED, see `pass-2/research-intro.md` §3.3)

| Moment | Why it passes |
|---|---|
| Flicker at 140 ms | Stays inside the small screen, well under the 25%-of-field area limit. |
| Breakout at 640 ms | One spike. |
| Overwhelm at 1,200 ms | The single full-screen bright moment. |
| The storm | Continuous motion, not on/off flashing. |

No saturated red is used; hot pink and magenta only.
