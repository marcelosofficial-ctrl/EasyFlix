# EasyFlix — Startup Ident 2.0: Design, Motion & Implementation Packet

**Status:** Implementation-ready design specification for the EasyFlix coding worker  
**Date:** 2027-01-01  
**Branch:** `research/easyflix-premium-startup-ident-2027-01-01`  
**Companion research:** [RESEARCH_PREMIUM_STARTUP_IDENT_2027-01-01.md](RESEARCH_PREMIUM_STARTUP_IDENT_2027-01-01.md)  
**Scope:** Startup-only visual design and WPF implementation. No media, catalog, CLI, installer, or release-contract changes.

---

## 1. Decision summary

The first research brief established the right direction, but it left too much room for an implementation worker to add effects without a sufficiently exact visual system. This second pass tightens the design and resolves the main implementation decisions.

**Recommended direction: Prismatic Cinema Signal 2.0.**

A recognizable EasyFlix mark is already visible on the first frame. A short spectral edge separation resolves into the mark; two restrained light ribbons converge behind it; one tiny cyan signal mote docks into the existing cyan accent; the wordmark settles into place. The sequence ends quickly and stays still while the real cached-first startup finishes.

The intended feeling is **a private cinema waking up**: premium, cinematic, quietly cyberpunk, a little playful, but not a game intro or hacker dashboard.

### Non-negotiable decisions

1. Keep the existing EasyFlix mark, silhouette, opaque backing, palette, and copy.
2. The base mark and product identity must be visible on the first painted frame. Never start from a blank screen.
3. Use native WPF XAML and Storyboards. No web animation stack, new runtime dependency, custom shader, video file, or Lottie package for this first implementation.
4. Run the ident concurrently with the existing cached-first initialization. **The animation must never delay the shell.**
5. When cached startup initialization completes, begin the existing handoff immediately. Let the overlay fade while the ident is still running, then stop and clean up the storyboard.
6. If initialization takes longer than the ident, leave a beautiful static hold. No looping decorative motion.
7. Respect the Windows animation preference. Reduced motion means a static branded overlay and no animated fade.
8. Preserve the first-run setup flow and CLI import-handoff path exactly.
9. Do not change post-startup hydration/reconciliation timing or wait for those background tasks before showing the shell.
10. Do not claim visual/runtime verification until the app has actually been run on Windows and a recording reviewed.

---

## 2. Fresh source inspection: important lifecycle details

The previous brief described the architecture accurately at a high level. This pass rechecked the exact source at research commit `7021f757ddf701f406e31ab369b623cb9333585d` (whose parent is the inspected `main` head `a567b94efe35eec44cd2e7f29eed96acf7d13681`).

### Relevant files

- `src/EasyFlix.App/BrowseWindow.xaml` — current `StartupOverlay` composition.
- `src/EasyFlix.App/BrowseWindow.xaml.cs` — `BrowseWindow_ContentRendered` lifecycle.
- `src/EasyFlix.App/ViewModels/BrowseViewModel.cs` — cached initialization, status text, hydration and reconciliation.
- `src/EasyFlix.App/App.xaml.cs` — GUI, first-run and CLI launch routing.
- `src/EasyFlix.App/EasyFlix.App.csproj` — `.NET 10`, WPF, Windows target and current package dependencies.
- `docs/DESIGN_DNA.md` — canonical design and motion rules.
- `docs/STARTUP_PERFORMANCE_1.4.md` — cached-first startup constraints.

### What the current code actually does

The normal GUI path creates `BrowseWindow`. Its `ContentRendered` handler is guarded by `_startupInitialized`, yields to `DispatcherPriority.Background`, awaits `_viewModel.InitializeAsync()`, starts the hero timer, then fades `StartupOverlay` over 240 ms. When the fade completes it collapses the overlay and removes the overlay opacity animation.

Only **after** that handoff does it queue:
- `HydratePersonalizedStartupAsync()`
- `ReconcileAfterStartupAsync()`

The view-model's `InitializeAsync()` initializes the catalog store and loads the non-personalized catalog view. It then sets the status to **“Ready from local cache. Loading personalized rows in the background...”**. Reconciliation has its own later delay and background/local work.

**Implementation consequence:** do not wait for personalized hydration, reconciliation, media-root scanning, metadata work, or the hero timer before fading the overlay. The ident's completion is not a readiness signal. The existing cached-first initialization remains the readiness signal.

### Two details the first brief did not call out strongly enough

**A. The current progress bar loops indefinitely.**  
The existing XAML contains an indeterminate 3 px `ProgressBar`. That is a framework loading animation, not a measured percentage, but it conflicts with the refined “one-shot ident, then stillness” art direction. Replace it with a quiet static status line such as **“Opening your local library…”**. Do not substitute another perpetual spinner or pulsing dot. This is a visual change only; it must not become a new readiness dependency.

**B. First-run setup precedes BrowseWindow.**  
`App_Startup` shows `FirstRunWindow` modally when source roots are empty, then constructs and shows `BrowseWindow`. Keep this behavior. Do not make the ident appear behind, before, or instead of first-run setup as part of this task. The startup ident belongs to the normal BrowseWindow launch path after setup has been completed.

The CLI import-handoff route exits before constructing the normal GUI. Keep the ident out of CLI/automation launches.

---

## 3. Art direction: one recommended design, two controlled alternatives

The original “Prismatic Cinema Signal” idea is retained, but simplified into a more disciplined visual grammar. Use no more than **three moving visual groups at once**.

### A. Prismatic Cinema Signal 2.0 — recommended

**Composition**
- Full-bleed canvas: existing `#05060A`.
- A broad, extremely low-opacity violet/blue light well sits behind the centered mark. It should be felt more than seen.
- The existing 112×112 mark remains the focal point, with its opaque `#080A10` backing and violet frame.
- The play glyph remains crisp white. Two low-opacity colored echoes sit behind it briefly, not over the entire screen.
- Two fine spectral ribbons pass behind the mark and converge toward its center. One is violet-led, the other cyan-led; magenta is only a tiny refractive accent.
- The existing cyan dot becomes the destination for a single 3–4 px signal mote. The mote travels one short curved path and docks once. No orbit, bounce, or repeat.
- “EasyFlix” resolves with a short upward settle. The existing tagline follows quietly.
- A short, narrow highlight may cross the mark once if it improves the final render; it is optional and must be removed if it looks like a generic lens flare.

**Why this wins**
- The central mark stays recognizable.
- Spectral light gives a subtle cinema/streaming cue without copying Netflix's composition.
- The chromatic split satisfies the cyberpunk brief but remains controlled.
- The one-pass mote gives the requested cute detail without adding a character or mascot.
- Every visual element has a role and a clear stop state.

### B. Cinema Gate — elegant fallback

Two thin, incomplete aperture arcs open behind the mark, then settle into a faint halo. The wordmark appears with a short opacity/translate transition. No mote and no RGB split.

Choose this if Option A feels too busy or if the mark's small size makes the spectral ribbons hard to read. It is the safest premium/cinematic fallback.

### C. Signal Bloom — reduced-motion / simplest fallback

Static mark, restrained radial glow, crisp wordmark and tagline. No moving ribbons, mote, or chromatic echoes. This is the intentional composition for users who have Windows animations disabled; it must not look like a broken or incomplete version.

### Direction comparison

| Criterion | A: Prismatic Signal | B: Cinema Gate | C: Signal Bloom |
|---|---|---|---|
| Fits requested cyberpunk/cinema mood | High | Medium | Low–medium |
| Preserves EasyFlix identity | High | High | High |
| Cute micro-detail | One signal mote | None | None |
| Chromatic-aberration moment | Brief, localized | None | None |
| WPF implementation risk | Low–medium | Low | Very low |
| Visual clutter risk | Medium if overdone | Low | Very low |
| Reduced-motion suitability | Animated only when allowed | Animated only when allowed | Excellent |

**Owner-review recommendation:** implement A first, but keep B's restraint as the quality bar. If the animation looks “busy” at normal playback speed, remove effects in this order: optional glint, excess ribbon, then mote. Do not increase brightness or add more particles to compensate.

---

## 4. Exact choreography and timing

Target sequence: approximately **720 ms** from storyboard start to settled composition. This is a design target, not a minimum splash duration.

| Time | Element | Action | Implementation notes |
|---:|---|---|---|
| 0 ms | Base composition | Mark, product name, tagline and background already exist in their intentional first-frame positions. | No blank frame, no whole-overlay fade-in. |
| 0–220 ms | Light well | Opacity rises subtly; scale settles from about 0.96 to 1.00. | One radial gradient/ellipse; no large BlurEffect. |
| 60–250 ms | Spectral echo | Cyan and magenta copies of the play glyph briefly appear about 1–2 device-independent pixels apart, then converge to zero offset and zero opacity. | Keep behind the canonical white glyph; clip to the glyph silhouette if practical. |
| 150–430 ms | Light ribbons | Two thin paths translate inward behind the mark and fade to a quiet halo. | Opacity + TranslateTransform only; no layout changes. |
| 300–500 ms | Signal mote | A 3–4 px cyan mote follows one short, curved 12–20 px path and docks at the existing cyan dot. | One pass; no repeat, no bounce, no long orbit. |
| 300–560 ms | Wordmark | “EasyFlix” moves upward roughly 3–4 px and brightens gently from about 0.82 to 1.00 opacity. | It is already legible on frame one; this is a settle, not a delayed reveal. Do not animate individual letters. |
| 400–620 ms | Tagline | Tagline remains visible from frame one and brightens subtly from about 0.78 to 1.00 opacity. | Keep it secondary and readable; do not hide the product identity on the first frame. |
| 620–720 ms | Final settle | All motion ends; the static composition remains. | No perpetual animation. |
| On readiness | Handoff | Existing overlay fade begins immediately. | 200–240 ms only when Windows animation preference allows it. |

### Timing principles

- Use short, purposeful easing. The mark itself should not bounce, rotate, wobble, or scale dramatically.
- The RGB echo should be visible long enough to register, but never long enough to make the logo look broken.
- Use asymmetrical ribbon paths and slightly offset start times; perfect simultaneous mirrored movement looks like a template.
- Avoid a typewriter effect or per-letter stagger.
- The final hold is static, not an idle loop.
- If the shell is ready at 180 ms, fade the overlay immediately; do not wait until 720 ms.
- If the shell takes 4 seconds, finish the 720 ms ident and hold the static composition for the remaining time.

### Motion budget

- Maximum of 3 simultaneously animated groups: (1) mark/light-well/spectral-echo group, (2) ribbon/mote group, and (3) wordmark/tagline group.
- No more than 2 spectral echoes.
- Exactly 2 main ribbons.
- At most 1 mote.
- At most 1 optional glint.
- No continuously animated element after the initial sequence.
- No repeated storyboard, timer, frame polling, or per-frame code-behind updates.

---

## 5. Palette, typography and optical rules

Use the existing project tokens:

| Role | Value | Rule |
|---|---|---|
| Canvas | `#05060A` | Dominant field |
| Mark backing | `#080A10` | Keep opaque |
| Supporting violet | `#5B55C8` | Deep halo / inner ribbon |
| Primary violet | `#7B6CFF` | Frame / main energy |
| Cyan | `#35D3FF` | Mote / signal edge |
| Primary text | `#F8FAFF` | Wordmark |
| Secondary text | `#C7D0DD` | Only if a second text tier is needed |
| Muted text | `#8E9AAD` | Tagline / quiet status |
| Proposed magenta | `#FF4FD8` | Transient optical accent only; not a new global brand token |

Magenta is not an existing EasyFlix design token. Keep it at low opacity, limited to the glyph echo or a very small ribbon edge, and never use it for primary text, borders, buttons, or the whole background.

### Optical discipline

- The play glyph must be sharp at rest.
- The RGB echo is a local visual illusion, not a full-screen chromatic filter.
- Do not blur the actual mark or text.
- Avoid neon outlines around every shape.
- Avoid hard white flares, starbursts, scanlines, random speckles, grain overlays, telemetry, grid lines, HUD labels, and fake diagnostic numbers.
- The mark should still read at 112×112 and at 100% display scaling.
- Keep the center composition balanced if Windows text scaling or font fallback changes the measured text height.
- Keep tagline contrast comfortably readable against `#05060A`; verify contrast rather than relying on visual intuition.

---

## 6. Native WPF implementation plan

### Recommended structure

Keep the implementation local to the existing startup surface. A dedicated `StartupIdent.xaml` UserControl is acceptable only if it makes storyboard ownership and cleanup materially clearer; do not create a new general animation framework for one splash.

A good first implementation is:
- XAML declares the mark, echoes, ribbons, mote, wordmark, tagline and static status.
- Named transforms are used only for elements animated from code or targeted by Storyboards.
- A single controllable Storyboard owns the one-shot ident.
- `BrowseWindow` owns the startup readiness/handoff decision because it already owns `ContentRendered` and `StartupOverlay`.
- No ViewModel/business logic is added for decorative animation.

### Use these WPF primitives

- `Storyboard`
- `DoubleAnimation` / keyframe animations
- `QuadraticEase` or `CubicEase` with a controlled ease-out
- `TranslateTransform`
- Small `ScaleTransform` changes
- `Opacity`
- `Path`, `Ellipse`, `Polygon`, `Rectangle`
- `LinearGradientBrush` and `RadialGradientBrush`
- `Clip` only when needed to keep echoes/ribbons inside a silhouette

Prefer transform and opacity animation. Do not animate `Width`, `Height`, `Margin`, grid definitions, or other layout-affecting properties for the ident. Keep the visual tree shallow.

### Avoid these unless a measured prototype proves they are necessary

- `BlurEffect` on large areas or the full screen.
- Heavy `DropShadowEffect` or multiple stacked shadows.
- `OpacityMask` over large surfaces.
- A custom pixel shader / `ShaderEffect`.
- WPF/WinUI Composition interop.
- LottieSharp or SkiaSharp just to animate this logo.
- A video/GIF splash asset.
- `DispatcherTimer`, `CompositionTarget.Rendering`, or manual per-frame property updates.

The chosen composition should be achievable with simple vector shapes and gradients. If it cannot, simplify the artwork before adding a rendering dependency.

### Static resource and rendering hygiene

- Use shared `StaticResource` brushes where appropriate.
- Freeze immutable Freezable resources where practical and safe.
- Avoid creating dozens of independent brushes/geometries in code-behind.
- Use vector geometry so DPI scaling stays crisp.
- Use `SnapsToDevicePixels` / layout rounding selectively for hard-edged frame details, not as a blanket fix for every antialiasing issue.
- Do not introduce a new NuGet package for the ident.

---

## 7. Lifecycle integration: exact behavioral contract

This is the most important engineering section.

### Required sequence

1. `BrowseWindow` renders its first branded frame.
2. Existing `ContentRendered` guard prevents duplicate startup execution.
3. Existing dispatcher yield remains in place.
4. If Windows client-area animations are enabled, start the one-shot ident storyboard.
5. Immediately continue the existing `_viewModel.InitializeAsync()` path; do not await storyboard completion.
6. When cached initialization completes, start the existing hero timer and begin overlay handoff immediately.
7. If animations are enabled, run the existing approximately 240 ms overlay fade. The ident may continue underneath the fading overlay.
8. On fade completion, stop the storyboard, remove its clocks/handlers, collapse the overlay and disable hit testing exactly as the existing code does.
9. Queue `HydratePersonalizedStartupAsync()` and `ReconcileAfterStartupAsync()` at their existing priority and timing. Do not wait for them before showing the shell.
10. If initialization takes longer than the storyboard, the ident remains at its final static state until step 6.
11. On window close or an initialization failure path, stop/clean up the storyboard. Do not leave clocks or event handlers attached.

### Reduced-motion behavior

WPF is not a browser. Do not copy the skill's CSS `prefers-reduced-motion` snippet into this project.

Use the Windows/WPF client-area animation preference (for example, verify `SystemParameters.ClientAreaAnimation` against the .NET 10 target) as the primary startup decision:
- **Animations enabled:** run the one-shot ident and the existing short fade.
- **Animations disabled:** show the final static branded composition immediately; after cached initialization completes, collapse the overlay without an animated fade.

If the application already has a supported motion preference, respect it too. Do not invent a new settings page or a global preference architecture solely for this splash.

High-contrast behavior should also be checked. If the existing app theme cannot guarantee the system's requested contrast, prefer the simple static high-contrast-safe composition over translucent spectral layers.

### Suggested control flow (illustrative, not a drop-in patch)

```csharp
await Dispatcher.Yield(DispatcherPriority.Background);

var animationsAllowed = SystemParameters.ClientAreaAnimation;

if (animationsAllowed)
    BeginStartupIdentStoryboard();

try
{
    await _viewModel.InitializeAsync();
    _heroTimer.Start();

    if (animationsAllowed)
        BeginExistingOverlayFade();
    else
        CompleteStartupOverlayImmediately();

    QueueExistingPersonalizedHydrationAndReconciliation();
}
catch
{
    StopStartupIdentStoryboard();
    // Preserve/implement an explicit startup failure path.
    // Never swallow the exception or silently expose an unusable shell.
    throw;
}
```

Important: preserve the existing exception/error policy rather than blindly copying this pseudocode. The current handler is `async void`; inspect how startup failures are surfaced before changing it. Do not add a catch-and-rethrow merely for appearance, and do not swallow the exception. If a visible startup-failure state is needed, treat it as a separate, explicit reliability change with its own test. Do not let the animation hide a failure or turn a real initialization failure into a fake successful startup.

### Storyboard cleanup requirements

- Use one controllable storyboard instance/owner.
- Stop it when the overlay handoff completes.
- Stop it when the window closes.
- Remove event handlers or use a single completion handler that is detached after use.
- Ensure repeated/duplicate `ContentRendered` events cannot start another timeline.
- Do not keep an animation clock alive after `StartupOverlay` is collapsed.
- Avoid `RepeatBehavior="Forever"` and `AutoReverse="True"` for decorative elements.

### What must remain untouched

- `_startupInitialized` guard.
- First-paint dispatcher yield.
- `_viewModel.InitializeAsync()` as the shell-readiness signal.
- Cached-first catalog behavior.
- Background hydration and reconciliation scheduling.
- First-run setup modal in `App_Startup`.
- CLI import-handoff early exit.
- Hero timer behavior other than starting it at its existing readiness point.
- Catalog, filesystem, metadata, media-intake and release contracts.

---

## 8. Loading copy: remove the generic loop, keep the meaning

The current indeterminate `ProgressBar` loops while startup is active. For this specific design, replace it with a static, quiet status line:

**Opening your local library…**

Keep the existing tagline:

**Your library, local first.**

The status line is not a percentage and does not pretend to measure completion. It communicates what the app is doing. When cached initialization completes, the overlay fades; no need to animate the status line or replace it with a fake “100%”.

If the worker decides to retain the indeterminate ProgressBar for a measured usability reason, it must be explicitly documented as the one allowed continuous loading indicator and must stop at handoff. The preferred design is the static status line because the ident already supplies the startup feedback.

---

## 9. Skill and tool research — updated verdict

### UI UX Pro Max: verified useful, but not an animation engine

I inspected the upstream repository, MIT license, current Claude skill file and WPF stack data rather than relying only on the README.

- Repository: [nextlevelbuilder/ui-ux-pro-max-skill](https://github.com/nextlevelbuilder/ui-ux-pro-max-skill)
- Reviewed upstream revision: `c5bf3c9af7498dd38ffc0cf74b3c244208d42ea6`
- Claude skill: [`.claude/skills/ui-ux-pro-max/SKILL.md`](https://github.com/nextlevelbuilder/ui-ux-pro-max-skill/blob/c5bf3c9af7498dd38ffc0cf74b3c244208d42ea6/.claude/skills/ui-ux-pro-max/SKILL.md)
- WPF stack rules: [`wpf.csv`](https://github.com/nextlevelbuilder/ui-ux-pro-max-skill/blob/c5bf3c9af7498dd38ffc0cf74b3c244208d42ea6/src/ui-ux-pro-max/data/stacks/wpf.csv)
- License: MIT.

The upstream README advertises design intelligence across 23 stacks and 141 UX guidelines. The WPF stack file contains concrete guidance on XAML, naming, resource dictionaries, static resources, Freezable objects, async/threading, accessibility, DPI and UI automation. Its UX data also contains relevant general principles:
- limit a view to one or two key animated elements where possible;
- duration depends on distance, complexity, platform and context, not one universal number;
- honor reduced-motion preferences;
- avoid infinite decorative animation;
- use transforms and opacity where applicable;
- cancel/interruption must still leave the correct final state.

**Verdict:** use it as a secondary design/accessibility/stack checklist if it is not already installed. It is not a dedicated WPF motion-design tool. Its GSAP presets and CSS `prefers-reduced-motion` examples are web guidance and must not be used as WPF implementation instructions.

**Install policy:** first inspect Claude's existing skill inventory. Do not install a duplicate. If absent and project policy permits, prefer project-scoped installation:
```text
/plugin marketplace add nextlevelbuilder/ui-ux-pro-max-skill
/plugin install ui-ux-pro-max@ui-ux-pro-max-skill
```
The upstream CLI also documents `uipro init --ai claude`. Do not use `--global` for this task. Review what the installer will write before accepting it. The skill itself does not authorize unrelated changes.

### FlaUI: useful for smoke tests, not visual judgement

[FlaUI](https://github.com/FlaUI/FlaUI) wraps Microsoft UI Automation and supports WPF. Use it if the project already has a suitable test harness or if a small, isolated UI smoke test is justified. It can help verify:
- the application launches;
- the expected window appears;
- the overlay eventually disappears;
- controls are exposed with usable automation properties;
- no startup interaction is permanently blocked.

It cannot determine whether the animation looks premium, whether the mote is cute rather than distracting, or whether the RGB split feels tasteful. Human video review remains mandatory. Do not add FlaUI as a production dependency.

### Tools that do not belong in this WPF implementation

| Tool / technology | Decision | Reason |
|---|---|---|
| WPF Storyboards | Use | Native to the existing runtime and adequate for this short sequence. |
| Visual Studio / .NET 10 SDK | Use | Build and run the actual Windows app. |
| Windows UI Automation / Inspect.exe | Use when diagnosing | Check accessible tree, focus and automation properties. |
| FlaUI | Optional test dependency | WPF smoke testing, not aesthetic review. |
| PerfView / Visual Studio Profiler | Conditional | Use only if a measured startup or frame-pacing issue appears. |
| Chrome DevTools MCP | Not for this splash | The UI is WPF XAML, not Chromium. Keep it for the website project. |
| Playwright | Not for this splash | Browser automation cannot validate native WPF rendering. |
| GSAP / Framer Motion / Motion for React | Reject | Wrong runtime; web-oriented. |
| Three.js / React Three Fiber | Reject | No need for web 3D or a second rendering stack. |
| LottieSharp / SkiaSharp | Hold | Extra runtime/deployment complexity is not justified for this simple mark. |
| Windows Composition interop | Hold | Only revisit if native WPF is measured to be insufficient. |
| Custom shader | Reject for v1 | Overengineering and hardware/fallback risk for a localized 1–2 px accent. |

No third-party ChatGPT plugin is required. The high-value work happens in Claude's project skills, native WPF, Windows testing, and GitHub.

---

## 10. Verification plan

### Build and behavior

- [ ] Build the app in Release on Windows with the .NET 10 SDK.
- [ ] Launch the normal GUI path with an existing configured library.
- [ ] Verify the first frame is branded and never blank/white.
- [ ] Verify initialization starts without waiting for the storyboard.
- [ ] Force/observe a fast cached initialization: overlay must fade immediately, not wait for the ident duration.
- [ ] Observe a slower initialization: ident plays once, then stays static.
- [ ] Verify the shell appears as soon as `InitializeAsync()` completes.
- [ ] Verify hydration/reconciliation continue after handoff as before.
- [ ] Verify no new minimum splash duration exists.
- [ ] Verify Windows animations disabled: static overlay, immediate collapse on readiness.
- [ ] Verify first-run configuration still appears before BrowseWindow.
- [ ] Verify `--import-handoff` does not show the ident or create a normal GUI window.
- [ ] Verify close-during-startup and initialization-failure cleanup.
- [ ] Verify the existing 1.4.0 public startup/performance behavior is not regressed.

### Visual QA

Capture a real Windows recording and stills at:
1. first painted frame;
2. peak chromatic echo;
3. ribbon convergence;
4. mote docking;
5. wordmark/tagline resolved;
6. final static hold;
7. overlay-to-shell handoff.

Review at normal speed first, then frame-by-frame. A design that only looks impressive when paused is not successful.

Test at:
- 100%, 125%, 150% and 200% display scaling;
- small laptop viewport and the normal 1360×860 window;
- integrated/modest GPU if available;
- Windows animation preference on and off;
- high-contrast mode if supported by the current app theme.

Look for:
- no black/white flash;
- no flicker or harsh single-frame flash;
- no clipped or aliased mark;
- no blurry text;
- no ribbons passing over the white glyph;
- no motion that looks like a loading spinner;
- no sudden hard cut when the overlay disappears;
- no animation still running after the overlay collapses.

### Performance and startup measurement

Record at least:
- process start to first visible branded frame;
- first frame to `InitializeAsync()` completion;
- time from initialization completion to usable shell;
- cold-start and warm-start observations;
- whether the animation itself changes time-to-usable-shell.

The key acceptance condition is that **time-to-usable-shell must not increase because of the ident**. Do not use the animation duration as a minimum display duration. If a visual effect causes measurable startup/rendering regression, remove it.

### Human sign-off

Before calling the ident finished, the owner should review the actual recording and approve the selected art direction. A successful build or UI automation run does not prove the animation looks good.

---

## 11. Implementation order for Claude

Use one primary writer. Do not parallelize multiple agents editing the same XAML/code-behind files.

1. Refresh the live branch and HEAD. Read the README, Design DNA, startup performance note, this packet and the companion research brief.
2. Inspect the current local skills inventory and project instructions. If UI UX Pro Max is already present, use it. If absent, evaluate the project-scoped install described above; do not globally install it.
3. Inspect the current startup overlay, the mark asset and the complete startup lifecycle again before editing. Check for owner/Claude changes made after this research commit.
4. Make three quick static keyframe compositions (A/B/C) using the existing mark and palette. Compare them at normal 112×112 mark size, not only zoomed in.
5. Implement A with the motion budget in this packet. Keep the first frame fully composed and visible.
6. Integrate the storyboard with the existing readiness handoff. Start initialization immediately; never await the animation.
7. Replace the looping progress bar with the static status line unless the worker can justify retaining it.
8. Add reduced-motion behavior and cleanup.
9. Build, run, capture, inspect and revise. Do not claim Windows verification without actual Windows runtime evidence.
10. Update the project docs with the final implementation, actual timings, tested Windows settings, evidence locations and rollback instructions.
11. Report exact changed files, build/test results, visual review evidence, and anything not verified.

### Scope boundaries

This packet authorizes the startup ident design and its WPF implementation only. It does not authorize:
- media file movement, renaming, deletion, remuxing or recompression;
- catalog schema or media-intake contract changes;
- CLI import-handoff changes;
- installer/release/publishing changes;
- runtime cloud or LLM dependencies;
- copying Netflix branding, logo, exact sequence or audio;
- unrelated UI redesign;
- broad project-wide design-system replacement;
- global Claude configuration changes without separate approval.

---

## 12. Source register

### EasyFlix source of truth

- [EasyFlix Design DNA](DESIGN_DNA.md)
- [EasyFlix 1.4 startup performance](STARTUP_PERFORMANCE_1.4.md)
- [Companion premium startup ident research](RESEARCH_PREMIUM_STARTUP_IDENT_2027-01-01.md)
- Source inspection commit: `7021f757ddf701f406e31ab369b623cb9333585d`

### Official platform/framework sources

- [WPF Application Startup Time](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/application-startup-time) — cold vs warm startup, first UI, splash screen and startup profiling.
- [WPF Animation Overview](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/graphics-multimedia/animation-overview) — native Storyboard/property animation system.
- [WPF Storyboards Overview](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/graphics-multimedia/storyboards-overview) — storyboard lifecycle and targeting.
- [WPF Property Animation Techniques](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/graphics-multimedia/property-animation-techniques-overview) — supported animation techniques.
- [Optimizing WPF Application Performance](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/optimizing-wpf-application-performance) — measure before adding rendering complexity.
- [WPF SystemParameters.ClientAreaAnimation](https://learn.microsoft.com/en-us/dotnet/api/system.windows.systemparameters.clientareaanimation) — check the Windows client-area animation preference before starting the ident or fading the overlay.\n- [Windows Animations and Transitions Guidance](https://learn.microsoft.com/en-us/windows/win32/uxguide/vis-animations) — brief, responsive motion; avoid flashing; respect the system's unnecessary-animation preference.
- [Microsoft UI Automation Overview](https://learn.microsoft.com/en-us/dotnet/framework/ui-automation/ui-automation-overview) — accessibility and automation foundation.

### Independent project/tool sources

- [UI UX Pro Max](https://github.com/nextlevelbuilder/ui-ux-pro-max-skill) — MIT; reviewed WPF stack guidance and UX motion principles.
- [FlaUI](https://github.com/FlaUI/FlaUI) — native Windows UI Automation library with WPF support.

### Design inspiration

- [Netflix ident announcement](https://about.netflix.com/en/news/your-new-netflix-ident-animation-cue-netflix-sound)
- [Imaginary Forces — Netflix Originals](https://imaginaryforces.com/project/netflix-originals)
- [Apple Human Interface Guidelines — Motion](https://developer.apple.com/design/human-interface-guidelines/motion)
- [Microsoft Motion in Windows](https://learn.microsoft.com/en-us/windows/apps/design/motion/)

**Research honesty:** public references explain design principles and framework capabilities; they do not reveal Netflix's private production files or Apple's proprietary implementation. The EasyFlix sequence must remain an original design. The exact visual quality, timing and performance can only be confirmed by running and reviewing the native Windows application.
