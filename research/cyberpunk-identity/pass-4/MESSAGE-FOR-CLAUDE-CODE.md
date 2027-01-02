Hi! Read this first: `research/cyberpunk-identity/00-CONCLUSION.md` on branch `research/cyberpunk-identity-2027-01-01` (latest head). It's one page, and its section 0 is the latest.

New job: the new EasyFlix logo and its animations. You own the final design and all the motion. What's in the research folder are concept mockups and my direction, not finished art. Please make it better than them; don't just trace them.

The idea:
- A CRT monitor whose play button is made of light turning into a cyberpunk spectrum.
- Two versions, so I can choose once I see them move:
  - A: four short, splayed, tapered cyberpunk legs;
  - B: the stand.
  - Both have a telescopic antenna coming out of the side, leaning in over the top.
- The light flickers on like an old bulb struggling to catch. The screen is the only light: the room, the beam and the title only glow while the glass is lit.
- The glass projects EASYFLIX onto the floor in front of it. The beam comes from the whole screen, edge to edge, and it's angular and hard-edged. The title is vintage, with lots of chromatic aberration.
- Then the play button explodes out of the TV. I want lots of natural movement: the TV kicks back, the antenna whips, and shards fly. The title glitches like a broken projector, with prism colours. Then the camera dives into the colour lines like the Netflix N, and the app appears inside the storm.
- The opening is short, and the app must be fully loaded when it appears: the animation is a distraction while it loads. There's also a quick close, a quick Play version, and the same opening in the browser for movie-night room links.

Read next:
1. `research/cyberpunk-identity/pass-4/CLAUDE-CODE-HANDOFF.md`, its "Start here (version 6)" section first. The rest is engineering reference: readiness, flashes, the web rules, the projection maths and the tests.
2. `research/cyberpunk-identity/round-6/ROUND-6-REPORT.md`: my exact words.
3. The mockups: `logo/r6/` (both heroes and `projection-r6.json`), `storyboard-v6/A` and `B`, and `storyboard-v5` for the rest of the opening.

Rules:
- Work on a new branch off `main`, e.g. `build/crt-intro`. Never push to `main`, to the research branch, or to other workers' branches. Don't force-push.
- No new NuGet packages.
- Startup never waits on the animation. Skippable, and reduced-motion aware. At most 3 flashes in any second.
- First-run and `--import-handoff` stay exactly as they are. Pressing Play is never delayed.
- Fonts: try the title in Tanker and in Array (fontshare.com/fonts/array). Check that Array's page says ITF Free Font License. Never commit or ship the font files, only outlines and images.
- Use your design skills (`emil-design-eng`, `apple-design`) for the motion.
- Show me short recordings of both versions before you swap the app icon.
- Report back with the branch, commit, recordings, each acceptance item as pass/fail/NOT RUN, and how long after launch the app is usable. Don't merge; merging is my call.

Start by reading the conclusion and the handoff's "Start here" section, then tell me your plan in 5 lines before writing code.
