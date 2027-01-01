# Pass 2: intro animation research and the chosen sequence

Date: 2027-01-01. The full sourced research (about 30 sources) is in `research-intro.md` in this folder. Tags follow Pass 1.

## What the research says

| # | Finding | Tag | Consequence |
|---|---|---|---|
| 1 | The best idents share one physical idea and an anticipation → hit → settle shape. Netflix 2019 (Imaginary Forces) is coloured light beams converging. Max pulls back through its logo. Apple TV shot real glass. PlayStation's startup follows "beginning, build, pause, release". | VERIFIED §1 | Our physical idea is a **CRT emitting rays**. Every beat comes from it: power on, charge, launch, fly through the rays, open into the app. |
| 2 | Studio idents (Netflix, Max) run in a cinema or on a TV. App launches must respect the user's time. Xbox cut its boot animation from 9 s to 4 s (secondary source). NN/g: 0.1 s feels instant, 1 s keeps the flow of thought, 10 s loses attention. | VERIFIED / secondary §1, §6 | Full intro **2.2 s**, interactive from **1.35 s**, skippable on any input. Later launches the same day: **0.9 s**. |
| 3 | A reveal through rays is a **traveling luma matte**. It feels seamless when the motion never stops, speeds match at the handoff, and the matte grows past the frame edge. Apple's WWDC25 Liquid Glass guidance: materialize by ramping refraction, rather than fading. | VERIFIED §2, §4 | The app is shown *inside* the ray bars, the bars widen past the window edge, and the app scales 104% → 100% at the same speed. |
| 4 | Heavy glitch stays premium when it is motivated by an event, comes in 2–4 frame bursts, keeps a clean structure underneath and settles to zero. WCAG 2.3.1: no more than **3 flashes in any 1 s**, plus red-flash rules. | Rules INFERRED; WCAG VERIFIED §3 | Spikes only at power on, launch and pass-through. The single bright frame is the punch-through. Magenta, not red. The last 300 ms are clean. |
| 5 | God rays and light streaks in 2D are additive stretched gradients or radial blur toward the light. GPU Gems notes that a radial blur needs shader model 3.0. | VERIFIED §5 | Use layered bars and tinted copies, not a radial-blur shader. This stays inside WPF's safe path. |
| 6 | WPF facts: software rendering supports only PS 2.0. `BitmapCache` survives parent transforms and opacity. `VisualBrush`/`DrawingBrush` re-render each frame unless cached. Avoid a large `RadialGradientBrush`. `CompositionTarget.Rendering` can fire more than once per frame. `D3DImage` is costly. | VERIFIED §7 | Build XAML-first with vector layers, with one optional ps_2_0 shader. Drive everything from one elapsed-time clock. |

## Sequences considered

All are INFERRED designs. The details are in `research-intro.md` §8.

| Option | Length | Idea | Verdict |
|---|---|---|---|
| **A · Broadcast Punch** | 2,200 ms (RM 400 ms) | The owner's brief, literally: power on → charge → launch → pass-through → zoom into rays → app inside the rays → spread → clean. | **Chosen.** It is his concept. |
| B · Signal Lock | 1,600 ms (RM 300 ms) | The TV "tunes in" with glitch and locks, then fires. | Kept as the fallback if A feels long on a real PC. |
| C · Repeat Launch | 900 ms (RM 200 ms) | Fires straight away, through the rays, settles. | **Used for second and later launches the same day**, so the long version doesn't become a chore. |

## The storyboard

See `storyboard/`. There are 9 frames from 0 to 2,200 ms, rendered with the same recipes the build will use (additive cyan/magenta fringes, row tears, ray-bar matte) over a real EasyFlix screenshot. `storyboard/FRAMES.md` lists what happens at each frame. These are stills, not the animation. The owner's Claude Code chat animates it.

| Time | Beat | Colour split / glitch |
|---|---|---|
| 0 | Cold open: TV and wordmark, screen dim | 0 |
| 120 | Power on: a CRT line opens | spike 6 px, 3 frames |
| 420 | Charge: rays light inside the screen, steel highlight sweeps | 4 → 10 px, rows slip |
| 580 | Launch: the play button flies at the camera, ghost trail | spike 32 px, block glitch |
| 760 | Pass-through: the rays fill the frame | radial 3%, row tears |
| 1,050 | Zoom into rays: speed lines, one VHS band | radial 2–4% |
| 1,330 | Punch-through: the app shows inside the rays | edge fringes 12 px (the bright frame) |
| 1,650 | Spread: rays past the edges, app 104% → 100% | 3 px, no spikes |
| 2,200 | Handoff: clean app | 0 |

## Tension with the startup packet, and the resolution

The research packet (branch `research/easyflix-premium-startup-ident-2027-01-01`, `a6b7d5e`) asks for no minimum splash and an immediate handoff. The owner now asks for a 2.2 s spectacle. Resolution, INFERRED, in the Pass 4 handoff:
- The brand is on frame one.
- The first beats play while data loads.
- The reveal starts when the app is ready, or at the end of "charge", whichever is later. The reveal adds at most about 1.6 s after readiness, and input works from the punch-through.
- Any click or key skips to the clean state.
- The short 0.9 s version is used for later launches that day.
- If data is slow, the TV holds still with the status line. It never loops.

## Open questions

1. Is 2.2 s right on his PC, or should B (1.6 s) be the default? This can only be judged on a real Windows recording. NOT RUN.
2. Sound is optional and off in the first build. A synthesized "ta-dum" generator already exists (`tools/make-boot-sound.mjs` on DevRelay-Missions `prep/easyflix-boot-animation`).
