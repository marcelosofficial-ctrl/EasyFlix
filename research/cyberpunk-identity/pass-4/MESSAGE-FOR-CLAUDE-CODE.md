Hi! New job: build the EasyFlix startup intro ("Broadcast Punch") and get the new TV logo ready.

All the research is done. Please don't redo it. Fetch the branch `research/cyberpunk-identity-2027-01-01` (latest head) and read these in order:
1. `research/cyberpunk-identity/pass-4/CLAUDE-CODE-HANDOFF.md`: your spec. It covers architecture, timeline, lifecycle, acceptance tests and the logo rollout.
2. `research/cyberpunk-identity/pass-4/IDENTITY-GUIDE.md`: colours, logo files and rules.
3. `research/cyberpunk-identity/storyboard/`: 9 frames your recording should match (see `FRAMES.md`).
4. `research/cyberpunk-identity/logo/final-tv/`: SVGs, the ICO and `brand-geometry.json`.

What I want, in my words: "the logo could be a retro tv emitting a chromatic aberration group of rays, groupped in a play button shape, than the animation would be that playbutton being shot out from the retro tv and the rays behind the play button being zoomed into, going into the chromatic abeerration rays, spreading to the entire screen, and the app would appear behind those rays while the rays are being shot out … its like the app is inside those rays and will popup through the rays." I want much more chromatic aberration and glitch than usual, plus molten metal and liquid-glass materials.

Rules:
- Work on a new branch off `main`, e.g. `build/broadcast-intro`. Never push to `main`, to the research branch, or to other workers' branches. Don't force-push.
- XAML and C# only at first, with no new NuGet packages. The intro must never delay startup. It must be skippable and reduced-motion aware. First-run and `--import-handoff` must stay exactly as they are.
- Use your design skills (`emil-design-eng`, `apple-design`) to judge the motion.
- Build it, run it, record it on Windows, and compare your frames with the storyboard.
- Swap the app icon only after I've said yes to the TV logo (handoff section 7).
- Report back with the branch, commit, a recording, a storyboard-vs-recording comparison, each acceptance item as pass/fail/NOT RUN, and how long after "ready" the app becomes usable. Don't merge; merging is my call.

Start by reading the handoff, then tell me your plan in 5 lines before writing code.
