Hi! New job: build three EasyFlix animations and get the new CRT-monitor logo ready.
- OPEN: when the app starts.
- CLOSE: when it exits.
- PLAYER: a quick one when I press Play.

All the research is done. Please don't redo it. Fetch the branch `research/cyberpunk-identity-2027-01-01` (latest head) and read these in order:
1. `research/cyberpunk-identity/pass-4/CLAUDE-CODE-HANDOFF.md` (version 2): your spec. It covers architecture, the three timelines, readiness and lifecycle, the one small shader, acceptance tests and the logo rollout.
2. `research/cyberpunk-identity/round-2/ROUND-2-REPORT.md`: my exact words and how the Netflix N zoom works.
3. `research/cyberpunk-identity/pass-4/IDENTITY-GUIDE.md`: colours, logo files and rules.
4. `research/cyberpunk-identity/storyboard-v2/open`, `close` and `player`: the frames your recordings should match (each folder has a `FRAMES.md`).
5. `research/cyberpunk-identity/logo/final-crt/`: SVGs, the ICO and `brand-geometry.json`.

What I want, in my words: "the tv could start off, than it gets turned on with a flickering screen effect, than the play button shoots out of the tv, breaking the tv and the camera would pan in to zoom into the colour and light rays, overwhelming the entire app screen with colours and rays and crhomatic aberration. the animation shouldnt take long, and the app should be fully loaded while the animation plays out. the animation is there actually as a distraction while the app loads. i do not want users to feel like its too long." I want it like the Netflix logo: it zooms into the logo, and the colours come from within it.

Rules:
- Work on a new branch off `main`, e.g. `build/crt-intro`. Never push to `main`, to the research branch, or to other workers' branches. Don't force-push.
- No new NuGet packages.
- Startup must never wait on the animation, and the app appears only when it is fully loaded.
- Skippable, and reduced-motion aware.
- First-run and `--import-handoff` stay exactly as they are.
- Pressing Play must never be delayed by the player animation.
- Use your design skills (`emil-design-eng`, `apple-design`) to judge the motion.
- Build, run and record all three on Windows, and compare them with the storyboards.
- Show me the logo once more before swapping the app icon.
- Report back with the branch, commit, recordings, each acceptance item as pass/fail/NOT RUN, and how long after launch the app is usable. Don't merge; merging is my call.

Start by reading the handoff, then tell me your plan in 5 lines before writing code.
