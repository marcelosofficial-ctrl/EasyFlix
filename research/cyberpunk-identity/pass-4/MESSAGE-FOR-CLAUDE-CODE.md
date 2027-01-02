Hi! Read this first: `research/cyberpunk-identity/00-CONCLUSION.md` on branch `research/cyberpunk-identity-2027-01-01` (latest head). It's one page: the final logo, the palette, the three animations and the rules.

New job: build three EasyFlix animations and get the new logo ready.
- OPEN: when the app starts.
- CLOSE: when it exits.
- PLAYER: a quick one when I press Play.
The logo is a CRT monitor on skeletal cyberpunk robot legs, and its play button is made of light turning into a cyberpunk spectrum.

All the research is done. Please don't redo it. After the conclusion, read:
1. `research/cyberpunk-identity/pass-4/CLAUDE-CODE-HANDOFF.md` (version 3): your spec. It covers:
   - the architecture, the three timelines and the leg rig;
   - the screen as the only light;
   - readiness and lifecycle, and the one small shader;
   - the acceptance tests and the logo rollout.
2. `research/cyberpunk-identity/round-3/ROUND-3-REPORT.md` and `round-2/ROUND-2-REPORT.md`: my exact words.
3. `research/cyberpunk-identity/pass-4/IDENTITY-GUIDE.md`: colours, files and rules.
4. The frames your recordings should match, each folder with its `FRAMES.md`: `storyboard-v3/open`, `storyboard-v3/close` and `storyboard-v2/player`.
5. `logo/final-crt-legs/` (`rig.json`, poses, the ICO and the `light/` textures) and `logo/final-crt/brand-geometry.json`.

What I want, in short:
- The monitor starts off, then flickers on. Its light fills the room only while the screen is lit, and goes dark when it flickers off, like a real display.
- It stands, nods and hops with Pixar-lamp energy.
- The play button breaks out of the glass, and the camera zooms into its colour lines the way Netflix zooms into its N.
- A storm of colour and chromatic aberration fills the screen, and the app appears inside it.
- It must be short. The app must be fully loaded when it appears; the animation is a distraction while it loads.

Rules:
- Work on a new branch off `main`, e.g. `build/crt-intro`. Never push to `main`, to the research branch, or to other workers' branches. Don't force-push.
- No new NuGet packages.
- Startup never waits on the animation. Skippable, and reduced-motion aware.
- First-run and `--import-handoff` stay exactly as they are. Pressing Play is never delayed.
- Use your design skills (`emil-design-eng`, `apple-design`) to judge the motion.
- Build, run and record all three on Windows, and compare them with the storyboards.
- Show me the logo once more before swapping the app icon.
- Report back with the branch, commit, recordings, each acceptance item as pass/fail/NOT RUN, and how long after launch the app is usable. Don't merge; merging is my call.

Start by reading the conclusion and the handoff, then tell me your plan in 5 lines before writing code.
