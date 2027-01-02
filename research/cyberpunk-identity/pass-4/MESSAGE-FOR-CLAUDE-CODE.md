Hi! Read this first: `research/cyberpunk-identity/00-CONCLUSION.md` on branch `research/cyberpunk-identity-2027-01-01` (latest head). It's one page, and its section 0 is the latest.

New job: make the new EasyFlix opening animation, your own version. My other chat made a playable concept and its script. Open `research/cyberpunk-identity/prototype/index.html` in a browser and read `research/cyberpunk-identity/round-8/CUE-SHEET.md`. Use them as a reference, not a template. I'll compare your version with theirs and pick one, so please make yours as good as you can. You're better at design and motion than that chat is.

What I want:
- Logo: a CRT monitor on four short, splayed cyberpunk legs (version A), built on the golden-ratio construction, with a telescopic antenna coming out of the side (no joint circle). The antenna has a red light on top with a red glow, and it's always on, even when the TV is off. The play button on the screen is made of light turning into a cyberpunk spectrum.
- The TV starts off. Nothing is lit but the antenna light. The glass flickers at least twice like an old bulb struggling to turn on, and nothing else lights up (no title, no glow, no beam) until it catches.
- Then the screen lights the room, and EASYFLIX is projected from the whole screen, edge to edge, onto the floor in front of it: a soft, wide glow with no lines, vintage, with lots of chromatic aberration.
- The play button bursts out of the TV's glass itself, throwing shards outward. I want natural movement here: the TV kicks back, the antenna whips, and the shards carry their momentum. The title glitches like a broken projector, with prism colours, and only then; never at the start.
- The play's lines are windows: as they fly toward the camera you see the app behind them, as if the app is inside the lines.
- The camera is not dropped into the play button: the play button zooms toward us and past the camera, and its light lines engulf the whole screen. Then the app is there behind them.
- It must be as short as the app's real start: a warm start is ready in about 1.0 to 1.2 s, so the app is usable at about 1.26 s. Never make startup slower.
- Sound is a setting, off by default. The cues: a CRT cold start, a bulb buzz, an electric explosion (no glass-break sound), a swell while the lines pass, and wind during the dive. Don't use the PlayStation 2 sound or anything close to it. Only use CC0 or self-made sounds; the placeholders in `prototype/sound/` are free to use or replace.
- There's also a quick close, a quick Play version, and the same opening in the browser for movie-night room links.

Read next (these three have everything for the current choices):
1. `research/cyberpunk-identity/round-8/CUE-SHEET.md`: the beats, the light rules, the motion and the sound.
2. `research/cyberpunk-identity/round-8/CONSTRUCTION.md` and `logo/r8/construction.json`: the logo's geometry (golden-ratio chain, equilateral play on its centroid, optical spacing). Keep the construction, and refine the detail.
3. `research/cyberpunk-identity/pass-4/CLAUDE-CODE-HANDOFF.md`, its "Start here (version 8)" section. The rest is engineering reference.
My exact words are in `round-8/ROUND-8-REPORT.md`.

Rules:
- Work on a new branch off `main`, e.g. `build/crt-intro`. Never push to `main`, to the research branch, or to other workers' branches. Don't force-push.
- No new NuGet packages.
- Startup never waits on the animation. Skippable, and reduced-motion aware. At most 3 flashes in any second.
- First-run and `--import-handoff` stay exactly as they are. Pressing Play is never delayed.
- Fonts: Tanker, and try Array too (fontshare.com/fonts/array, check that its page says ITF Free Font License). Never commit or ship the font files, only outlines and images.
- Use your design skills (`emil-design-eng`, `apple-design`) for the motion.
- Report back with the branch, commit, a recording with sound and one without, the start time with and without the opening, and each acceptance item as pass/fail/NOT RUN. Don't merge; merging is my call.

Start by opening the concept and reading the conclusion and the handoff's "Start here" section, then tell me your plan in 5 lines before writing code.
