# EasyFlix cyberpunk identity and intro: research

**Start with [`00-CONCLUSION.md`](00-CONCLUSION.md): the final logo, palette, the three animations, the key rules and what to read next. The full study is listed below it.**

This is a four-pass research project for a new EasyFlix logo and startup intro. It is research only: nothing here is app code, and no existing app file, asset or doc is changed on this branch.

| Pass | Topic | Status |
|---|---|---|
| 1 | Cyberpunk research and the E Monogram logo | Done (`pass-1/`), now a kept alternative |
| 1b | The owner's direction: a retro TV firing chromatic play-rays | **Done** (`pass-1b/`). T2 "Broadcast" is the logo, T3 "Breakout" the key frame |
| 2 | Intro animation research and the "Broadcast Punch" storyboard | **Done** (`pass-2/`, `storyboard/`) |
| 3 | Tools, skills, plugins and the AI logo sites | **Done** (`pass-3/`) |
| 4 | Identity guide and Claude Code handoff | **Done** (`pass-4/`). Updated for round 2 |
| Round 3 | Robot legs with a skeletal rig; the screen as the only light (room glow only while the glass is lit) | Done; legs set aside in round 4 (`round-3/`, `storyboard-v3/`, `logo/final-crt-legs/`) |
| Round 4 | Short, pointed crab legs; the opening in the browser for movie-night room links | Done; legs scrapped in round 5 (`round-4/`, `storyboard-v4/`, `logo/final-crt-crab/`, `web/`) |
| Round 5 | A cyberpunk CRT stand; EASYFLIX in Tanker projected out of the screen onto the floor; old-bulb flicker | **Done** (`round-5/`, `storyboard-v5/`, `logo/final-crt-stand/`, `web/`) |
| Round 6 | Last concept round: version A with short splayed legs and version B with the stand, a side antenna, the beam from the whole glass, the broken-projector breakout; final design and motion handed to Claude Code | **Done** (`round-6/`, `storyboard-v6/`, `logo/r6/`) |
| Round 7 | Version A picked; red antenna light; soft beam with no lines; no light while off or flickering; length fitted to the measured start (1.3 s); optional sound; a playable concept and its script | **Done** (`round-7/`, `prototype/`) |
| Round 8 | Fixes (early glitch, joint circle, dark while off or flickering, two flickers); the logo rebuilt on a golden-ratio construction; the play bursts out of the glass and its lines become windows onto the app; a self-contained script for Claude Code | **Done** (`round-8/`, `logo/r8/`, `prototype/`) |
| Round 2 | The owner's changes: a CRT monitor, a prism play, Netflix-style zoom; OPEN, CLOSE and PLAYER versions | **Done** (`round-2/`, `storyboard-v2/`, `logo/final-crt/`) |

After Pass 1, the owner said "continue onwards, be faster", so Passes 1b–4 ran back to back. The animation is built by the owner's EasyFlix Claude Code chat from `pass-4/CLAUDE-CODE-HANDOFF.md`, not here. `pass-4/MESSAGE-FOR-CLAUDE-CODE.md` is the paste-ready message for that chat.

## Layout
- `pass-4/CLAUDE-CODE-HANDOFF.md`: **start here to build.** `pass-4/IDENTITY-GUIDE.md`: the brand rules.
- `pass-1/PASS-1-REPORT.md`, `pass-1b/`, `pass-2/`, `pass-3/`: each pass's report plus its sourced research.
- `storyboard-v2/open|close|player/`: current key frames for the three versions. `storyboard/` holds the superseded TV version.
- `logo/final-crt/`: **the current logo** (CRT monitor and prism play), with SVGs, PNGs, `EasyFlix-CRT.ico`, lockups and `brand-geometry.json`.
- `logo/final-tv/`: the earlier TV logo, with SVGs, PNGs, `EasyFlix-TV.ico`, lockups and `brand-geometry.json`. `logo/T1–T3`: the three TV directions.
- `pass-1/research-cyberpunk.md`: sourced research with VERIFIED / INFERRED / UNKNOWN tags.
- `SOURCES.md`: every link used, by pass.
- `logo/final/`: the Pass 1 E Monogram (kept for comparison), with SVG masters, PNGs, `EasyFlix-E.ico`, lockups, the size sheet and the construction sheet.
- `logo/A-…` to `logo/G-…`: all seven concepts, each with its mark, tile, wordmark, hero and size sheet.
- `logo/current-audit/`: today's icon at every size inside the ICO.
- `comparison/index.html`: the comparison page. Open it in a browser.
- `tools/`: `make_logos.py` and `make_final.py` rebuild every logo file (`pip install cairosvg fonttools pillow`).
- `fonts/`: Geist (SIL OFL 1.1) and its licence, used to outline the wordmark.

## Resume notes
- Base: `main` at `a567b94`. Related branches: `research/easyflix-premium-startup-ident-2027-01-01` (`a6b7d5e`, the startup-ident packet) and `design/polish-2026-12-29`. Also DevRelay-Missions `prep/easyflix-boot-animation` (prototypes v1–v3).
- One writer per branch. Don't force-push. Other work on `build/movie-night-2027-01-01` is someone else's.
| Deep dive A | `deep-dive/` | Netflix ident facts, how its zoom works, recreations inspected; glass-break sound removed; the play now zooms past the camera. Passes B to D follow. |
| Round 9 (final) | `round-9/` | TV static instead of the pew; the dive flies through the play's own strands with the app inside and behind them (tested: no black centre, no fade); hand-off: design and animation now belong to the Claude Code chat. |
