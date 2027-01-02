Hi! Read this first: `research/cyberpunk-identity/00-CONCLUSION.md` on branch `research/cyberpunk-identity-2027-01-01` (latest head). It's one page: the final logo, the palette, the three animations and the rules.

New job: build three EasyFlix animations and get the new logo ready.
- OPEN: when the app starts.
- CLOSE: when it exits.
- PLAYER: a quick one when I press Play.
- WEB OPEN: the same opening in the browser, for friends who open a movie-night room link. Build it with the web player's first screen, after the watch-together plan's first milestone.
The logo is a CRT monitor on a cyberpunk stand that projects its own name, EASYFLIX, onto the floor in front of it, and its play button is made of light turning into a cyberpunk spectrum.

All the research is done. Please don't redo it. After the conclusion, read:
1. `research/cyberpunk-identity/pass-4/CLAUDE-CODE-HANDOFF.md` (version 5): your spec. It covers:
   - the architecture, the three timelines and the leg rig;
   - the stand, the screen as the only light, the web version (2c) and the projected title (2d);
   - readiness and lifecycle, and the one small shader;
   - the acceptance tests and the logo rollout.
2. `research/cyberpunk-identity/round-5/ROUND-5-REPORT.md` and the `round-2/` report: my exact words. Round 5 scraps the legs.
3. `research/cyberpunk-identity/pass-4/IDENTITY-GUIDE.md`: colours, files and rules.
4. The frames your recordings should match, each folder with its `FRAMES.md`: `storyboard-v5/open`, `storyboard-v5/close`, `storyboard-v5/browser` and `storyboard-v2/player`.
5. `logo/final-crt-stand/` (`stand.json`, the ICO, `light/`, and `title/projection.json` with the cone, the floor and a ready homography and CSS `matrix3d`), and `web/`.

What I want, in short:
- The monitor starts off, then the light flickers on like an old bulb struggling to catch. Its light fills the room only while the screen is lit, and goes dark when it flickers off, like a real display.
- The glass projects EASYFLIX (in Tanker) down onto the floor in front of it as a cone of light: spectrum colours, lots of chromatic aberration, vintage. Title, glow and screen light stay in sync. The monitor holds still while the title is up, so the text stays readable.
- No legs. The stand stays put; only the housing shudders a little in the flicker and recoils at the breakout.
- The play button breaks out of the glass, and the camera zooms into its colour lines the way Netflix zooms into its N.
- A storm of colour and chromatic aberration fills the screen, and the app appears inside it.
- It must be short. The app must be fully loaded when it appears; the animation is a distraction while it loads.

Rules:
- Work on a new branch off `main`, e.g. `build/crt-intro`. Never push to `main`, to the research branch, or to other workers' branches. Don't force-push.
- No new NuGet packages.
- Tanker's licence allows the logo but not sharing the font: never commit or ship the `.otf`/`.woff` files. Use `wordmark-tanker.svg` and the images.
- Startup never waits on the animation. Skippable, and reduced-motion aware.
- First-run and `--import-handoff` stay exactly as they are. Pressing Play is never delayed.
- Use your design skills (`emil-design-eng`, `apple-design`) to judge the motion.
- Build, run and record all three on Windows, and compare them with the storyboards. Record the web one in Chrome and Safari once the web player exists.
- Show me the logo once more before swapping the app icon.
- Report back with the branch, commit, recordings, each acceptance item as pass/fail/NOT RUN, and how long after launch the app is usable. Don't merge; merging is my call.

Start by reading the conclusion and the handoff, then tell me your plan in 5 lines before writing code.
