# Claude Code handoff: EasyFlix OPEN, CLOSE and PLAYER animations, plus the CRT logo

**Version 5** (round 5, 2027-01-02): the legs are scrapped for a cyberpunk CRT stand (section 2b), the EasyFlix title is projected out of the screen onto the floor in the Tanker typeface (section 2d), and the light flickers like an old bulb. The web version for movie-night room links is in section 2c. Earlier versions are in git history. Read `../00-CONCLUSION.md` first.
## Start here (version 9, final): design and animation are yours now

This research chat has finished. You own the logo design and the animation from here. Use our scripts, cue sheet, construction and prototype as reference, then make your own: improve, don't trace. The design passes this chat did not do (logo directions with real renders and icon tests, a moodboard, the approach comparison, WPF video/alpha/startup research, the final blueprint) are yours.

1. Read `../00-CONCLUSION.md` section 0 (round 9, the deep-dive finding, the logo directions A to F).
2. Play `../prototype/index.html`; read `../round-9/CUE-SHEET.md` and look at `../round-9/frames/`.
3. The rule to keep: **the mark is made of lines**, so the dive can split it into its own strands and the app shows inside and behind them. No black centre, no fade to the app.
4. Keep the light rules, the two flickers, the breakout, the timing budget and the flash limit. Change the rest if yours is better, and say why.
5. Research behind it: `../deep-dive/` (Netflix ident facts, how its zoom works, recreations with licences).
6. Sound: TV static when the set catches; no "pew", no glass break, nothing like the PlayStation sound.

## Version 8 notes (still hold where version 9 doesn't change them)

**Where this section and the rest of the file disagree, this section wins.** Everything you need for the current choices is in three files: `research/cyberpunk-identity/round-8/CUE-SHEET.md` (the beats, the light rules, the motion and the sound), `round-8/CONSTRUCTION.md` (the geometry), and `logo/r8/construction.json` (the numbers). The playable concept is `prototype/index.html`. Build your own version from these; the owner compares it with ours.
- **Logo:** version A on the construction. Keep the phi chain, the equilateral play on the centroid, the stroke unit and corner rule, the 42.5 degree antenna with its always-on red light (no joint circle), and the optical spacing of the title. Refine curves and detail freely on top of it.
- **Light rules** (port `prototype/test-dark.mjs` into your timeline tests):
  - nothing but the antenna light is lit before the TV catches, during both flickers, and after the breakout;
  - the flickers light the glass only;
  - the title glitch happens only at the breakout.
- **Two clear flickers** before the breakout.
- **Breakout:** the play bursts out of the glass itself, throwing shards outward, with natural secondary motion (the TV's kick, the antenna's whip, the shards' momentum).
- **The window:** the play's 7 bars are a mask (an `OpacityMask` from `construction.json` → `bars`, scaled about the centroid). Through them, show the storm while loading and the app when ready, as if the app is inside the lines. Then close the gaps.
- **Timing:** usable at about 1.26 s on a warm start. Hold inside the lines only while still loading. Never make startup slower: measure with and without the opening.
- **Sound:** a setting, off by default, with the cues in the cue sheet. CC0 or self-made sounds only, and never the PlayStation 2 sound.

## Version 7 notes (still hold where version 8 doesn't change them)

**Where this section and the rest of the file disagree, this section wins.**
- **Make your own version** of the opening. Use our playable concept (`research/cyberpunk-identity/prototype/index.html`, open it in a browser) and its script (`round-7/CUE-SHEET.md`, `prototype/cue-sheet.json`) as a reference, not a template. The owner will compare yours with ours and pick one, so make yours as good as you can: your own design detail, timing and easing.
- **Version A only:** the CRT on four short, splayed, tapered cyberpunk legs, with the side antenna.
- **The antenna's red light** (`#FF3B5C`) glows and is **always on**, even while the TV is off.
- **Light rules:**
  - nothing lights up while the TV is off or flickering: only the glass flickers;
  - the room, beam, title and stand lights come on when it catches, driven by one brightness value;
  - the beam is a soft, wide glow from the whole glass, with **no drawn lines**.
- **Length:** a warm start is ready in about 1.0 to 1.2 s (measured, `round-7/ROUND-7-REPORT.md`). Fit the opening to that: the app appears at about 1.2 s and is usable at 1.3 s. Hold in the storm only while the app is still loading, as on a cold first start. **Never make startup slower**: measure the start with and without your opening and report both.
- **Sound, as a setting, off by default:**
  - the cues are CRT cold start, bulb buzz, an electric burst (no glass-break sound), a swell while the light lines pass, and a wind rush during the dive;
  - our seven synthesised placeholders are in `prototype/sound/`, free to use or replace;
  - don't use the PlayStation 2 sound or anything close to it;
  - only use CC0 or self-made sounds, and note each source;
  - never play sound with reduced motion on.
- The breakout still needs natural secondary motion (the TV kicks back, the antenna whips, shards carry momentum) and the broken-projector glitch with prism colours.
- Fonts, branches, flashes, the web version and the tests: as in version 6 below and the rest of this file.

## Version 6 notes (still hold where version 7 doesn't change them)

**Where this section and the rest of the file disagree, this section wins.**
- **You own the final design and all the motion.** Everything in `research/cyberpunk-identity/` is concept mockups and direction from the owner. Make it better than our stills: your own curves, detail, timing and easing. Don't trace the mockups.
- **Build both versions** so the owner can choose after seeing them move:
  - **A:** four short, splayed, tapered cyberpunk legs (like a mid-century TV, not too long);
  - **B:** the stand.
  - Both get a telescopic antenna from the side, leaning in over the top at an angle.
- **Keep these decisions:**
  - the CRT with the prism play;
  - the screen as the only light, with one brightness for the glass, the room, the beam and the title;
  - the old-bulb flicker;
  - the title EASYFLIX projected onto the floor from the **whole glass, edge to edge**, with an angular, hard-edged beam;
  - the breakout, then the Netflix-style dive into the colour storm;
  - the app fully loaded at the reveal, skippable, reduced motion, at most 3 flashes in any second;
  - the web version for room links.
- **The breakout** needs lots of natural secondary motion (the housing kicks back and settles, the antenna whips, the shards carry momentum) and lots of chromatic aberration. The title must glitch like a **broken projector**: torn, slipping slices, a knocked frame, and prism colour dispersion.
- **Fonts:** try the title in Tanker and in Array (fontshare.com/fonts/array). Check that Array's page names the ITF Free Font License. Never commit or ship either font file: only outlines and images.
- **Show the owner** both versions moving, in a short recording each, before you swap the app icon.
- Use the rest of this file for the engineering: lifecycle and readiness (section 3), the layer plan (2), the flash budget, the web rules (2c), the projection maths (2d, with `logo/r6/projection-r6.json` for the edge-to-edge beam) and the acceptance tests (7). The exact numbers there are starting points; change them where your version looks or feels better, and say what you changed.

- **Audience:** the EasyFlix Claude Code chat on the owner's Windows PC.
- **Sources of truth, in order:** this file, `IDENTITY-GUIDE.md`, `../storyboard-v5/open|close|browser` and `../storyboard-v2/player` (frames plus `FRAMES.md`), `../logo/final-crt-stand/` (`stand.json`, `title/projection.json`), `../web/`, `../logo/final-crt/brand-geometry.json`, and the `../round-5/`, `../round-4/` and `../round-2/` reports.
- You should not need to redo any research.
- **Tags:** VERIFIED = checked against a source or the repo (main `a567b94`). INFERRED = design decision. NOT RUN = nobody has run it yet.

## 0. Before you start

- [ ] **Owner's intent, in his words.** See `round-5/ROUND-5-REPORT.md` and `round-2/ROUND-2-REPORT.md`. Key points:
  - The animation is a distraction while the app loads.
  - The app must be fully loaded when it appears.
  - It must not feel long.
  - He wants lots of chromatic aberration.
  - It must work like the Netflix N zoom.
  - The title is shot out of the TV as a projection onto the surface under it, vintage, with heavy chromatic aberration. Be careful with the text: it must stay readable.
  - No legs. A cyberpunk stand that is interesting but not cartoony or sloppy.
- [ ] **Branch.** Create a new branch off the current `main`, e.g. `build/crt-intro`. Don't work on the research branch or other workers' branches (e.g. `build/movie-night-2027-01-01`). If that branch has been merged into `main` by the time you start, read its playback and startup changes first.
- [ ] **Read the code you will touch** (VERIFIED on `a567b94`):
  - `App.xaml.cs`: the `--import-handoff` CLI returns before any window exists; `FirstRunWindow` is modal before `BrowseWindow`.
  - `BrowseWindow.xaml`, `StartupOverlay` (~line 610): a Border at ZIndex 100.
  - `BrowseWindow.xaml.cs`:
    - `BrowseWindow_ContentRendered`: `Dispatcher.Yield` → `await _viewModel.InitializeAsync()` → a 240 ms fade → deferred personalization.
    - `Closed +=` (~line 58) stops timers and disposes the view model.
  - `TitleDetailsWindow.xaml.cs:250`: `await _playbackLauncher.LaunchAsync(...)`, the single call site that starts playback (mpv, VLC or the Windows default).
- [ ] **Skills.** Load `emil-design-eng` and `apple-design` for motion judgement.
- [ ] **Logo approval.** The owner approved "Broadcast", reworked as the CRT monitor. Before swapping the app icon (section 8), show him `logo/final-crt-stand/` and its `hero-dark.png` once more.

## 1. What to build

| Version | Trigger | Length | Storyboard |
|---|---|---|---|
| **OPEN** | `BrowseWindow` first render | 1,700 ms when the app is ready by 1,150 ms; otherwise it holds in the ray storm until ready | `storyboard-v5/open/` (13 frames) |
| **CLOSE** | User closes `BrowseWindow` | 650 ms | `storyboard-v5/close/` (6 frames) |
| **WEB OPEN** | A friend opens a movie-night room link (section 2c) | Same as OPEN | `storyboard-v5/browser/` (6 frames) |
| **PLAYER** | Pressing Play in `TitleDetailsWindow` | 380 ms, in parallel with the launch | `storyboard-v2/player/` (4 frames) |

## 2. Architecture (INFERRED)

**Vector layers, transforms, one OpacityMask, and one tiny pixel shader.** No new NuGet packages.
- `Startup/IntroHost.xaml(.cs)`: a `UserControl` that plays any of the three versions. OPEN goes inside `StartupOverlay`, replacing its StackPanel. CLOSE and PLAYER use the same control in a top-most overlay `Grid` of the window they run in.
- `EasyFlix.Core/Startup/IntroTimeline.cs`: **pure math**, `Evaluate(version, ms, mode)` returning an `IntroSample` record of every animated value. Unit-test it in `tests/EasyFlix.Core.Tests`; that project references Core only (VERIFIED).
- `Startup/IntroScene.cs`: applies a sample to the visuals.
- `Startup/ChannelSplitEffect.cs` + `ChannelSplit.fx`: the **only** shader (section 5). **ps_2_0**, so it runs in software rendering too. WPF's software renderer supports only PS 2.0 (VERIFIED, Microsoft Learn; `pass-2/research-intro.md` §7).
- `Assets/Brand/Crt.xaml`: the CRT mark as a `DrawingImage` built from `brand-geometry.json`. Every shape is a rect, polygon or circle with linear or radial gradients. Each prism bar must be its own element, because they animate separately.

**Scene layers, back to front:**

| # | Layer | Notes |
|---|---|---|
| 0 | App shell | Existing. Add a `ScaleTransform` on its root for the 1.02 → 1.00 settle. |
| 1 | `Plate` | `#05060A` rect. From the OVERWHELM beat, `OpacityMask` = a `DrawingBrush` (EvenOdd: full rect plus the gap stripes), so the app shows through the gaps. Set `RenderOptions.CachingHint=Cache`; tile brushes redraw every frame otherwise (VERIFIED). |
| 2 | `Storm` | 3 parallax groups of spectrum lines (about 80, 120 and 160 `Rectangle`s). Each line gets a `LinearGradientBrush`: its colour, plus a hot white tip on its leading (right) 40 px. Give each group `CacheMode=BitmapCache`, and animate only the group's `TranslateTransform.X` and `ScaleTransform`. Don't animate 360 elements one by one. |
| 3 | `Camera` | One `ScaleTransform` + `TranslateTransform` on a `Grid` that wraps `Monitor`, `Shards` and `PlayLines`. The "zoom into the colour" is this transform, centred on the play button. |
| 4 | `Monitor` | The CRT on its stand (section 2b). `ScreenFx` is a clipped `Grid` over the glass: the flicker rect, the roll and hum bars, and the crack lines. |
| 4b | `Projection` | The beam and the projected title on the floor (section 2d), in front of the stand, additive. |
| 5 | `PlayLines` | 7 prism bars, each a `Grid` of 3 polygons (cyan copy at −x, magenta copy at +x, gradient body), clipped during draw-in by a `RectangleGeometry` whose width animates. During ZOOM each bar swaps to a **bundle of 5 thinner lines** in neighbouring hues (pre-built, opacity cross-fade over 60 ms). That is the Netflix "lines within lines" moment. |
| 6 | `Shards` | 24 small `Polygon` triangles (light `#96AAD2`, 2 px spectrum stroke), each with a seeded velocity and spin. |
| 7 | `Brand` | The `StatusLine` TextBlock "Opening your local library…" (from the startup packet). The title itself is now the projection (layer 4b). |

**Root effect.** `ChannelSplitEffect` goes on the `IntroHost` root. Its two parameters (`Lateral` px, `Radial` %) come from the timeline every frame. Set `Effect = null` whenever both are 0, so there is no shader cost at rest.

**One clock.** `CompositionTarget.Rendering` plus a `Stopwatch`. The event can fire more than once per frame (VERIFIED), so skip a tick when `RenderingEventArgs.RenderingTime` hasn't changed. Unsubscribe at the end.

## 2b. The stand (round 5) and the screen as the only light (INFERRED)

### The stand (`logo/final-crt-stand/stand.json`)
The owner scrapped the legs ("too cartoony and sloppy"). `logo/final-crt-legs/` and `logo/final-crt-crab/` are set aside.
- **Shape**, all hard polygons, drawn in `mark.svg`:
  - a hex **pivot** with a cyan core under the housing;
  - a chamfered **yoke** bar with a steel top edge;
  - a faceted **spine** with a cyan light slot down its face;
  - two steel **tension struts** from the yoke ends to the plinth;
  - a wide chamfered **plinth** with a steel top edge and a magenta underglow strip.
- **Movement:** only the housing moves, and only a little: a tilt about the pivot (at most 4°) and a bob of at most 1.5 units. The stand never moves.
  - During the bulb flicker: a shudder of ±1.5°.
  - **From 400 ms until the breakout: no movement at all**, because the title is projected from the glass and would swing with it.
  - At the breakout: a recoil of −3° and a 1.2-unit bob, settling on a spring (bounce 0.2).
- **Reduced motion:** still.
- **PLAYER:** no monitor.

### The screen is the only light
- **One value drives everything.** Add `ScreenBrightness` (0–1) to `IntroSample`. It drives, in the same frame:
  - the glass (flicker rect opacity and prism line opacity);
  - the **room light**;
  - the LED, the slot, pivot and underglow lights;
  - the beam and the projected title (section 2d).
  When it is 0 (every flicker OFF step, the off state, after switch-off), the room light, the stand lights, the beam and the title are 0 too. This is the owner's "acts like a real display". Add a test that light = 0 whenever brightness = 0.
- **Room light layers**, all behind `Monitor` and above `Plate`, textures in `logo/final-crt-stand/light/` (the web copies are in `web/`):
  - `Bloom`: a `Rectangle` filled with the light colour, `OpacityMask = ImageBrush(bloom.png)`, centred on the glass, about 3.5× the glass width. It follows the body's position and tilt.
  - `Shafts`: the same approach with `shafts.png`, about 4× the glass width, rotating slowly (10°/s) for life, at 40% of the brightness.
  - `FloorPool`: `floor-pool.png`, stretched under the plinth, with a fixed Y on the floor line.
  - `Rim`: the same light colour at 30% over the housing and stand, as a second copy of the drawings with `Opacity` bound to brightness. This is the light catching the steel.
- **Light colour** (from the timeline):

| State | Colour |
|---|---|
| Flicker | `#AAC8FF` |
| On | `#9670FF` |
| Charged | `#AF5FFF` |
| Breakout | `#C85AF0` |

- **Cost:** textures scale on the GPU; set `RenderOptions.BitmapScalingMode=Linear` on them. No `BlurEffect` on the window. Cache `Bloom` and `Shafts` (`BitmapCache`).
- **Flash budget:** the flicker lights the room, so it counts as a large-area flash. At most **3 flashes in any 1 s**: the two bulb flashes (80 and 190 ms) and the breakout (860 ms). The "struggling" flutter at 270–400 ms must stay small: brightness between 0.45 and 0.55, which is a change of less than 10% and so not a flash (INFERRED from the WCAG definition; measure it). Then a smooth ramp. Keep the overwhelm (1,300–1,450) more than 1 s after the first flash. Don't run the room light above 0.6 during the flicker.
- **Storyboard:** `storyboard-v5/open` frames 01 (flicker ON, room lit) and 02 (flicker OFF, room black) show the rule.

## 2c. The web version for movie-night room links (INFERRED)

**Where it fits.** The watch-together plan (`docs/superpowers/plans/2027-01-01-watch-together.md` on `build/movie-night-2027-01-01`, VERIFIED) has friends on any system join a room from the host's link in a **web player**. The OPEN intro becomes the first thing that page shows.
- Build it **with the web player's first screen, after the plan's first milestone** (a room that keeps own copies in step). It never blocks that milestone.
- It is a small module of the web player, not part of the Windows app.
- It hides the room's loading: the page's script, joining the room, the 8 clock checks, the waiting room, and getting the picture ready (the friend's own copy found, or the relay connected).
- Storyboard: `storyboard-v5/browser/`.

**Ready-made files** in `research/cyberpunk-identity/web/`:

| File | What it is |
|---|---|
| `mark.svg`, `mark-off.svg` | The monitor on its stand, on and off |
| `title-texture.webp` | The flat projected title (spectrum, white core, scanlines), 2048 px wide |
| `wordmark-tanker.svg` | The title as plain outlines, for anywhere it is not projected |
| `bloom.webp`, `shafts.webp`, `floor-pool.webp` | The room-light masks |

The floor placement is `logo/final-crt-stand/title/projection.json` → `css_matrix3d_texture_to_frame`: put the texture in an element of `texture_px` size with `transform-origin: 0 0` and `transform: matrix3d(...)`, inside a 1600×900 stage scaled to the window.

**How to build it:**
- **Same look and the same beats as OPEN** in section 4, with the same layers as HTML elements:
  - the room light: coloured `div`s with `mask-image` set to the `.webp` masks;
  - the monitor: one small inline SVG, with the housing in a group that rotates about the pivot;
  - the beam: one SVG polygon from the exit window to the floor quad (both in `projection.json`), with a gradient and a dust layer;
  - the title: three copies of the texture, one per colour channel (`mix-blend-mode: screen` over a black stage, each tinted red, green or blue with a filter or a pre-split image), each with the matrix3d scaled about the quad centre by 1 + split, 1 and 1 − split. That is the lateral colour split, with no shader;
  - the play lines and the storm: HTML layers of line SVGs, with the same three-copy trick for their colour split.
- **Keep it smooth while the page connects:** run everything with WAAPI (`element.animate`) on `transform`, `opacity` and `filter` only, so it stays smooth while the room's script is busy.
- **One brightness:** give the glass, the room light, the stand lights, the beam and the title the **same opacity keyframes**, started at the same time. Build them from one brightness list in code, and test that every light is 0 wherever the brightness is 0.
- **Inline it** (markup and CSS) in the web player's HTML, so it paints before anything else. Budget: 15 KB gzipped for the code and SVG, plus the masks and the title texture (about 90 KB), preloaded. The Tanker font file is never served (section 2d).
- **Readiness:** hold in the storm at 1,150 ms until the friend is in the room and the picture is ready, then reveal.
  - If the host's waiting room holds the friend, reveal at most 2.5 s into the hold, into the calm "waiting to be let in" screen.
  - If the link fails (a wrong or old link, a closed room), cut to the error screen at once.
  - No flashes during the hold.
- **Skip:** any key, click or tap lands clean within 300 ms.
- **Reduced motion:** with `prefers-reduced-motion: reduce`, show a 200 ms fade of the still monitor with the title projected and steady: no flicker, no split, no storm.
- **Background tabs:** in a tab that opens in the background, wait for `visibilitychange` before starting.
- **Repeats:** the second join in the same tab (a `sessionStorage` flag) gets the compressed version; a reconnect after a dropped connection gets no intro at all.
- **Flashes:** the same 3-per-second limit and the same flicker pattern as the Windows app.
- **No sound.** No CLOSE on the web (a friend just closes the tab) and no PLAYER (the host starts the film for everyone, so a friend's picture must never wait).
- **Browsers:** current Chrome, Edge, Firefox and Safari on macOS.

## 2d. The projected title (round 5, INFERRED)

The title EASYFLIX is shot out of the glass as a cone of light and lands on an invisible floor in front of the TV, readable from the viewer. Everything is in `logo/final-crt-stand/title/projection.json`; `tools/make_projection.py` is the reference.
- **Geometry** (mark units, y up, the glass is the plane z = 0, the floor is y = 0 at the plinth's underside):
  - The title is a rectangle on the floor: x −58 to 58, z −22 (far, caps toward the TV) to −96 (near, baseline toward the viewer).
  - The light comes from an **apex inside the tube** (`apex_world`). The ray from the apex to each title corner crosses the glass at the **exit window** (`exit_window_on_glass_world`, checked to lie inside the glass). The **cone** is the solid between the exit window and the title rectangle.
  - The camera is a pinhole pitched down 13° (`camera`). Through it, the floor maps to the frame by a single homography, given ready to use as `css_matrix3d_texture_to_frame` and as the 4 screen corners `title_quad_screen_px` (in the 1600×900 frame).
  - The projection is keystone-corrected, like a real projector: the letters are a true rectangle on the floor, so only the camera's perspective narrows the far edge. That keeps the text readable.
- **WPF:** either a `Viewport3D` with a `PerspectiveCamera` from `camera` (field of view in `vertical_fov_deg`) and a floor quad with an `ImageBrush` of the texture, or simpler: pre-warp the texture once at startup with the homography into a bitmap sized to the window, and draw that. Pick the one that measures faster; both are in WPF already.
- **Look:**
  - the cyberpunk spectrum across the letters with a white-hot core, and CRT scanlines carried by the light (`title-texture.png`);
  - **heavy lateral chromatic aberration:** the red, green and blue copies land at 1 + s, 1 and 1 − s of the size about the quad centre. s is 0.09 while it scans in, 0.04 steady, 0.16 at the breakout. In WPF, three tinted copies of the warped texture with additive blending, or the `ChannelSplit` shader on the projection layer only;
  - vintage: soft focus (1.6 px), grain, a faint lit frame of projector light around the letters with a hot spot in the middle, bloom, a gate weave of 1 to 2 px while scanning in;
  - the beam: brightest at the glass, fading toward the floor, with its four edge rays and dust.
- **Sync:** the beam and the title use `ScreenBrightness` and the room-light colour. A flicker or the switch-off takes them with it in the same frame.
- **Scan-in:** the light reaches the floor from the far edge toward the viewer, like a raster: the title is revealed far to near over 160 ms (400–560), and the beam reaches only as far as the revealed part.
- **Typeface:** Tanker by Indian Type Foundry, from Fontshare, under the ITF Free Font License v2.0 (VERIFIED, read from the licence in the owner's download). It allows logos and wordmarks made with the font, and images and vector files of them. It does **not** allow modifying, subsetting or converting the font, or redistributing it.
  - So **never commit the font files** (`.otf`, `.woff`, `.woff2`, `.ttf`) to the public EasyFlix repo, and never ship them. Ship only `wordmark-tanker.svg` (outlines), `title-texture.png` and other images.
  - To rebuild the images, set `TANKER_OTF` to a local copy from Fontshare.
  - Backup if Tanker ever can't be used: **Anton** (Google Fonts, SIL OFL, VERIFIED in Google's OFL folder), a similar tall, heavy, all-caps face.

## 3. OPEN: lifecycle and readiness (INFERRED, follows the owner's "distraction while loading")

```
ContentRendered:
  intro.StartOpen()                              // frame one = monitor OFF on its stand, no blank frame
  await Dispatcher.Yield(Background)             // unchanged
  var ready = _viewModel.InitializeAsync()       // same call, started without awaiting first
  intro.SetReady(ready)
  await ready; _heroTimer.Start() ...            // unchanged
  await intro.Completion                         // then the existing deferred personalization
```

- **Scene time 0 → 1,150 ms** plays at once.
- **If the app isn't ready at 1,150 ms**, the scene enters **HOLD**:
  - The storm keeps drifting: each group translates at a constant 40, 70 and 110 px/s with no new spikes, lateral split fixed at 4 px, and no looped flashes.
  - After 3 s of HOLD, the status line fades in over the storm at the bottom centre.
  - When ready, scene time continues 1,150 → 1,700.
- **If ready earlier**, nothing waits.
- **The app is only revealed after `InitializeAsync` completes.** That is the owner's "fully loaded".
- **Skip** (PreviewKeyDown/MouseDown): if ready, jump to 1,550 (reveal). If not ready, jump to HOLD with the split at 0, then reveal on ready.
- **Compressed mode:** if a full OPEN finished less than 12 h ago, skip the bulb struggle (the glass comes on in one 120 ms ramp), run 400–1,150 at 1.6× and the rest at 1.5× (about 1,000 ms). Store `LastFullIntroUtc` in the existing settings record behind `AppSettingsService`; read that class first and add one nullable field.
- **Reduced mode:** use it when `SystemParameters.ClientAreaAnimation == false` (VERIFIED API), when `RenderCapability.Tier >> 16 == 0`, or when the env var `EASYFLIX_NO_INTRO=1` is set. The monitor is on with a still prism play and the title projected and steady: no flicker, no split, no motion. On ready, a 200 ms fade. CLOSE and PLAYER are skipped in this mode.
- **Never touched:** `--import-handoff` and `FirstRunWindow`. Add tests.
- **Cleanup:**
  - Detach `Rendering`, set `Effect = null`, clear the `OpacityMask` and set `CacheMode = null`.
  - Remove `IntroHost` from the tree; collapse `StartupOverlay` as today.
  - Reset the shell transform.
  - Check with a `WeakReference` that nothing from the intro is kept.

## 4. Timelines

Split values are in px at 1080p; scale them by window height / 1080. Curves: `ease-out` = `cubic-bezier(.23,1,.32,1)`, `ease-in` = `cubic-bezier(.55,0,1,.45)`, `ease-in-out` = `cubic-bezier(.77,0,.175,1)`.

### OPEN

| ms | What | Curve | Split (lateral / radial) |
|---|---|---|---|
| 0 | Monitor OFF on its stand; the room, the stand lights and the floor are black | — | 0 |
| 80–400 | **Old-bulb flicker**: `ScreenBrightness` ON 0.5 at 80–150, OFF at 150–190, ON 0.6 at 190–230, OFF at 230–270, then a **struggle**: a small flutter between 0.45 and 0.55 (changes every 30–50 ms, not flashes) while a dim hum bar rolls down the glass, then a smooth ramp 0.55 → 0.85 over 340–400. Light colour `#AAC8FF`. The housing shudders ±1.5° on each ON step | steps, then ease-out | 4 px on each ON step |
| 400–560 | **Title projected**: the beam opens from the exit window and the title scans in from the far edge toward the viewer (section 2d). Title split 0.09, gate weave 1–2 px. Light colour eases to `#9670FF` | ease-out | title only |
| 560–860 | **Title steady**; the title split settles to 0.04 by 640. The monitor does not move | — | — |
| 560–700 | **Light draws in**: `PlayLines` clip width 0 → 100%, left to right | ease-out | 3 |
| 700–840 | **Charged**: brightness 0.85 → 1.15, colour → `#AF5FFF`; the glass, beam and title swell together | ease-in | 6 |
| 860–1,000 | **Breakout**: the play bursts out through the glass: 8 crack lines at 850, `Shards` at 860 (0.3 s flight). **The beam cuts at 860** and the title tears apart (split 0.16, weave 14 px) and fades out by 940. The monitor recoils −3° and bobs 1.2 units, then fades out by 1,000 | ease-in (play), spring (monitor) | **Spike**: 14 px for 3 frames at 860–910 |
| 940–1,100 | **Into the colour**: `Camera` scale 1 → 7 centred on the play; at 1,000 each bar swaps to its 5-line bundle | ease-in | radial 2.5% |
| 1,050–1,150 | **Ray storm** in | ease-out | radial 3% |
| 1,150 | **Gate**: HOLD until ready (section 3) | — | 4 px in HOLD |
| 1,150–1,300 | **Overwhelm**: storm peak; `Plate` mask on, gap stripes 0 → 35% of the height | ease-in | 10 px |
| 1,300–1,550 | **Reveal**: stripes 35% → 100%; the last lines streak off; the shell scales 1.02 → 1.00 | ease-in-out / ease-out | 10 → 3 |
| 1,550 | Input on: overlay `IsHitTestVisible = false` | — | — |
| 1,550–1,700 | Remaining lines fade, split → 0, cleanup | ease-out | 3 → 0 |

### CLOSE (650 ms)

**Trigger:** the `BrowseWindow.Closing` override. If this is not a session end (`Application.SessionEnding` not raised), the close is not already playing, and the mode is not reduced: set `e.Cancel = true`, play CLOSE, then call `Close()` again with a flag set. A second close request during the animation closes at once.

**Save first:** before playing, make sure everything the current `Closed` handler does can still run afterwards. Don't move saving work *into* the animation. Check for unsaved progress writes first.

| ms | What | Split |
|---|---|---|
| 0–200 | Storm lines sweep in from the right over the app (app visible in the gaps, inverse mask); app scales 1 → 0.98 | 6 px |
| 200–330 | Lines converge into the prism play at centre (`Camera` scale 7 → 1, reverse of OPEN) | radial 2% |
| 330–450 | The play flies back into the monitor, which fades in whole on its stand. The beam and the title project again at brightness 0.9 | 4 |
| 450–560 | **CRT switch-off**: the glass picture collapses vertically to a 1.5%-high white line (ease-in), the glow flares; the beam and the title collapse with the brightness | 2 |
| 560–620 | The line shrinks to a dot, which fades | 0 |
| 620–650 | Window closes | — |

### PLAYER (380 ms)

**Trigger:** in `TitleDetailsWindow`, start the stinger **and** call `_playbackLauncher.LaunchAsync` at the same moment. Never await the stinger before launching; the launch must not be delayed.
- If the launch fails, cut the stinger at once and show the existing error UI.
- If the player window appears before 380 ms, finish anyway; the stinger is in EasyFlix's own window.

| ms | What | Split |
|---|---|---|
| 0–140 | A spectrum line burst sweeps left → right across the window | 8 px |
| 140–240 | Full cover; a small prism play shows in the centre for 2 frames | 6 |
| 240–380 | Lines streak off to the right, revealing the window unchanged (or black, if the design then shows a "Playing" state) | 3 → 0 |

## 5. The ChannelSplit shader (ps_2_0, draft, NOT COMPILED)

```hlsl
sampler2D input : register(s0);
float lateral : register(c0);   // offset in UV units (px / width), set per frame
float radial  : register(c1);   // e.g. 0.025 = 2.5 %
float4 main(float2 uv : TEXCOORD) : COLOR
{
    float2 c = uv - 0.5;
    float2 uvR = 0.5 + c * (1.0 + radial) + float2(lateral, 0);
    float2 uvB = 0.5 + c * (1.0 - radial) - float2(lateral, 0);
    float4 o = tex2D(input, uv);
    o.r = tex2D(input, uvR).r;
    o.b = tex2D(input, uvB).b;
    return o;
}
```

- Compile: `fxc /T ps_2_0 /E main /Fo ChannelSplit.ps ChannelSplit.fx`. This needs the Windows SDK; see `pass-3`.
- Wrap it in a `ShaderEffect` with two `PixelShaderConstantCallback` properties.
- It uses 3 texture reads and a few math operations, well inside ps_2_0.
- Because it shifts R and B channels, colours fringe red and blue at edges. Our spectrum lines already carry the cyan/magenta look, so this adds the "glitch lens" on top. **Don't** put it on the app shell after the reveal.

## 6. Performance and safety

- **First paint:** the time to the first painted overlay frame must be no worse than `main`. Measure 5 cold runs and take the median.
- **Frame rate:** at most 1 dropped frame per run at 60 Hz on the owner's PC. The storm groups are cached bitmaps, and only the group transforms move.
- **Flashes** (WCAG 2.3.1, VERIFIED: max 3 flashes in any 1 s):
  - The flicker stays inside the glass, which is small (area exception).
  - Full-frame moments: the breakout spike (860) and the overwhelm (1,300–1,450). The storm is motion, not on/off flashing.
  - No saturated red.
- **Memory:** back to baseline within 5 s after OPEN.

## 7. Acceptance criteria

Check each on the owner's PC and report it as pass, fail or NOT RUN.
1. **Build and tests:** `dotnet build` and `dotnet test` pass. `IntroTimeline` tests cover:
   - beat boundaries for all three versions;
   - split = 0 at each end;
   - HOLD has no spikes;
   - the compressed OPEN ≈ 1,000 ms;
   - no housing movement between 400 ms and the breakout;
   - the title's screen corners match `projection.json` → `title_quad_screen_px`;
   - the reduced mode has no motion;
   - room light = 0 whenever screen brightness = 0.
2. **OPEN look:** record 1080p60. Extract frames at each `storyboard-v5/open/FRAMES.md` time with FFmpeg and put them side by side with the storyboard.
3. **Loading:**
   - With a fast catalog: usable ≤ 1,550 ms after launch, and the app is never revealed before `InitializeAsync` completes.
   - With a slow catalog (simulate a 4 s delay in Debug): the storm holds smoothly, the status line appears after 3 s of HOLD, and the reveal follows readiness within 650 ms.
4. **CLOSE:** plays once, closes within 700 ms, doesn't run on Windows sign-out or shutdown, and a second close request is instant. Progress and settings saving are unchanged.
5. **PLAYER:** the launch starts within one frame of pressing Play (log timestamps), and a failed launch cuts the stinger.
6. **Skip:** a key or click lands clean within 300 ms, in every version.
7. **Reduced motion:** with Windows animation effects off, OPEN is a 200 ms fade and CLOSE and PLAYER don't play.
8. **Unchanged paths:** `--import-handoff` and first-run are unchanged, covered by tests.
9. **DPI and size:** correct at 100%, 125%, 150% and 200%, on a second monitor, and when resized mid-animation.
10. **Software rendering:** with `RenderOptions.ProcessRenderMode = SoftwareOnly` in a debug switch, all three still render correctly, if slower.
11. **Web (when the web player exists):**
    - recorded in Chrome and Safari against `storyboard-v5/browser`;
    - in DevTools with a 4× slower CPU, the storm stays smooth while the room connects;
    - no layout shift, and the room screen shows within 650 ms of being ready;
    - reduced motion, skip, the waiting-room cap, the failed link and a reconnect without an intro all behave as in section 2c.
12. **Title:** readable in every frame from 560 to 860 ms at 100% and 200% scaling; no font file in the repo or the build output (`git ls-files | grep -iE '\.(otf|ttf|woff2?)$'` shows only the OFL fonts already there).

## 8. Logo rollout (after the owner has seen `logo/final-crt-stand/` once more)

| Where | Change |
|---|---|
| `src/EasyFlix.App/Assets/EasyFlix.ico` | Replace with `logo/final-crt-stand/EasyFlix-CRT-Stand.ico` (stand-free drawing at 16–24 px), keeping the name. `ApplicationIcon` points to it (VERIFIED). Check the desktop, taskbar and Alt-Tab on his PC. |
| `src/EasyFlix.App/Assets/EasyFlix.png` | Replace with `icon-256.png` after `grep -rn EasyFlix.png src`. |
| In-app logo uses | `grep -rn "EasyFlix" src --include=*.xaml`. Where the name is shown as a logo, use the Tanker outlines from `logo/final-crt-stand/title/wordmark-tanker.svg` as a `Path`, never the font. Normal UI text stays in the Windows font. |
| Installer (`src/EasyFlix.Setup`) | Check for its own icon or banner. |
| `docs/DESIGN_DNA.md` §3 | Add the rules from `IDENTITY-GUIDE.md`. The film-reel rule is retired by the owner. |
| README screenshots | Retake after shipping. |
| Portfolio website | Not your repo. Write `choom-ops/handoffs/easyflix-logo-for-website.md` in DevRelay-Missions. Spots: `public/shots/easyflix-icon.webp` and `src/pages/projects/easyflix.astro`. |

## 9. Report back

Send a short report with:
- the branch and commit;
- recordings of OPEN, CLOSE and PLAYER;
- the storyboard comparison;
- each item of section 7 as pass, fail or NOT RUN;
- the one number he cares about: how long after launch the app is usable.

Don't merge; that is the owner's call.
