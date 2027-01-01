# Claude Code handoff: EasyFlix OPEN, CLOSE and PLAYER animations, plus the CRT logo

**Version 2** (round 2, 2027-01-01). It replaces version 1, the TV "Broadcast Punch" spec, which is still in git history at `5fa775a`.
- **Audience:** the EasyFlix Claude Code chat on the owner's Windows PC.
- **Sources of truth, in order:** this file, `IDENTITY-GUIDE.md`, `../storyboard-v2/` (frames plus `FRAMES.md` per version), `../logo/final-crt/brand-geometry.json` and `../round-2/ROUND-2-REPORT.md`.
- You should not need to redo any research.
- **Tags:** VERIFIED = checked against a source or the repo (main `a567b94`). INFERRED = design decision. NOT RUN = nobody has run it yet.

## 0. Before you start

- [ ] **Owner's intent, in his words.** See `round-2/ROUND-2-REPORT.md`. Key points:
  - The animation is a distraction while the app loads.
  - The app must be fully loaded when it appears.
  - It must not feel long.
  - He wants lots of chromatic aberration.
  - It must work like the Netflix N zoom.
- [ ] **Branch.** Create a new branch off the current `main`, e.g. `build/crt-intro`. Don't work on the research branch or other workers' branches (e.g. `build/movie-night-2027-01-01`). If that branch has been merged into `main` by the time you start, read its playback and startup changes first.
- [ ] **Read the code you will touch** (VERIFIED on `a567b94`):
  - `App.xaml.cs`: the `--import-handoff` CLI returns before any window exists; `FirstRunWindow` is modal before `BrowseWindow`.
  - `BrowseWindow.xaml`, `StartupOverlay` (~line 610): a Border at ZIndex 100.
  - `BrowseWindow.xaml.cs`:
    - `BrowseWindow_ContentRendered`: `Dispatcher.Yield` → `await _viewModel.InitializeAsync()` → a 240 ms fade → deferred personalization.
    - `Closed +=` (~line 58) stops timers and disposes the view model.
  - `TitleDetailsWindow.xaml.cs:250`: `await _playbackLauncher.LaunchAsync(...)`, the single call site that starts playback (mpv, VLC or the Windows default).
- [ ] **Skills.** Load `emil-design-eng` and `apple-design` for motion judgement.
- [ ] **Logo approval.** The owner approved "Broadcast", reworked as the CRT monitor. Before swapping the app icon (section 8), show him `logo/final-crt/` once more.

## 1. What to build

| Version | Trigger | Length | Storyboard |
|---|---|---|---|
| **OPEN** | `BrowseWindow` first render | 1,650 ms when the app is ready by 1,000 ms; otherwise it holds in the ray storm until ready | `storyboard-v2/open/` (10 frames) |
| **CLOSE** | User closes `BrowseWindow` | 650 ms | `storyboard-v2/close/` (6 frames) |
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
| 4 | `Monitor` | The CRT drawing. `ScreenFx` is a clipped `Grid` over the glass: the flicker rect, the roll bar and the crack lines. |
| 5 | `PlayLines` | 7 prism bars, each a `Grid` of 3 polygons (cyan copy at −x, magenta copy at +x, gradient body), clipped during draw-in by a `RectangleGeometry` whose width animates. During ZOOM each bar swaps to a **bundle of 5 thinner lines** in neighbouring hues (pre-built, opacity cross-fade over 60 ms). That is the Netflix "lines within lines" moment. |
| 6 | `Shards` | 24 small `Polygon` triangles (light `#96AAD2`, 2 px spectrum stroke), each with a seeded velocity and spin. |
| 7 | `Brand` | Wordmark `Path` (copy the path data from `logo/final-crt/wordmark.svg`), the cyan dot, and the `StatusLine` TextBlock "Opening your local library…" (from the startup packet). |

**Root effect.** `ChannelSplitEffect` goes on the `IntroHost` root. Its two parameters (`Lateral` px, `Radial` %) come from the timeline every frame. Set `Effect = null` whenever both are 0, so there is no shader cost at rest.

**One clock.** `CompositionTarget.Rendering` plus a `Stopwatch`. The event can fire more than once per frame (VERIFIED), so skip a tick when `RenderingEventArgs.RenderingTime` hasn't changed. Unsubscribe at the end.

## 3. OPEN: lifecycle and readiness (INFERRED, follows the owner's "distraction while loading")

```
ContentRendered:
  intro.StartOpen()                              // frame one = monitor OFF + wordmark, no blank frame
  await Dispatcher.Yield(Background)             // unchanged
  var ready = _viewModel.InitializeAsync()       // same call, started without awaiting first
  intro.SetReady(ready)
  await ready; _heroTimer.Start() ...            // unchanged
  await intro.Completion                         // then the existing deferred personalization
```

- **Scene time 0 → 1,000 ms** plays at once.
- **If the app isn't ready at 1,000 ms**, the scene enters **HOLD**:
  - The storm keeps drifting: each group translates at a constant 40, 70 and 110 px/s with no new spikes, lateral split fixed at 4 px, and no looped flashes.
  - After 3 s of HOLD, the status line fades in over the storm at the bottom centre.
  - When ready, scene time continues 1,000 → 1,650.
- **If ready earlier**, nothing waits.
- **The app is only revealed after `InitializeAsync` completes.** That is the owner's "fully loaded".
- **Skip** (PreviewKeyDown/MouseDown): if ready, jump to 1,450 (reveal). If not ready, jump to HOLD with the split at 0, then reveal on ready.
- **Compressed mode:** if a full OPEN finished less than 12 h ago, run it with 0–1,000 at 2× speed and the rest at 1.5× (about 930 ms). Store `LastFullIntroUtc` in the existing settings record behind `AppSettingsService`; read that class first and add one nullable field.
- **Reduced mode:** use it when `SystemParameters.ClientAreaAnimation == false` (VERIFIED API), when `RenderCapability.Tier >> 16 == 0`, or when the env var `EASYFLIX_NO_INTRO=1` is set. The monitor is on with a still prism play: no flicker, no split, no motion. On ready, a 200 ms fade. CLOSE and PLAYER are skipped in this mode.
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
| 0 | Monitor OFF (glass dark, faint violet glow 20%), wordmark 90% | — | 0 |
| 80–300 | **Flicker on**, inside the glass only. `ScreenFx` opacity pattern 0 → 0.5 → 0.1 → 0.6 → 0.2 (steps at 80/120/170/210/260), a 6%-high bright bar rolling top → bottom, power LED on at 80 | steps | 5 px, spike at 120–170; bars 2 and 5 shift ±2 units |
| 260–420 | Glass settles to `#07080E` with violet glow 45% | ease-out | 3 |
| 300–460 | **Light draws in**: `PlayLines` clip width 0 → 100%, left to right (Netflix draws its N in) | ease-out | 3 |
| 460–600 | **Charged**: bloom behind the screen 0 → 70%, split builds | ease-in | 8 |
| 560–640 | Brand opacity → 0 | ease-out | — |
| 600–760 | **Breakout**: `PlayLines` detach and scale 1 → 2.4 toward the camera (centre moves slightly right). At 620 the glass shows 8 crack lines; at 630 `Shards` fly out (0.3 s flight, spin ±360°/s, fade out). The monitor **recoils** scale 1 → 0.96 → 0.98 (spring bounce ≈ 0.2: the one cute beat) and fades out by 820 | ease-in (play), spring (monitor) | **Spike**: 14 px for 3 frames at 630–680 |
| 700–900 | **Into the colour**: `Camera` scale 1 → 7 centred on the play; at 760 each bar swaps to its 5-line bundle | ease-in | radial 2.5% |
| 820–1,000 | **Ray storm** in: `Storm` opacity 0 → 1, groups rush left at 2,400, 1,600 and 1,000 px/s, slowing | ease-out | radial 3%; 10% of lines shift ±120 px for 2 frames at 880 |
| 1,000 | **Gate**: HOLD until ready (section 3) | — | 4 px in HOLD |
| 1,000–1,200 | **Overwhelm**: storm density and brightness peak; `Plate` mask on, gap stripes 0 → 35% of the height, so the app appears inside the colour | ease-in | 10 px (the bright moment) |
| 1,200–1,450 | **Reveal**: stripes 35% → 100% (the plate is gone); the last lines streak right and off; the shell scales 1.02 → 1.00 | ease-in-out / ease-out | 10 → 3 |
| 1,450 | Input on: overlay `IsHitTestVisible = false` | — | — |
| 1,450–1,650 | Remaining lines fade, split → 0, cleanup | ease-out | 3 → 0 |

### CLOSE (650 ms)

**Trigger:** the `BrowseWindow.Closing` override. If this is not a session end (`Application.SessionEnding` not raised), the close is not already playing, and the mode is not reduced: set `e.Cancel = true`, play CLOSE, then call `Close()` again with a flag set. A second close request during the animation closes at once.

**Save first:** before playing, make sure everything the current `Closed` handler does can still run afterwards. Don't move saving work *into* the animation. Check for unsaved progress writes first.

| ms | What | Split |
|---|---|---|
| 0–200 | Storm lines sweep in from the right over the app (app visible in the gaps, inverse mask); app scales 1 → 0.98 | 6 px |
| 200–330 | Lines converge into the prism play at centre (`Camera` scale 7 → 1, reverse of OPEN) | radial 2% |
| 330–450 | The play flies back into the monitor, which fades in whole | 4 |
| 450–560 | **CRT switch-off**: the glass picture collapses vertically to a 1.5%-high white line (ease-in), the glow flares | 2 |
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
  - Full-frame moments: the breakout spike (630) and the overwhelm (1,000–1,200). The storm is motion, not on/off flashing.
  - No saturated red.
- **Memory:** back to baseline within 5 s after OPEN.

## 7. Acceptance criteria

Check each on the owner's PC and report it as pass, fail or NOT RUN.
1. **Build and tests:** `dotnet build` and `dotnet test` pass. `IntroTimeline` tests cover:
   - beat boundaries for all three versions;
   - split = 0 at each end;
   - HOLD has no spikes;
   - the compressed OPEN ≈ 930 ms;
   - the reduced mode has no motion.
2. **OPEN look:** record 1080p60. Extract frames at each `storyboard-v2/open/FRAMES.md` time with FFmpeg and put them side by side with the storyboard.
3. **Loading:**
   - With a fast catalog: usable ≤ 1,450 ms after launch, and the app is never revealed before `InitializeAsync` completes.
   - With a slow catalog (simulate a 4 s delay in Debug): the storm holds smoothly, the status line appears after 3 s of HOLD, and the reveal follows readiness within 650 ms.
4. **CLOSE:** plays once, closes within 700 ms, doesn't run on Windows sign-out or shutdown, and a second close request is instant. Progress and settings saving are unchanged.
5. **PLAYER:** the launch starts within one frame of pressing Play (log timestamps), and a failed launch cuts the stinger.
6. **Skip:** a key or click lands clean within 300 ms, in every version.
7. **Reduced motion:** with Windows animation effects off, OPEN is a 200 ms fade and CLOSE and PLAYER don't play.
8. **Unchanged paths:** `--import-handoff` and first-run are unchanged, covered by tests.
9. **DPI and size:** correct at 100%, 125%, 150% and 200%, on a second monitor, and when resized mid-animation.
10. **Software rendering:** with `RenderOptions.ProcessRenderMode = SoftwareOnly` in a debug switch, all three still render correctly, if slower.

## 8. Logo rollout (after the owner has seen `logo/final-crt/` once more)

| Where | Change |
|---|---|
| `src/EasyFlix.App/Assets/EasyFlix.ico` | Replace with `logo/final-crt/EasyFlix-CRT.ico`, keeping the name. `ApplicationIcon` points to it (VERIFIED). Check the desktop, taskbar and Alt-Tab on his PC. |
| `src/EasyFlix.App/Assets/EasyFlix.png` | Replace with `icon-256.png` after `grep -rn EasyFlix.png src`. |
| In-app logo uses | `grep -rn "EasyFlix" src --include=*.xaml` |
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
