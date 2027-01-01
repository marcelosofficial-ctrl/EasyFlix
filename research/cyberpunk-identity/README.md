# EasyFlix cyberpunk identity and intro: research

This is a four-pass research project for a new EasyFlix logo and startup intro. It is research only: nothing here is app code, and no existing app file, asset or doc is changed on this branch.

| Pass | Topic | Status |
|---|---|---|
| 1 | Cyberpunk research and the new logo | **Done** (`pass-1/`) |
| 2 | Intro animation research and concepts | Waiting for the owner's "continue" |
| 3 | Tools, skills, plugins and workflows | Not started |
| 4 | Final direction and Claude Code handoff | Not started |

The owner's rule: one pass per exchange, and each pass starts only when he says continue. Claude Code builds nothing until Pass 4's handoff exists.

## Layout
- `pass-1/PASS-1-REPORT.md`: conclusions, the chosen logo spec and open questions. **Start here.**
- `pass-1/research-cyberpunk.md`: sourced research with VERIFIED / INFERRED / UNKNOWN tags.
- `SOURCES.md`: every link used, by pass.
- `logo/final/`: the chosen E Monogram, with SVG masters, PNGs, `EasyFlix-E.ico`, lockups, the size sheet and the construction sheet.
- `logo/A-…` to `logo/G-…`: all seven concepts, each with its mark, tile, wordmark, hero and size sheet.
- `logo/current-audit/`: today's icon at every size inside the ICO.
- `comparison/index.html`: the comparison page. Open it in a browser.
- `tools/`: `make_logos.py` and `make_final.py` rebuild every logo file (`pip install cairosvg fonttools pillow`).
- `fonts/`: Geist (SIL OFL 1.1) and its licence, used to outline the wordmark.

## Resume notes
- Base: `main` at `a567b94`. Related branches: `research/easyflix-premium-startup-ident-2027-01-01` (`a6b7d5e`, the startup-ident packet) and `design/polish-2026-12-29`. Also DevRelay-Missions `prep/easyflix-boot-animation` (prototypes v1–v3).
- One writer per branch. Don't force-push. Other work on `build/movie-night-2027-01-01` is someone else's.
