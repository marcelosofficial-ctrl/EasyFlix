# Claude Code handoff: build the "Broadcast Punch" intro and roll out the TV logo

Audience: the EasyFlix Claude Code chat on the owner's Windows PC.
Source of truth: this file, then `IDENTITY-GUIDE.md`, `storyboard/` and `logo/final-tv/brand-geometry.json`.
The research behind every number is in `pass-1` to `pass-3`; you should not need to redo it.

Tags: VERIFIED = checked against a source or the repo (main `a567b94`), INFERRED = design decision, NOT RUN = nobody has run it yet.

## 0. Before you start

- [ ] **Owner's yes on the logo.** T2 "Broadcast" is the logo and T3 "Breakout" is the key frame. If he hasn't confirmed, build the intro with T2 and keep the icon swap (section 7) for last.
- [ ] **Branch.** Create a new branch off the current `main`, e.g. `build/broadcast-intro`. Don't work on this research branch. Don't touch other workers' branches, in particular `build/movie-night-2027-01-01`.
- [ ] **Read the startup code first** (VERIFIED on `a567b94`):
  - `src/EasyFlix.App/App.xaml.cs`: the `--import-handoff` CLI path returns before any window exists; `FirstRunWindow` is a modal dialog before `BrowseWindow`.
  - `src/EasyFlix.App/BrowseWindow.xaml`, `StartupOverlay` (line ~610): a `Border` at Panel.ZIndex 100 holding a StackPanel with the old tile mark, wordmark, tagline and an indeterminate ProgressBar.
  - `src/EasyFlix.App/BrowseWindow.xaml.cs`, `BrowseWindow_ContentRendered`: `Dispatcher.Yield`, then `await _viewModel.InitializeAsync()`, a 240 ms fade of the overlay, then deferred personalization.
- [ ] **Check the startup packet's rules** on `research/easyflix-premium-startup-ident-2027-01-01` (`a6b7d5e`). Section 3 below resolves the clash between them and the owner's 2.2 s request. Follow section 3.
- [ ] **Skills.** Load `emil-design-eng` and `apple-design` for motion judgement. Nothing needs installing for the build itself (section 8).

## 1. What to build

This replaces the overlay's static content with the Broadcast Punch intro. The storyboard is `storyboard/frame-00 … frame-08`, and `storyboard/FRAMES.md` describes each frame. The recorded result should match those frames.
1. A retro TV (the new logo) powers on.
2. Play rays charge in its screen.
3. The play button flies out at the camera.
4. The camera flies into its rays.
5. The app appears inside the rays.
6. The rays spread past the window edge.
7. The app settles, clean.

## 2. Architecture (INFERRED, XAML-first)

**No new NuGet packages.** Every effect is vector layers, transforms and one `OpacityMask`. Chromatic split is three copies of the same geometry (cyan, then magenta, then white on top), offset in X. This works in software rendering (Tier 0 and RDP) and keeps you off the ps_3_0 path: WPF's software renderer supports only PS 2.0 (VERIFIED, Microsoft Learn; see `pass-2/research-intro.md` §7).

New files (suggested):
- `src/EasyFlix.App/Startup/BroadcastIntro.xaml(.cs)`: a `UserControl` placed inside `StartupOverlay`, replacing the StackPanel.
- `src/EasyFlix.App/Startup/IntroScene.cs`: applies a timeline sample to the visuals.
- `src/EasyFlix.Core/Startup/IntroTimeline.cs`: **pure math**. `IntroSample Evaluate(double ms, IntroMode mode)` returns every animated value at time `ms`. It lives in Core so `tests/EasyFlix.Core.Tests` can test it; that test project references Core only (VERIFIED).
- `src/EasyFlix.App/Assets/Brand/`: the new mark as XAML. Convert `logo/final-tv/*.svg` by hand from `brand-geometry.json`; the shapes are rects, polygons, lines, circles and gradients. Inkscape "Save as XAML" also works. Put the wordmark in as `Path` data, copied from `wordmark.svg`.

**Layers, back to front:**

| # | Layer | Content |
|---|---|---|
| 0 | Existing shell | Untouched. Add a `ScaleTransform` on its root, driven 1.04 → 1.00 in the spread beat only. |
| 1 | `Plate` | `Rectangle`, `#05060A`, full size. `OpacityMask` = `RayHoles`: a `DrawingBrush` with `GeometryGroup FillRule=EvenOdd` of the full rect plus the 9 ray bars, so the bars are holes. Set it only from t = 1,300 ms. Give the brush `RenderOptions.CachingHint=Cache`, because tile brushes redraw every frame otherwise (VERIFIED). |
| 2 | `RayField` | 9 full-width bars. Each is a `Grid` of 3 `Rectangle`s (cyan, magenta, white), plus top and bottom edge lines for the fringe after punch-through. One shared `ScaleTransform` handles the zoom. |
| 3 | `SpeedLines` | 48 radial `Line`s (seeded positions), one opacity. |
| 4 | `VhsBand` | One 70 px band: `Rectangle` with a small noise `ImageBrush` (`TileMode=None`; tiling isn't hardware accelerated, VERIFIED), translated in Y. |
| 5 | `Tv` | Drawing of T2 in a `Viewbox`, centre (W/2, H/2 − 40), 300 px tall at 1080p. It holds `ScreenRays` (7 bars × 3 copies, clipped to the screen geometry), `PowerLine` and `SteelSweep` (gradient rect, animated stop offsets). |
| 6 | `Flyer` | The play button: 7 bars × 3 copies, plus 2 ghost copies (cyan 50% and violet 35%, lagging 30 and 60 ms). `ScaleTransform` + `TranslateTransform`, and a white 1 px rim at 30% for the glass edge. |
| 7 | `Brand` | Wordmark path + cyan dot, and `StatusLine` TextBlock "Opening your local library…" (from the packet), opacity 0 until the hold state. |

**One clock.** `CompositionTarget.Rendering` plus a `Stopwatch`. Each tick, compute `ms` and apply `IntroTimeline.Evaluate(ms)`. The event can fire more than once per frame (VERIFIED), so skip a tick when the `RenderingEventArgs.RenderingTime` hasn't changed. Unsubscribe at the end.

**Cache.** `CacheMode = BitmapCache` on `Tv` and on each ray bar's `Grid`. Parent transforms and opacity don't invalidate the cache (VERIFIED). Don't cache `Flyer` while it scales past 4×, or set `RenderAtScale` there.

## 3. Startup integration and lifecycle (INFERRED; keeps the packet's spirit)

```
ContentRendered:
  intro.Start()                                  // frame one already shows TV + wordmark (no blank frame)
  await Dispatcher.Yield(Background)             // unchanged
  var ready = _viewModel.InitializeAsync()       // unchanged call, now not awaited before the intro starts
  intro.SetReady(ready)                          // intro holds at 500 ms (charged, still) until ready
  await ready; start hero timer etc. as today
  await intro.Completion                         // then the existing deferred personalization, unchanged
```

- **Clock gating:**
  - Scene time runs 0 → 500 ms (power on and charge) straight away.
  - At 500 ms it **pauses** until `ready` completes. The paused state is static: no loop, with the status line fading in after 700 ms of wall time.
  - When ready, it continues 500 → 2,200 ms.
  - So the reveal adds at most 1.7 s after readiness, and input works 830 ms after readiness (t = 1,330).
- **Skip:** `PreviewKeyDown` or `PreviewMouseDown` on the window.
  - If ready, jump scene time to 1,900 ms (settle).
  - If not ready, drop all effects, hold the static frame, and finish with a 200 ms cross-fade on ready.
- **Repeat launches:** if a full intro finished in the last 12 hours, use Repeat mode. Scene time starts at 500 once ready, and 500 → 2,200 plays at 1.8× speed (≈ 940 ms). Store `LastFullIntroUtc` in the existing settings record behind `AppSettingsService`; read that class first and add one nullable field.
- **Reduced motion:** use it when `SystemParameters.ClientAreaAnimation == false` (VERIFIED API), when `RenderCapability.Tier >> 16 == 0`, or when the env var `EASYFLIX_NO_INTRO=1` is set (for tests and recordings). The TV and wordmark are static, with no split, glitch or sound. On ready, a 200 ms opacity cross-fade.
- **Never touched:** the CLI `--import-handoff` path (no window exists) and `FirstRunWindow` (shown before `BrowseWindow`). Add tests that assert both paths never construct `BroadcastIntro`.
- **Cleanup at completion:**
  - Unsubscribe `Rendering` and clear `Plate.OpacityMask`.
  - Set `CacheMode = null`.
  - Remove `BroadcastIntro` from the tree.
  - Set `StartupOverlay.Visibility = Collapsed` and `IsHitTestVisible = false`, as today.
  - Reset the shell's `ScaleTransform` to identity.
  - Then nothing from the intro may keep a reference; check with a `WeakReference` in a debug assertion.
- **Window resize or DPI change during the intro:** all geometry is relative to `ActualWidth`/`ActualHeight`, re-read each tick.

## 4. Timeline (scene ms at 60 fps; curves named as in emil-design-eng)

Split values are in px at 1080p; scale them with window height / 1080. `ease-out` is `cubic-bezier(.23,1,.32,1)`, `ease-in` is `cubic-bezier(.55,0,1,.45)` and `ease-in-out` is `cubic-bezier(.77,0,.175,1)`. Storyboard frames: `storyboard/frame-NN-<ms>.png`.

| ms | Element | Change | Curve | Split / glitch |
|---|---|---|---|---|
| 0 | Tv, Brand | Visible, screen dark, screen glow 45% | — | 0 |
| 60–200 | PowerLine | Height 0.6 px → full screen height; opacity 1 → 0 at 180–260 | ease-out | **Spike 1**: Tv copies ±6 px for 3 frames at 100–150 |
| 200–420 | ScreenRays | Opacity 0 → 1; violet bloom behind the screen 0 → 60% | ease-out | split 4 → 10 px; bars 2 and 5 shift ±3 units for 2 frames at 300 and 380 |
| 250–500 | SteelSweep | Highlight passes across the body (stop offset −0.3 → 1.3) | ease-in-out | — |
| 500 | (gate) | Pause until `ready` (section 3) | — | hold at split 4 px, still |
| 500–640 | Brand | Opacity 1 → 0 | ease-out | — |
| 500–760 | Flyer | Appears at ScreenRays' exact size and place; scale 1 → 11, centre drifts to (W/2 − 300, H/2); ghosts trail | **ease-in** (it accelerates at you) | **Spike 2**: ±32 px for 3 frames at 520–570, plus 10 bars shifted ±70 px for 2 frames |
| 580–900 | Tv | Scale 1 → 0.86, opacity 1 → 0 | ease-in | ±4 px |
| 700–900 | Flyer | Radial split: cyan copy scale ×0.97, magenta ×1.03 around the window centre; opacity 1 → 0 at 820–900 | linear | **Spike 3**: row tears ±110 px at 740–790 |
| 760–1,330 | RayField | Opacity 0 → 1 (760–820); bar fill 0.28 of pitch; layer scale 1 → 1.6 about the centre | ease-in | radial 2.5%; bar X jitter ±60 px, re-seeded every 4th frame |
| 800–1,250 | SpeedLines | Opacity 0 → 0.6 → 0 | ease-in-out | — |
| 900–1,200 | VhsBand | Y from −70 to H | linear | band offset +14 px |
| 1,300–1,380 | Plate mask on; RayField white core opacity 1 → 0 | **Punch-through**: the app shows inside the bars | ease-out | edge fringes 12 px (the one bright frame) |
| 1,330 | Overlay | `IsHitTestVisible = false`: input reaches the app | — | — |
| 1,330–1,850 | RayField / RayHoles | Bar fill 0.5 → 1.0 (bars merge; the plate vanishes) | ease-in-out | fringes 12 → 3 px |
| 1,330–1,900 | Shell | Scale 1.04 → 1.00 (matches the bar velocity at 1,330) | ease-out | — |
| 1,850–2,200 | Edges | Opacity → 0 | ease-out | 3 → 0 px |
| 2,200 | — | Cleanup (section 3) | — | clean |

**Flash budget** (WCAG 2.3.1: max 3 flashes in any 1 s, VERIFIED): the spikes at 100, 520 and 740 ms share one second, which is the limit. The punch-through at 1,300 falls in the next second. Do **not** add more spikes. Use no saturated red. Check by running a luminance-delta test on the recording (section 6).

## 5. Optional

- **Sound:** off by default; no asset yet. If the owner wants it, adapt `tools/make-boot-sound.mjs` from DevRelay-Missions `prep/easyflix-boot-animation`, with the hits at 540 and 1,330. Play with `MediaPlayer`, and never block on it.
- **ps_2_0 shader for real row tearing on the TV:** only if the layered copies look too clean. Compile with `fxc /T ps_2_0`, check `RenderCapability.IsPixelShaderVersionSupportedInSoftware(2,0)`, and keep the layered version as the fallback.
- **Blender render** of the TV in true molten steel and glass, for the website hero only (Pass 3, item 4). Not needed for the app.

## 6. Acceptance criteria

All of these must be checked on the owner's PC and reported honestly. Anything not done is NOT RUN.
1. **Build and tests:** `dotnet build` and `dotnet test` pass. New unit tests on `IntroTimeline` must check:
   - the values at every beat boundary;
   - split = 0 at 2,200;
   - at most 3 spike windows in any 1,000 ms;
   - Repeat mode ≈ 940 ms;
   - the reduced mode has no motion values.
2. **First frame:** time to first painted overlay frame is no worse than `main` (measure with a `Stopwatch` log, 5 cold runs, median).
3. **Readiness:** with a fast catalog, the app is interactive ≤ 900 ms after `InitializeAsync` completes. With a slow catalog (simulate a 3 s delay in Debug), the TV holds still with the status line and no loop.
4. **Look:** record 1080p60 with ScreenToGif or OBS. Extract frames at 0, 120, 420, 580, 760, 1,050, 1,330, 1,650 and 2,200 ms with FFmpeg, and put them beside `storyboard/`. The composition, colours and beats should match.
5. **Smoothness:** ≤ 1 dropped frame per run at 60 Hz on the owner's PC; check with the WPF Performance Suite or a frame-time log.
6. **Skip:** a key or click at any point lands clean within 300 ms.
7. **Reduced motion:** with Windows animation effects off, nothing moves except one 200 ms fade.
8. **Cleanup:** after the intro, the `Rendering` handler is detached and the intro is gone from the visual tree. Memory goes back to its baseline within 5 s.
9. **Unchanged paths:** `--import-handoff` and first-run behave exactly as before, covered by tests.
10. **DPI and size:** correct at 100%, 125%, 150% and 200%, and in a window dragged to a second monitor mid-intro.
11. **Flash check:** no more than 3 large luminance jumps (≥ 10% relative luminance over ≥ 25% of the frame) in any 1 s of the recording.

## 7. Logo rollout (after the owner's yes)

| Where | Change |
|---|---|
| `src/EasyFlix.App/Assets/EasyFlix.ico` | Replace with `logo/final-tv/EasyFlix-TV.ico`, keeping the file name. `ApplicationIcon` in the csproj points to it (VERIFIED). Check it on the real desktop, taskbar and Alt-Tab (DESIGN_DNA rule). |
| `src/EasyFlix.App/Assets/EasyFlix.png` | Replace with `icon-256.png` after checking where it is used: `grep -rn EasyFlix.png src`. |
| Startup overlay | Done by the intro. |
| In-app branding (title bar, About, Settings) | `grep -rn "EasyFlix" src --include=*.xaml` for any visual logo use. |
| `docs/DESIGN_DNA.md` §3 | Add the TV mark rules from `IDENTITY-GUIDE.md`. The old "classic film-reel artwork" rule is retired by the owner's choice. |
| README and screenshots | Retake screenshots after the intro ships. |
| Installer (`src/EasyFlix.Setup`) | Check for its own icon or banner. |
| Portfolio website | Not your repo. Write `choom-ops/handoffs/easyflix-logo-for-website.md` in DevRelay-Missions for the website chat. Known spots: `public/shots/easyflix-icon.webp` and the EasyFlix project page `src/pages/projects/easyflix.astro`. Never touch the portfolio's `main` yourself. |

## 8. Tools

Nothing is required beyond the .NET 10 SDK you already use. Optional: ScreenToGif or OBS and FFmpeg for item 6.4, the Windows SDK `fxc.exe` only for the section 5 shader, and Blender for the website render. Confirm `winget` IDs with `winget search`; they are INFERRED in `pass-3/research-tools.md`.

## 9. Report back to the owner

Send a short report:
- the branch and commit;
- the recording (a GIF or MP4 link);
- a side-by-side of the storyboard and your frames;
- each item of section 6 as pass, fail or NOT RUN;
- the one number he cares about: how long after "ready" the app is usable.

Don't merge: merging is the owner's decision.
