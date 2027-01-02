# Claude Code handoff: EasyFlix OPEN, CLOSE and PLAYER animations, plus the CRT logo

**Version 4** (round 4, 2027-01-02): short, pointed crab legs replace the round-3 legs (section 2b), and a web version plays for friends who open a movie-night room link in a browser (section 2c). Version 3 (round 3) added the legs and the screen as the only light source. Version 2 (round 2) was the CRT and prism; version 1, the TV "Broadcast Punch" spec, is in git history at `5fa775a`. Read `../00-CONCLUSION.md` first.
- **Audience:** the EasyFlix Claude Code chat on the owner's Windows PC.
- **Sources of truth, in order:** this file, `IDENTITY-GUIDE.md`, `../storyboard-v4/open|close` and `../storyboard-v2/player` (frames plus `FRAMES.md`), `../logo/final-crt-crab/rig.json`, `../web/`, `../logo/final-crt/brand-geometry.json`, and the `../round-4/`, `../round-3/` and `../round-2/` reports.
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
| **OPEN** | `BrowseWindow` first render | 1,650 ms when the app is ready by 1,000 ms; otherwise it holds in the ray storm until ready | `storyboard-v4/open/` (11 frames) |
| **CLOSE** | User closes `BrowseWindow` | 650 ms | `storyboard-v4/close/` (6 frames) |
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

## 2b. Legs (round 4) and the screen as the only light (INFERRED)

### Legs (`logo/final-crt-crab/rig.json`)
The owner found the round-3 legs too cartoony and sloppy. Use only the round-4 crab legs; `logo/final-crt-legs/` is set aside.
- **Shape.** Two short legs, one at each bottom corner of the housing, like a crab's:
  - an armoured graphite **arm** rises outward from a corner mount to a high knee, with a steel spine along it;
  - a steel **blade** drops from the knee to a sharp **point** on the floor, with a magenta light edge along its lower part;
  - a small steel **barb** sticks out past each knee;
  - the joints are **hexagons** with cyan cores.
  - Draw each part as one hard polygon: no rounded pads, no pistons.
- **Solve.** Each frame, solve **two-bone IK** (formula in `rig.json`; arm 12, blade 20 in mark units), so the tips stay planted while the body moves.
  - Hips follow the body's transform (crouch, lift, tilt, squash).
  - Knees fold **outward and up**: the left knee to the left, the right one to the right. The knee stays level with or above the hip in every grounded pose, which is what makes it read as a crab.
  - Place each bone with a `RotateTransform` + `TranslateTransform`.
  - `rig.json` → `points` has the exact joints of every pose: make your unit test match them to 1e-6, and test that bones keep their length.
- **Poses** (`rig.json` → `poses`, drawn in `pose-sheet.png`):

| Pose | Values |
|---|---|
| rest | crouch 0.7 |
| stand | crouch 0 |
| nod | crouch 0.15, tilt −6° |
| anticipate | crouch 1, squash 0.4, spread 1.5 |
| jump | lift 8, feet lift 3, tilt +4° |
| land | crouch 0.85, squash 0.7, spread 2 |

- Crouch 1 lowers the body 8 units; the knees then rise well above the hips.
- **Acting on the OPEN timeline:**

| ms | Legs |
|---|---|
| 0–80 | rest |
| 80–300 | On each flicker ON step, crouch −0.05 for 2 frames (a twitch) |
| 300–420 | rest → stand on a spring (bounce 0.2, about 180 ms) |
| 380–520 | nod tilt 0 → −6° → 0 (ease-in-out) |
| 460–600 | stand → anticipate (ease-in) |
| 600–700 | anticipate → jump (ease-out); the play fires at 630 |
| 700–820 | The body keeps its jump pose while it recoils and fades with the camera move (section 4) |

- **Acting on CLOSE:**

| ms | Legs |
|---|---|
| 330–450 | jump → land with the squash; land → rest on a spring |
| 450–520 | nod +4° and back |
| 560 | Joint and blade-edge lights off, after the screen |

- **Reduced motion:** the stand pose, still.
- **PLAYER:** no legs (the monitor is not on screen).

### The screen is the only light
- **One value drives everything.** Add `ScreenBrightness` (0–1) to `IntroSample`. It drives, in the same frame:
  - the glass (flicker rect opacity and prism line opacity);
  - the **room light**;
  - the LED, joint and blade-edge lights.
  When it is 0 (every flicker OFF step, the off state, after switch-off), the room light and the joint lights are 0 too. This is the owner's "acts like a real display". Add a test that light = 0 whenever brightness = 0.
- **Room light layers**, all behind `Monitor` and above `Plate`, textures in `logo/final-crt-crab/light/`:
  - `Bloom`: a `Rectangle` filled with the light colour, `OpacityMask = ImageBrush(bloom.png)`, centred on the glass, about 3.5× the glass width. It follows the body's position and tilt.
  - `Shafts`: the same approach with `shafts.png`, about 4× the glass width, rotating slowly (10°/s) for life, at 40% of the brightness.
  - `FloorPool`: `floor-pool.png`, stretched under the tips, with a fixed Y on the floor line.
  - `Rim`: the same light colour at 30% over the housing and legs, as a second copy of the drawings with `Opacity` bound to brightness. This is the light catching the steel.
- **Light colour** (from the timeline):

| State | Colour |
|---|---|
| Flicker | `#AAC8FF` |
| On | `#9670FF` |
| Charged | `#AF5FFF` |
| Breakout | `#C85AF0` |

- **Cost:** textures scale on the GPU; set `RenderOptions.BitmapScalingMode=Linear` on them. No `BlurEffect` on the window. Cache `Bloom` and `Shafts` (`BitmapCache`).
- **Flash budget:** the flicker now lights the room, so it counts as a large-area flash. Keep the flicker ON steps to **at most 3 in any 1 s**. The pattern in section 4 has two ON steps (80 and 190 ms) and then a smooth 150 ms ramp. With the breakout spike at 630 ms, that makes exactly 3 flashes in the first second. Don't add more, and keep the overwhelm (1,000–1,200) out of that second. Don't run the room light above 0.6 during the flicker.
- **Storyboard:** `storyboard-v4/open` frames 01 (flicker ON, room lit) and 02 (flicker OFF, room black) show the rule.

## 2c. Round 4: the web version for movie-night room links (INFERRED)

**Where it fits.** The watch-together plan (`docs/superpowers/plans/2027-01-01-watch-together.md` on `build/movie-night-2027-01-01`, VERIFIED) has friends on any system join a room from the host's link in a **web player**. The OPEN intro becomes the first thing that page shows.
- Build it **with the web player's first screen, after the plan's first milestone** (a room that keeps own copies in step). It never blocks that milestone.
- It is a small module of the web player, not part of the Windows app.
- It hides the room's loading:
  - the page's script loading;
  - joining the room;
  - the 8 clock checks;
  - the waiting room;
  - getting the picture ready (the friend's own copy found, or the relay connected).

**Ready-made files** in `research/cyberpunk-identity/web/`:

| File | What it is |
|---|---|
| `rig.js` | The same leg maths as `rig.json`: `pose(params)`, `POSES`, `mix(a, b, t)`. `node rig.test.mjs` checks it against `rig.json` (VERIFIED passing) |
| `mark.svg`, `mark-off.svg` | The monitor on and off |
| `wordmark.svg` | The wordmark as outlines, so no font download is needed |
| `bloom.webp`, `shafts.webp`, `floor-pool.webp` | The glow textures as grey masks (58 KB together) |

**How to build it:**
- **Same look and the same beats as OPEN** in section 4, with the same layers as HTML elements:
  - the room light: coloured `div`s with `mask-image` set to the `.webp` masks;
  - the monitor and legs: one small inline SVG, with the leg polygons set from `rig.js`;
  - the play lines and the storm: three HTML layers of line SVGs.
- **Chromatic split without a shader:** three copies of the play and storm layers (cyan, magenta and the base) with `mix-blend-mode: screen`, moved apart by `transform`.
- **Keep it smooth while the page connects:**
  - run the big layers with WAAPI (`element.animate`) on `transform` and `opacity` only, so they stay smooth while the room's script is busy;
  - use `requestAnimationFrame` only for the small leg SVG.
  - SVG child transforms may not run on the GPU in every browser (INFERRED), so keep everything large out of SVG.
- **One brightness:**
  - give the glass, bloom, shafts, floor pool, rim and joint lights the **same opacity keyframes**, started at the same time;
  - build the lights' keyframes from the brightness keyframes in code, and test that the light is 0 wherever the brightness is 0.
- **Inline it** (markup, CSS, `rig.js`) in the web player's HTML, so it paints before anything else.
  - Budget: 15 KB gzipped for the code and SVG, plus the three masks, preloaded.
  - No sound.
- **Readiness:** hold in the storm at 1,000 ms until the friend is in the room and the picture is ready, then reveal.
  - If the host's waiting room holds the friend, reveal at most 2.5 s into the hold, into the calm "waiting to be let in" screen.
  - If the link fails (a wrong or old link, a closed room), cut to the error screen at once.
  - No flashes during the hold.
- **Skip:** any key, click or tap lands clean within 300 ms.
- **Reduced motion:** with `prefers-reduced-motion: reduce`, show a 200 ms fade of the still stand pose, with no flicker and no storm.
- **Background tabs:** in a tab that opens in the background, wait for `visibilitychange` before starting.
- **Repeats:**
  - the second join in the same tab (a `sessionStorage` flag) gets the compressed ~0.9 s version;
  - a reconnect after a dropped connection gets no intro at all.
- **Flashes:** the same 3-per-second limit and the same flicker pattern as the Windows app.
- **Not on the web:** CLOSE (a friend just closes the tab) and PLAYER (the host starts the film for everyone, so a friend's picture must never wait).
- **Browsers:** current Chrome, Edge, Firefox and Safari on macOS.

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
| 80–300 | **Flicker on**, inside the glass. `ScreenBrightness` steps: ON 0.6 at 80–150, OFF 0 at 150–190, ON 0.7 at 190–230, OFF 0 at 230–270, then a **smooth ramp** 0 → 1 over 270–420, which is not a flash. A 6%-high bright bar rolls top → bottom while ON. The power LED follows brightness | steps | 5 px, spike at 80–130; bars 2 and 5 shift ±2 units |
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
   - the reduced mode has no motion;
   - bones keep their length in every pose, and the joints match `rig.json` → `points`;
   - room light = 0 whenever screen brightness = 0.
2. **OPEN look:** record 1080p60. Extract frames at each `storyboard-v4/open/FRAMES.md` time with FFmpeg and put them side by side with the storyboard.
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
11. **Web (when the web player exists):**
    - `node rig.test.mjs` passes;
    - recorded in Chrome and Safari against `storyboard-v4/open`;
    - in DevTools with a 4× slower CPU, the storm stays smooth while the room connects;
    - no layout shift, and the room screen shows within 650 ms of being ready;
    - reduced motion, skip, the waiting-room cap, the failed link and a reconnect without an intro all behave as in section 2c.

## 8. Logo rollout (after the owner has seen `logo/final-crt-crab/` once more)

| Where | Change |
|---|---|
| `src/EasyFlix.App/Assets/EasyFlix.ico` | Replace with `logo/final-crt-crab/EasyFlix-CRT-Crab.ico` (leg-free drawing at 16–24 px), keeping the name. `ApplicationIcon` points to it (VERIFIED). Check the desktop, taskbar and Alt-Tab on his PC. |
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
