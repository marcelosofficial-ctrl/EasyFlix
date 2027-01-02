Hi! Read this first: `research/cyberpunk-identity/00-CONCLUSION.md` on branch `research/cyberpunk-identity-2027-01-01` (latest head). It's one page, and its section 0 is the latest.

New job: you now own the EasyFlix logo design and the opening animation. My other chat did the research and made a playable concept, a script and a logo construction. It has finished, so the design work from here is yours: make your own logo and your own animation. Use what it made as a reference and a starting point. Improve it; don't trace it. I'll compare yours with the concept and pick.

If you're asking me interview questions, check the conclusion and the files below first. Only ask me what they don't answer.

What I want:
- **The logo needs to be more interesting.** The current CRT TV on four short splayed legs is plain and boring without its lights and effects. Explore the directions in the conclusion (futuristic CRT, TV as a portal, E + play + screen, ribbon, abstract, hybrid) and show me real options: icon, wordmark, dark and light, a 16 px test. Judge them on whether they work as a Windows app icon, not on big renders.
- **The mark must be made of lines** (scanlines, stripes), because the opening flies into those lines. That's how the Netflix ident works: its N's strokes are made of the coloured lines. Use that idea in our own way, and don't copy Netflix's ribbons, red or sound.
- **Keep (they're my choices):**
  - the red antenna light, always on;
  - dark while the TV is off, with nothing else lit;
  - at least two flickers of the glass only;
  - TV static as it catches (not a "pew");
  - EASYFLIX projected onto the floor from the whole screen, a soft glow with no lines, with chromatic aberration;
  - the play bursting out of the glass with shards and natural movement;
  - the title glitching only at the explosion.
- **The dive:** it must feel like literally going into the play button. Its lines come from inside it, separate in depth and rush past the camera. The app must be inside and behind the lines the whole time: never a black middle, and never a fade to the app. The lines open up until the app is fully there.
- It must be as short as the app's real start: usable at about 1.26 s on a warm start. Never make startup slower.
- Sound is a setting, off by default. No glass-break sound, and nothing like the PlayStation 2 sound. Only CC0 or self-made sounds; the ones in `prototype/sound/` are free to use or replace.
- There's also a quick close, a quick Play version, and the same opening in the browser for movie-night room links.

Reference (everything the concept chose and why):
1. `research/cyberpunk-identity/prototype/index.html`: play it in a browser. Also `round-9/CUE-SHEET.md` and the frames in `round-9/frames/`.
2. `research/cyberpunk-identity/round-8/CONSTRUCTION.md` and `logo/r8/construction.json`: the current logo's geometry (golden-ratio chain, equilateral play on its centroid, optical spacing). If you keep the TV, keep a construction like this. If you make a new mark, give it one too.
3. `research/cyberpunk-identity/deep-dive/`: how the Netflix zoom works, recreations with licences, and the plan for the design passes that are now yours.
4. `research/cyberpunk-identity/pass-4/CLAUDE-CODE-HANDOFF.md`, its "Start here (version 9, final)" section. The rest is engineering reference.
5. The scripts in `research/cyberpunk-identity/tools/` (Python) made every image, sound and test. Reuse them if they help.
My exact words are in `round-9/ROUND-9-REPORT.md` and `round-8/ROUND-8-REPORT.md`.

Rules:
- Work on a new branch off `main`, e.g. `build/crt-intro`. Never push to `main`, to the research branch, or to other workers' branches. Don't force-push.
- No new NuGet packages without asking me.
- Startup never waits on the animation. Skippable, and reduced-motion aware. At most 3 flashes in any second.
- First-run and `--import-handoff` stay exactly as they are. Pressing Play is never delayed.
- Fonts: Tanker, and try Array too (fontshare.com/fonts/array, check that its page says ITF Free Font License). Never commit or ship the font files, only outlines and images.
- Use your design skills (`emil-design-eng`, `apple-design`) for the motion.
- Report back with:
  - the logo options, and your pick with its reasons;
  - the branch and commit;
  - a recording with sound and one without;
  - the start time with and without the opening;
  - each acceptance item as pass, fail or NOT RUN.
- Don't merge; merging is my call.

Start with the logo: show me 3 to 5 options with a 16 px test. Then tell me your plan for the animation in 5 lines before writing code.
