# Pass 1: Cyberpunk research and the new EasyFlix logo

Date: 2027-01-01. Branch `research/cyberpunk-identity-2027-01-01`, folder `research/cyberpunk-identity/`.
This is research only: no app code, app assets or existing docs were changed.

Tags: **VERIFIED**, **INFERRED**, **UNKNOWN** and **NOT RUN**, as defined in `research-cyberpunk.md`. That file holds the sourced research (6 sections, about 60 links). This report gives the conclusions and the logo work.

## 1. Summary

- **New mark: G, the E Monogram.** It is a machined capital E whose middle arm is a cyan play arrow. It comes with a Geist-based wordmark in which the i's dot is a round cyan light. Six other directions are kept for comparison. INFERRED (design judgement).
- The current brand is inconsistent. The app icon (`src/EasyFlix.App/Assets/EasyFlix.ico`) is a white film reel on lime-edged stacked plates. The startup overlay (`BrowseWindow.xaml`, `StartupOverlay`) shows a different mark: a violet-bordered play tile with a cyan dot. Lime is not in the palette in `docs/DESIGN_DNA.md`. This mismatch is most of why the logo feels "sloppy". VERIFIED (files read on main `a567b94`).
- The research points one way: premium futurism is **restraint**. That means one light source, one owned colour, hard geometry, and effects only in motion. It is not neon on everything. VERIFIED quotes from Deakins, GMUNK, Kosinski, Ash Thorp and CD Projekt RED are in `research-cyberpunk.md` §1, §3.

## 2. The most important discoveries

| # | Finding | Tag | What it changed in the logo |
|---|---|---|---|
| 1 | CD Projekt RED's own style system for Cyberpunk 2077 calls round, bright shapes **Kitsch** ("cheap pop"). It calls the megacorp style **Neomilitarism**: "very minimalistic, very rich, and very sleek". | VERIFIED §3 | Hard cuts and tight corners. No pill shapes. |
| 2 | CDPR chose yellow *because* the genre already owns red and blue. One colour is remembered, the way Coca-Cola's red is. | VERIFIED §3 | White and cyan carry the mark. Violet becomes ambient light only. The violet-to-cyan gradient is banned. |
| 3 | Netflix separates a one-letter **symbol** (the N icon, 2016) from an unchanged **wordmark**, and its 2019 ident animates *how the symbol is built*. | VERIFIED §5 | A letter symbol (E) and a separate wordmark. Pass 2 will animate the E's construction. |
| 4 | A bare play triangle is generic. Plex owns its chevron only through fixed proportions. | VERIFIED + INFERRED §5 | Concepts A, C, D, E and F are triangle variants, and all lost to a letter. |
| 5 | Tron: Legacy's light cycle started as "just a light line on a dark background". Kosinski kept the titles simple so they "wouldn't date easily". | VERIFIED §3 | The mark is flat, with no gloss, bevel or outline glow. The light line is saved for the intro. |
| 6 | Windows icon guidance: few shapes and corners, subtle gradients, at least half the icon at 3:1 contrast on light *and* dark, and a 2 px corner radius at 48 px. | VERIFIED §5 | Opaque near-black tile with a 7.5% radius. Bolder per-size drawings at 16–40 px. Checked on #202020 and #F3F3F3. |
| 7 | Chromatic aberration is physically an edge effect, where light meets dark. Unity's default intensity is 0. | VERIFIED §6 | No colour split in the still logo or icon. It becomes a motion-only lens event in Pass 2. |
| 8 | Cute that reads *childlike* became a liability even inside Edgerunners. Apple's spring numbers: bounce 0 is smooth, 0.15 is brisk, 0.3 is noticeably bouncy, and values above 0.4 should be used with caution. | VERIFIED §3, §4 | Cute comes from **one** round cyan dot (the i) and, in Pass 2, **one** spring beat on the arrow. No eyes or mascot. |

## 3. How the logo was developed

Tools actually used: a research subagent (WebSearch/WebFetch), and Python with `cairosvg`, `fontTools` and Pillow for real SVG and PNG output. The script is `tools/make_logos.py` (concepts) and `tools/make_final.py` (final asset set). Both are deterministic, so re-running them rebuilds every file. The wordmark glyphs are outlined from **Geist** (Vercel; SIL OFL 1.1; licence in `fonts/OFL.txt`; font from google/fonts).
- **Image-generation tools: NOT RUN.** None are available in this environment. Pass 3 evaluates them.
- Skills applied as principles: taste-skill (avoid the generic AI look), apple-design (craft, restraint), emil-design-eng (motion rules, for Pass 2).

Process:
1. Audit the current icon and overlay. The files are in `logo/current-audit/`.
2. Draw 5 directions (A–E), each as a mark, a tile icon, a hero lockup and a 16–256 px size sheet on Windows dark and light.
3. Critique them. The first round's tile had a violet neon *outline*, which is a cliché from the research list, so I swapped it for a single top light line. Marks were enlarged to 80% of the tile. The blunted tips were removed.
4. Add a hybrid (F) and a letter-based direction (G) after seeing that all triangles looked alike.
5. Refine G: per-size drawings, a construction grid and lockups.

| Concept | Idea | Verdict |
|---|---|---|
| **G · E Monogram** | A machined E; its middle arm is a cyan play arrow. | **Pick.** Clearest at 16 px and reads as a letter first, so it is ownable. The arrow inside the E says "your library, playing". |
| A · Prism Seam | A play triangle split by a slanted cyan and violet seam. | Runner-up. It has the best link to chromatic aberration, but the silhouette is still a generic triangle. |
| F · Prism Blade | A + D hybrid. | Sleeker than A, but the pentagon reads as a "next" sign. |
| C · Blink | The triangle gets one cyan eye. | Cutest. It leans mascot and is easy to imitate. |
| D · Chamfer | A triangle with cut back corners and a cyan facet. | Reads as a house or road sign when small. |
| E · Light Trail | A triangle with a violet trail. | Weak as a still. **The trail idea moves to the intro.** |
| B · E-Stack | Bars on a spine: E + shelf + arrow. | The idea led to G. The drawing reads as a fork or plug. |

## 4. The chosen logo: specification

Files are in `logo/final/`. They are SVG masters plus PNG renders, a multi-size ICO and a construction sheet.

**Mark geometry** (100-unit grid, `construction.png`):
- The E spans x 22–78 and y 20–80. Spine 15, arms 13.
- The outer back corners are chamfered 3.5.
- The arm ends are cut at 90° to the arrow's edges (60° from horizontal).
- The play arrow is **equilateral** (edges at ±30°), half-height 12.5, optically centred in the opening.

So the whole mark comes from one equilateral geometry. VERIFIED by construction in code.

**Per-size drawings:**
- 16–24 px: arms 17, spine 19, no chamfers, fills the tile.
- 32–40 px: arms 15, spine 17.
- 48 px and up: the master.

Checked by eye at 8× zoom on #202020 and #F3F3F3. **Not yet seen on a real Windows desktop: NOT RUN.** DESIGN_DNA says to judge the icon on a real desktop.

**Tile:**
- Opaque vertical gradient, #10111C to #07080D, with a 7.5% corner radius.
- One violet light line on the top edge, fading at both ends, for 48 px and up only.

**Colour:**

| Role | HEX | Note |
|---|---|---|
| Set / background | `#05060A` | Unchanged from DESIGN_DNA. |
| Mark | `#F8FAFF` | The E; primary text. |
| Accent | `#35D3FF` | The arrow and the i dot, under 10% of any composition. |
| Room light | `#7B6CFF` | Glow behind the mark; never a fill in the mark. |
| Accent on light backgrounds | `#4B3FD6` | Cyan fails contrast on white. |
| Motion only | `#FF4FD8` | Chromatic-aberration fringe partner. Never in a still. |

**Wordmark:** "EasyFlix", with capital E and F.
- Geist at weight 620, tracking −1.8%.
- The i uses a dotless glyph plus a **round cyan dot**. It is the one soft shape in the system.

**Lockups:**
- Horizontal (mark height ≈ 1.45× cap height).
- Stacked (the splash screen).
- Mark alone (icon, favicon).
- Tagline "Your library, local first." in the muted text colour #8E9AAD.

**Don'ts** (INFERRED, from the cliché list in the research):
- No outline-only or neon-stroke version.
- No gradient fills.
- No colour split, scanlines or glitch in stills.
- Don't rotate or reflect the arrow.
- Don't put cyan on white.
- Don't put violet inside the mark.

## 5. What carries into Pass 2 (the intro)

Ideas only; Pass 2 will research and decide.
- The reveal should build the E (Netflix principle). Candidates: a light line tracing the spine and arms (Tron), the trail from concept E leading the arrow in (Akira), and a prism or colour split on the edges that settles to zero (concept A's idea, now motion-only).
- There is exactly one cute beat: the arrow's spring settle, with bounce around 0.15–0.25, or the i dot lighting last.
- It must respect the packet on `research/easyflix-premium-startup-ident-2027-01-01` (`a6b7d5e`): brand visible on frame one, no minimum splash, hand off at readiness, and reduced motion is static. Pass 2 will weigh "expensive-feeling" against those limits rather than accept either blindly.
- Earlier prototypes v1–v3 (DevRelay-Missions `prep/easyflix-boot-animation`) are references. The owner rated them "so so".

## 6. Open questions

1. Is the owner happy with G, or should A (Prism Seam) or C (Blink) come back? Nothing rolls out before his pick.
2. Should the wordmark stay "EasyFlix" (capitals) or go lowercase for a softer tone? Not explored yet.
3. Trademark: similar E-and-play marks were not searched. **UNKNOWN.** Worth a search before public use.
4. Real desktop check of `EasyFlix-E.ico` at 100%, 125% and 150% scaling. **NOT RUN.**
5. The rollout covers the app icon, overlay, installer, README screenshots and the portfolio's `public/shots/easyflix-icon.webp`. It belongs in the Pass 4 handoff. Nothing is replaced now.
6. Geist is not installed on Windows by default. For the live wordmark, either ship the outlined SVG/XAML path (recommended) or bundle the font (OFL allows it). Pass 4 will decide.

## 7. Next: Pass 2

Pass 2 researches exceptional intro animations, built around the E Monogram. It will cover:
- premium app launches, cinematic logo reveals (Netflix/Imaginary Forces, studio idents), game launchers and tech brand reveals;
- light lines, trails, holography and tasteful chromatic aberration;
- timing, rhythm and sound;
- the balance between spectacle and a Windows app that must not delay startup.

It ends with several sequence concepts for the owner to compare.
