# Deep dive: gap analysis and pass plan (2027-01-02)

The owner's brief (Netflix ident deep dive, zoom into the logo, coloured environment, logo redesign, WPF) extends the existing four passes. Nothing earlier is discarded. This folder holds the 8 deliverables; each one names the pass it extends.

## What earlier work already covers

| Area | Where | State before this deep dive |
|---|---|---|
| Netflix ident basics (makers, date, "beams of colored light") | pass-1 `research-cyberpunk.md`, pass-2 `research-intro.md` | Surface only: two sources, no credits, no sequence, no recreations. Duration UNKNOWN. |
| Netflix N symbol (2016, folded ribbon) | pass-1 | One line. |
| Principle "the reveal animates the symbol's own construction" | pass-1 item 7, pass-2 | Stated, never worked through. |
| Other idents (Max, Apple TV, PlayStation) | pass-2 | Adequate. Not repeated. |
| WPF building blocks (Storyboard, ShaderEffect, LottieSharp, SkiaSharp, Vortice, Win2D limits) | pass-3 `research-tools.md` | Adequate for vector/shader. Missing: video playback, codecs, alpha, splash, startup, sprite sheets. |
| Tools (Blender, AE, Cavalry, Rive, Jitter) | pass-3 | Adequate list. Missing: which tool produces the fly-through, skills/MCP check. |
| Logo | pass-1, rounds 2 to 8 | Only one family explored (a CRT TV). No E/play, ribbon, abstract or hybrid directions. |
| Intro timing, flash safety, startup budget | rounds 7 and 8 | Adequate and measured. Kept as constraints. |

## What needs deep work

1. How the Netflix zoom works, shot by shot, and why it reads as "going inside" (new).
2. Real recreations: inspect code, licences, what each gets right and wrong (new).
3. Logo directions A to F with real renders and icon tests, judged on the zoom (new; answers "the TV is plain without its lights").
4. Approach comparison (3D, 2.5D, SVG, shader, video, sprites, hybrid) with a clear pick (partly in pass-3).
5. WPF video, alpha, codecs, splash and startup (new).
6. Moodboard and the final blueprint (new).

## Passes

| Deep-dive pass | Extends | Files |
|---|---|---|
| A (this one) | pass-1 and pass-2 research | `NETFLIX_IDENT_DEEP_DIVE.md`, `NETFLIX_ANIMATION_TECHNICAL_BREAKDOWN.md`, `RECREATIONS_AND_SOURCE_CODE.md`; plus the quick fixes in the prototype |
| B | pass-1 identity | `EASYFLIX_LOGO_REDIRECTION.md`, `EASYFLIX_LOGO_CONCEPTS.md` (real renders, icon tests), `VISUAL_REFERENCES_AND_MOODBOARD.md` |
| C | pass-3 tools | `WPF_ANIMATION_IMPLEMENTATION_RESEARCH.md` (approach comparison, video/alpha/codecs, splash, tools, skills, MCP) |
| D | pass-4 handoff | `FINAL_EASYFLIX_ANIMATION_BLUEPRINT.md`, an updated prototype of the chosen zoom, the handoff and build message |

Each pass ends with a commit, a short report and a stop until the owner says continue. Claude Code does not start the production animation.
