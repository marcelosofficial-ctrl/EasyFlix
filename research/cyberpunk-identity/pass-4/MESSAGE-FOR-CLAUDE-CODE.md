Hi! Read this first: `research/cyberpunk-identity/00-CONCLUSION.md` on branch `research/cyberpunk-identity-2027-01-01` (latest head). It's one page, and its section 0 is the latest.

New job: make the new EasyFlix opening animation, your own version. My other chat made a playable concept and its script. Open `research/cyberpunk-identity/prototype/index.html` in a browser and read `research/cyberpunk-identity/round-7/CUE-SHEET.md`. Use them as a reference, not a template. I'll compare your version with theirs and pick one, so please make yours as good as you can. You're better at design and motion than that chat is.

What I want:
- Logo: a CRT monitor on four short, splayed cyberpunk legs (version A), with a telescopic antenna coming out of the side. The antenna has a red light on top with a red glow, and it's always on, even when the TV is off. The play button on the screen is made of light turning into a cyberpunk spectrum.
- The TV starts off. Nothing is lit but the antenna light. The glass flickers like an old bulb struggling to turn on, and nothing else lights up until it catches.
- Then the screen lights the room, and EASYFLIX is projected from the whole screen, edge to edge, onto the floor in front of it: a soft, wide glow with no lines, vintage, with lots of chromatic aberration.
- The play button explodes out of the TV. I want natural movement here: the TV kicks back, the antenna whips, and shards fly. The title glitches like a broken projector, with prism colours.
- The camera dives into the colour lines like the Netflix N, and the app appears inside the storm.
- It must be as short as the app's real start: a warm start is ready in about 1.0 to 1.2 s, so the app appears at about 1.2 s. Never make startup slower.
- Sound is a setting, off by default. The cues: a CRT cold start, a bulb buzz, a glass break with an electric explosion, a swell while the lines pass, and wind during the dive. Don't use the PlayStation 2 sound or anything close to it. Only use CC0 or self-made sounds; the placeholders in `prototype/sound/` are free to use or replace.
- There's also a quick close, a quick Play version, and the same opening in the browser for movie-night room links.

Read next:
1. `research/cyberpunk-identity/pass-4/CLAUDE-CODE-HANDOFF.md`, its "Start here (version 7)" section first. The rest is engineering reference: readiness, flashes, the web rules, the projection maths and the tests.
2. `research/cyberpunk-identity/round-7/ROUND-7-REPORT.md`: my exact words and the startup measurements.

Rules:
- Work on a new branch off `main`, e.g. `build/crt-intro`. Never push to `main`, to the research branch, or to other workers' branches. Don't force-push.
- No new NuGet packages.
- Startup never waits on the animation. Skippable, and reduced-motion aware. At most 3 flashes in any second.
- First-run and `--import-handoff` stay exactly as they are. Pressing Play is never delayed.
- Fonts: Tanker, and try Array too (fontshare.com/fonts/array, check that its page says ITF Free Font License). Never commit or ship the font files, only outlines and images.
- Use your design skills (`emil-design-eng`, `apple-design`) for the motion.
- Report back with the branch, commit, a recording with sound and one without, the start time with and without the opening, and each acceptance item as pass/fail/NOT RUN. Don't merge; merging is my call.

Start by opening the concept and reading the conclusion and the handoff's "Start here" section, then tell me your plan in 5 lines before writing code.
