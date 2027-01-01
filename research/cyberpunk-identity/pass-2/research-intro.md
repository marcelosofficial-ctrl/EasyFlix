# EasyFlix intro research: CRT TV + chromatic-aberration rays

Date: 2027-01-01. Scope: research only, for Claude Code to build in WPF (.NET 10).
Tags: **VERIFIED** = read on the linked page during this pass. **INFERRED** = my reasoning, not stated by a source. **UNKNOWN** = not found or not checked. Where a fetched page did not contain a fact I expected, that is stated, not filled in.

Palette reminder (from brief): bg #05060A, white #F8FAFF, cyan #35D3FF, violet #7B6CFF, magenta #FF4FD8 (motion only).

---

## 1. What makes intros feel expensive

### 1.1 Case notes

| Example | What the primary/closest source says | Tag | Source |
|---|---|---|---|
| Netflix Originals ident (2019) | Made by Imaginary Forces with Netflix's brand team. Described as "beams of colored light" travelling through space and converging to form the logo. Theatrical version premiered in Venice before *Roma*; theatrical score by Hans Zimmer. Later expanded to precede all Netflix original content. No durations given. | VERIFIED | https://imaginaryforces.com/project/netflix-originals |
| Netflix ident (Netflix's own announcement) | Debuted 1 Feb 2019 on *Russian Doll* and *Velvet Buzzsaw*; plays at the start of each episode of an original; "the Netflix symbol breaks out into an array of colors"; darker background replaced red-on-white "to set a cinematic mood"; the familiar sound was kept. No durations. | VERIFIED | http://about.netflix.com/en/news/your-new-netflix-ident-animation-cue-netflix-sound |
| Netflix ident duration | Not stated on either page above. Commonly cited as a few seconds for the episode version; I did not verify a number. | UNKNOWN | — |
| Max (2023, DixonBaxi) | Intro opens with a "bold singular move", then pulls back **through the logo**; "the whole experience is contained within Max." Sonic identity (with Zelig): subtle cues (audience whispers, clapperboard, director's cue) lead into **three heartbeats**; structure = three anticipatory beats, vast potential, optimistic finish. Central device "The Spotlight", derived from the logo's bullseye. No durations. | VERIFIED | https://www.designweek.co.uk/issues/17-april-21-april-2023/dixonbaxi-max-identity/ |
| Apple TV (2025 rebrand) | With TBWA\Media Arts Lab; visuals made **practically from real glass, shot in-camera**; sonic logo by FINNEAS; a **five-second show open** plus a longer cinematic version for Apple Original Films. | VERIFIED | https://9to5mac.com/2025/11/06/apple-tvs-colorful-new-intro-was-created-with-real-glass-and-practical-effects/ |
| PlayStation startup lineage | Original logo by Manabu Sakamoto; Takafumi Fujisawa designed the startup as a "motion logo", wanting it to feel "like walking into a cinema". Lasts only seconds, structured as **beginning, build, pause, release**. The sound originally doubled as a hardware/disc-read check (looped on fault). Each generation through PS5 keeps "an authored beginning". | VERIFIED | https://www.creativebloq.com/news/how-playstation-nailed-its-iconic-startup-screen |
| Xbox Series boot (update) | Secondary report: cold start "roughly 12 seconds to 7"; animation cut "from 9 seconds to just 4", using the new glassy logo and a softer sound. Secondary source (not Microsoft); date of the update not confirmed here. | VERIFIED (secondary) | https://www.gadgetreview.com/xbox-series-x-gets-slicker-boot-animation-that-actually-loads-faster |
| Cyberpunk: Edgerunners OP (Studio Trigger) | Song "This Fffire" (Franz Ferdinand); psychedelic colours typical of Imaishi's work; credited OP. The page does not mention glitch effects or length. | VERIFIED | https://www.siliconera.com/trigger-reveals-cyberpunk-edgerunners-opening/ |
| Nintendo Switch "click", Steam Deck boot, Arc, Raycast, Figma, Linear, Cyberpunk 2077 boot, Riot Client, Battle.net | Not researched to primary sources in this pass (call budget). Treat any numbers for these as unverified. | UNKNOWN | — |

### 1.2 Patterns that recur (INFERRED from the cases above)

1. **One idea, one move.** Netflix = light converging into the N then splitting into colour; Max = one bold move then pull back through the logo; Apple TV = real glass refraction. Each is one physical metaphor, not a montage. (INFERRED)
2. **Anticipation → hit → settle → handoff** is explicit in PlayStation's "beginning, build, pause, release" and Max's "three anticipatory beats … optimistic finish". (VERIFIED wording, INFERRED generalisation)
3. **Physicality sells price.** Apple shooting real glass, Netflix using light beams in space: the expensive feel comes from believable optics (refraction, bloom, colour fringing), not from more elements. (INFERRED)
4. **Sound carries the hit.** Netflix kept its sound through the redesign; Max built a three-heartbeat mnemonic; Apple hired FINNEAS; PlayStation's startup was sound-led. (VERIFIED facts, INFERRED pattern)
5. **Shorter over time for things seen daily.** Xbox cut its boot animation 9 s → 4 s (secondary). Apple TV's per-show open is 5 s while the film version is longer. Content seen every session gets the short cut. (INFERRED)

### 1.3 Category table

| Category | Seen how often | Typical length | Skippable? | Tag |
|---|---|---|---|---|
| Movie-studio / streamer ident before content | Every title/episode | Apple TV show open 5 s (VERIFIED, 9to5mac); film versions longer (length not given) | Usually not skippable, but short; often sits under a "skip intro"-free first second | Mixed: 5 s VERIFIED, rest INFERRED |
| Console boot | Every cold boot | Xbox 4 s after update (VERIFIED secondary); PlayStation "only seconds" (VERIFIED) | No, it overlaps hardware start | VERIFIED/INFERRED |
| Game launcher / game boot logos | Every launch | Several seconds of publisher/engine logos | Often skippable on input in games | INFERRED (no source read) |
| Productivity app launch | Many times per day | Apple HIG: "Launch instantly"; people "sometimes … don't want to wait more than a couple of seconds" | Should not block at all | VERIFIED https://developer.apple.com/design/human-interface-guidelines/launching |
| Brand reveal film / rebrand launch | Once | Tens of seconds to minutes | N/A | INFERRED |

**Implication for EasyFlix (INFERRED):** a movie-library app opened daily is closest to "streamer ident" crossed with "app launch". Full version ≲2.5 s, never blocking data load, skippable on any input, and a much shorter repeat-launch version is the defensible envelope.

---

## 2. Zoom-through and reveal-through-mask

### 2.1 Vocabulary (VERIFIED, Adobe)
- **Track matte:** "You set up a Track Matte when you want one layer to show through holes defined by another layer."
- **Alpha matte** uses the matte's alpha; **luma matte** uses its luminance ("brighter pixels show more of the fill layer"). **Inverted** mattes reveal where the matte is dark/transparent.
- **Traveling matte:** "If you animate the position or other transformations of the Track Matte layer, it's called a traveling matte."
Source: https://helpx.adobe.com/after-effects/using/track-mattes-and-traveling-mattes.html

The owner's idea ("the app is inside those rays and pops up through them") is exactly a **traveling luma matte**: the rays image is the matte, the app UI is the fill layer. (INFERRED mapping)

### 2.2 Studio precedent
- **Max** pulls back *through the logo* so the whole service reads as inside the mark (VERIFIED, Design Week link above). EasyFlix inverts this: push *into* the rays so the library is inside the TV's beam. (INFERRED)
- **Netflix** builds its mark from converging light beams (VERIFIED, Imaginary Forces link). EasyFlix's rays are the reverse vector: diverging from the TV. (INFERRED)
- Specific Saul Bass / Elastic / Buck / ManvsMachine case studies with zoom-through mask reveals: not fetched this pass. (UNKNOWN)

### 2.3 Why mask reveals feel seamless (INFERRED, craft reasoning)
1. **Continuity of motion.** The camera push (scale-up of the rays) never stops at the cut; the app's own reveal inherits that velocity, so the eye reads one move, not two.
2. **Matched velocity.** If the rays scale with ease-in to a peak velocity at the reveal frame, the app layer should start at that same velocity (a small 1.04 → 1.00 scale-down settle, or a matching scale-up) and then decelerate. A velocity mismatch at the handoff reads as a "cut".
3. **Mask overshoot past the frame edge.** The matte must grow until no edge of it is on screen (≥ ~1.15× the window diagonal from its centre) before it is removed. If the matte's edge is still visible when it's swapped out, the swap pops.
4. **Luminance bridge.** At the reveal moment the rays are brightest; the app fades in under an additive glow so the eye is adapting down from bright, masking small mismatches. Then the glow decays.
5. **Same origin point.** The rays' vanishing point should sit where the app's focal content will be (e.g. the hero row or the centre of the window), so the expansion "delivers" attention there.

### 2.4 Apple's materialize rule as a reveal model (VERIFIED)
Apple: "Instead of fading, Liquid Glass objects materialize in and out by gradually modulating the light bending and lensing." Source: https://developer.apple.com/videos/play/wwdc2025/219/
Applied here (INFERRED): reveal the app by ramping refraction/displacement amount down to zero while the rays matte opens, rather than an opacity fade.

---

## 3. Heavy chromatic aberration and glitch at high intensity

### 3.1 Techniques (INFERRED descriptions unless noted)

| Technique | What it is | 2D/WPF build | Premium use |
|---|---|---|---|
| RGB split / chromatic aberration | R, G, B sampled at different offsets (lateral) or different scales from a centre (radial, lens-like) | One pixel shader: `r = tex(uv + o), g = tex(uv), b = tex(uv - o)`; radial version scales `uv - centre` per channel | Radial CA tied to the zoom (bigger further from centre) reads as optics, not error |
| Scanline displacement | Horizontal rows shifted by a per-row random offset | Shader: `uv.x += step(noise(row, t), threshold) * amp` | In bursts of a few frames, on an event |
| Block glitch | Rectangular tiles offset/colour-swapped | Shader with quantised `floor(uv * blocks)` noise | 1–3 frame hits only |
| Datamosh | Motion vectors from one clip applied to another's pixels (compression artefact) | Not reproducible cheaply in WPF; fake with feedback smear (sample previous frame + offset) | Use at most as a smear during the push |
| VHS tracking | Band of noise/offset rolling vertically, chroma bleed | Shader: moving band mask × noise × horizontal offset, plus chroma blur in x | One pass through frame |
| CRT bloom / convergence | Glow around bright areas; R/G/B guns misaligned | Blur + additive; fixed small RGB offset; scanline multiply (e.g. 1 − 0.2·(row%2)) | Constant "material" of the TV, not a flash |
| Interlace | Alternate lines from alternate fields | Shader: odd rows sample t−1 | Subtle, on motion only |

PremiumBeat's AE tutorial (VERIFIED): RGB split is done by tinting three duplicate layers and wiggling their positions; displacement maps split the image; vertical lines via a repeater; and its main taste tip is to **vary noise "in segments rather than applying digital grain the entire time"**. It gives no pixel/frame numbers. https://www.premiumbeat.com/blog/glitch-effect-tutorial-after-effects

### 3.2 Keeping heavy glitch premium (INFERRED rules, with numbers as starting values to tune, not sourced)
1. **Motivated by an event.** Glitch spikes only at: TV power-on, play button launch, the "punch-through" into rays, and the reveal frame. Between spikes the image is clean or only carries steady CRT material.
2. **Short bursts.** Spikes of 2–4 frames at 60 fps (33–67 ms), never more than 3 spikes per second (ties to WCAG below).
3. **Structure underneath.** The play-triangle silhouette must stay readable through every spike; glitch offsets act on texture, not on the silhouette's centroid.
4. **Big numbers when owner wants "much more":** lateral RGB offset peaks of 24–48 px at 1080p during spikes (≈1.2–2.5% of width), radial CA scale difference of 2–4% per channel at the zoom peak, scanline displacement amplitude up to 80–120 px on 10–20% of rows for 2 frames. Steady-state CA 2–4 px. These are aggressive on purpose; tune down if text becomes unreadable at handoff.
5. **Settle to clean.** The last 200–300 ms must converge to zero offset so the app UI is pixel-sharp when interactive.
6. **Colour discipline.** Split into the brand triad (cyan #35D3FF / violet #7B6CFF / magenta #FF4FD8) rather than pure RGB to keep it on-brand; a pure-red channel also risks the WCAG red-flash rule.

### 3.3 Flash safety (VERIFIED, W3C)
Source: https://www.w3.org/WAI/WCAG22/Understanding/three-flashes-or-below-threshold.html
- Pass if **no more than three flashes in any one-second period**.
- **General flash:** pair of opposing changes in relative luminance of **≥10% of max**, where the darker image is **below 0.80** relative luminance.
- **Red flash:** a pair of opposing transitions involving saturated red: one state with **R/(R+G+B) ≥ 0.8**, and CIE 1976 u'v' chromaticity difference **> 0.2**.
- **Area exception:** pass if combined area of concurrent flashes is **≤ 0.006 steradians within any 10° visual field (25% of the field)**; estimated as a **341 × 256 px** block at 1024×768 (87,296 CSS px).
- Fine balanced patterns (white noise, checkerboard with squares < 0.1° per side) do not violate.
- HDR/SDR note: general flash = change of **≥ 20 cd/m²** where darker state < 160 cd/m².

Design consequences (INFERRED): on a near-black #05060A background almost any white/cyan burst is a "flash" by luminance, so (a) cap glitch spikes at ≤3 per second, (b) keep full-screen white-outs to one (the reveal), (c) keep spikes that cover more than ~25% of a 10° field rare, and (d) never alternate a saturated magenta/red state on and off.

### 3.4 Windows "reduce motion" setting
- Win32 **client area animation** parameter: "indicates whether the user has asked to disable animations in UI elements"; motivated by photosensitive epilepsy; read via `SystemParametersInfo(SPI_GETCLIENTAREAANIMATION)`. VERIFIED: https://learn.microsoft.com/en-gb/windows/win32/winauto/client-area-animation
- WPF exposes it as `SystemParameters.ClientAreaAnimation` (read-only bool). VERIFIED: https://learn.microsoft.com/en-us/dotnet/api/system.windows.systemparameters.clientareaanimation?view=dotnet-uwp-10.0
- That this is the **Settings > Accessibility > Visual effects > Animation effects** toggle in Windows 11: INFERRED (widely reported; Microsoft page for the UI label not read this pass). Change notification via `WM_SETTINGCHANGE` / `SystemParameters.StaticPropertyChanged`: INFERRED, verify in code.

---

## 4. Apple Liquid Glass and "molten metal"

### 4.1 Liquid Glass facts (VERIFIED, WWDC25 session 219 "Meet Liquid Glass")
Source: https://developer.apple.com/videos/play/wwdc2025/219/
- **Lensing** is "the primary way Liquid Glass visually defines itself"; it "dynamically bends, shapes, and concentrates light in real time", unlike earlier materials that "scattered light". Larger elements show "more pronounced lensing and refraction".
- **Highlights:** light sources "shine on the material producing highlights that respond to geometry"; lights "move in space, causing light to travel around the material, defining its silhouette"; "in some cases, the lighting responds to device motion".
- **Layers:** highlight; **shadow** (more opaque over text, less over light backgrounds); **illumination** (on interaction "the material illuminates from within", glow spreads to nearby glass).
- **Adaptivity:** each layer "continuously adapts based on what's behind it"; picks up "light from colorful content nearby".
- **Motion:** "instantly flexing and energizing with light", "gel-like flexibility"; controls morph between states.
- **Materialize, don't fade:** modulate light bending and lensing in/out.
- **Variants:** Regular (default, adaptive) and Clear (permanently more transparent, needs a dimming layer, only over media-rich content with bold content on top); "never be mixed".
- **Accessibility:** Reduced Transparency → frostier; Increased Contrast → mostly black/white with a contrasting border; **Reduced Motion → "decreases the intensity of some effects and disables any elastic properties"**.
- Apple newsroom announcement (not fetched): https://www.apple.com/newsroom/2025/06/apple-introduces-a-delightful-and-elegant-new-software-design/ (UNKNOWN content)

### 4.2 Faking Liquid Glass in 2D/WPF (INFERRED recipe)
| Property | Cheap 2D approximation |
|---|---|
| Lensing/refraction | Pixel shader on a captured background: `uv += normal.xy * strength * edgeFactor`, where `edgeFactor` rises near the shape border (signed-distance or a blurred alpha of the shape). Strong at the rim, ~0 at centre = lens look. |
| Chromatic dispersion at rim | Sample R/G/B with slightly different `strength` (e.g. 1.00/1.03/1.06). This ties Liquid Glass to the CA look the owner wants. |
| Specular highlight | A thin white gradient stroke along the top-left rim + a moving "sweep" band (linear gradient rotated 20–30°, animated across once, additive, 10–25% opacity). |
| Fresnel edge | Inner stroke 1–1.5 px of #F8FAFF at 30–50% on the upper edge, fading to ~5% lower edge. |
| Frost / backdrop | Blur + saturation boost of what's behind (in WPF: a pre-blurred bitmap of the background; live `BlurEffect` over large areas is costly, see §7). |
| Illumination on hit | Brief radial glow from the hit point, additive, decaying over ~300 ms. |

### 4.3 "Molten metal" / liquid chrome (INFERRED)
No primary source fetched this pass. Working recipe:
- Chrome = **environment reflection**: map a high-contrast horizon gradient (black / #F8FAFF / cyan / violet) through the shape's pseudo-normal (from a blurred height map), so highlights slide as the shape moves.
- "Molten" = animate the height map with low-frequency noise (flow) and add a hot emissive core (magenta→violet) that cools to chrome; or sweep a bright specular band across once.
- Both fit one shader with a displacement texture; the play triangle can be chrome-edged glass with RGB-dispersed rim.

---

## 5. Rays / light-beam techniques

### 5.1 God rays (VERIFIED, NVIDIA GPU Gems 3, ch. 13, Kenny Mitchell)
Source: https://developer.nvidia.com/gpugems/gpugems3/part-ii-light-and-shadows/chapter-13-volumetric-light-scattering-post-process
- Screen-space post-process: for each pixel, step toward the light's screen position, sample, weight, accumulate.
- Parameters: **NUM_SAMPLES**, **Density** (sample spacing), **Weight**, **Decay** (per-step falloff, range [0,1]), **Exposure**.
- Occlusion pre-pass: render occluders black, radial-blur that, then add the result over the scene.
- Important for WPF: the chapter notes **Shader Model 3.0 was needed** for the demo's sample count because it "exceeds Shader Model 2.0 limits". (VERIFIED) → in WPF, a many-sample radial blur needs ps_3_0 (hardware only, §7), or must be split into multiple ps_2_0 passes.

### 5.2 Other 2D ray builds (INFERRED)
| Look | Build |
|---|---|
| Radial speed lines | N thin wedges (Path geometry or shader `fract(angle * N + noise)`), length animated outward, additive, alpha falling with distance. 24–64 lines. |
| Light streaks (the rays from the TV) | Long, narrow linear-gradient bars (transparent → cyan/violet → transparent) arranged in a fan inside the triangle silhouette; scale along their own axis; `BlendMode` is not available in WPF, so approximate additive by bright colours over near-black and low opacities. |
| Anamorphic flare | A single horizontal streak through the hot point: very wide, 2–6 px tall, cyan-tinted, with 1–2 ghost discs along the centre line. |
| Radial blur for zoom | Shader sampling toward the centre with 8–12 samples (fits ps_2_0 if ≤ ~12 texture reads, INFERRED; exact ps_2_0 limit not verified this pass). |
| Chromatic rays | Render the fan three times (or one shader) with per-channel scale 1.00/1.02/1.04 from the TV origin; this is where the "CA group of rays" look comes from. |

Note: WPF has no built-in additive blend mode for UIElements (INFERRED from the absence of a BlendMode API; not verified on a Microsoft page this pass). Real additive blending needs a custom shader that composites layers itself, or SkiaSharp (§7).

---

## 6. Timing and rhythm

### 6.1 Guidance
| Source | Statement | Tag |
|---|---|---|
| NN/g, response time limits | 0.1 s ≈ "the limit for having the user feel that the system is reacting instantaneously"; 1.0 s ≈ "the limit for the user's flow of thought to stay uninterrupted"; 10 s ≈ "the limit for keeping the user's attention focused on the dialogue". https://www.nngroup.com/articles/response-times-3-important-limits/ | VERIFIED |
| Apple HIG, Launching | "Launch instantly… sometimes they don't want to wait more than a couple of seconds." Launch screens are "not an opportunity for artistic expression"; "Don't advertise." If a splash is needed, show it at the start of onboarding or "as soon as launching completes". Launch screen should be nearly identical to the first screen to avoid "an unpleasant flash". https://developer.apple.com/design/human-interface-guidelines/launching | VERIFIED |
| Microsoft, extended splash | Extended splash should match the system splash image/background and positions; optional ProgressRing; dismiss when setup completes. No animation or time limit guidance on the page. https://learn.microsoft.com/en-za/windows/uwp/launch-resume/create-a-customized-splash-screen | VERIFIED |
| Microsoft, Timing and easing (WinUI) | Standard durations **250 / 167 / 83 ms**. **Fast Out, Slow In** `cubic-bezier(0,0,0,1)` for entering; **Slow Out, Fast In** `cubic-bezier(1,0,1,1)` for exiting ("gain momentum until they reach escape velocity"). https://learn.microsoft.com/en-us/windows/apps/design/motion/timing-and-easing | VERIFIED |

### 6.2 Recommendations (INFERRED)
- **Total:** full intro ≤ 2.5 s (owner's cap), target 1.8–2.2 s; repeat-launch same-day version ≤ 1.0 s (stays inside NN/g's 1 s flow limit). The intro runs *while* data loads and never waits on itself: if data is ready first, the intro still completes (or fast-forwards its tail); if data is late, the intro's last frame (clean branded bg) holds and hands off.
- **Skippable on input:** any key, click or touch jumps to the handoff (run the final 150–250 ms settle so it still resolves cleanly rather than cutting).
- **Easing:** launch of the play button = Microsoft's "Slow Out, Fast In" (accelerating to escape velocity); ray zoom = ease-in (accelerating push); app settle = "Fast Out, Slow In" `cubic-bezier(0,0,0,1)`.
- **One sound hit** on the punch-through frame (if sound exists at all, default off or very quiet for a desktop app; PlayStation/Netflix/Max show how a single mnemonic carries the moment).
- **Reduced motion:** no zoom, no glitch, no flashes; a static logo → cross-dissolve (or Apple-style "materialize") into the app in ≤ 300 ms.

---

## 7. WPF-specific facts (Microsoft Learn)

| Topic | Fact | Tag / Source |
|---|---|---|
| Rendering tiers | Tier 0 = no hardware acceleration (DirectX < 9.0); Tier 1 = some (DX ≥ 9, ≥60 MB VRAM, PS ≥ 2.0); Tier 2 = most (≥120 MB VRAM, PS ≥ 2.0, VS ≥ 2.0, ≥4 multitexture units). Read with `RenderCapability.Tier >> 16`. | VERIFIED https://learn.microsoft.com/nb-no/dotnet/desktop/wpf/advanced/graphics-rendering-tiers |
| Not hardware accelerated | `RenderTargetBitmap.Render` output; `TileBrush.TileMode = Tile`; surfaces larger than max texture size (commonly 2048² or 4096²); anything exceeding VRAM; layered windows without WDDM. | VERIFIED (same page) |
| RadialGradientBrush | Accelerated in tiers 1–2, but docs say "avoid the use of RadialGradientBrush on large objects". Relevant: don't use a full-window RadialGradient as the expanding ray matte; use a shader or a scaled small element. | VERIFIED (same page) |
| ps_3_0 in WPF | Added in WPF 4 (the post is from the WPF 4 feature series, Nov 2009); before that only PS 2.0. Check with `RenderCapability.IsPixelShaderVersionSupported(3,0)` and `MaxPixelShaderInstructionSlots(3,0)`. | VERIFIED https://learn.microsoft.com/en-us/archive/blogs/llobo/new-wpf-features-pixelshader3-support |
| Software fallback | "Software rendering only supports Pixel Shader 2.0" (my translation of the pt-BR remarks) → a ps_3_0 effect will not render in software; must provide a ps_2_0 or non-shader fallback. | VERIFIED https://learn.microsoft.com/pt-br/dotnet/api/system.windows.media.rendercapability.ispixelshaderversionsupportedinsoftware |
| `IsShaderEffectSoftwareRenderingSupported` | Deprecated; use `IsPixelShaderVersionSupportedInSoftware`. | VERIFIED https://learn.microsoft.com/de-de/dotnet/api/system.windows.media.rendercapability.isshadereffectsoftwarerenderingsupported |
| ps_2_0 instruction limits | Exact limits (D3D9 spec) not read this pass. | UNKNOWN |
| BitmapCache / CacheMode | Caches element + subtree as a bitmap in video memory; good for fast animate/translate/scale. Regenerates only when the subtree or CacheMode settings change; **parent transforms, scales, opacities and effects do not invalidate it**. `RenderAtScale` for sharper zoomed content. Software fallback max **2048 × 2048**. Use `BitmapCacheBrush` to reuse. `RenderOptions`/`TextOptions` do not propagate through a cached element. | VERIFIED https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.bitmapcache |
| TileBrush (VisualBrush/DrawingBrush) caching | Not cached by default; re-rendered every frame. `RenderOptions.SetCachingHint(brush, CachingHint.Cache)` plus invalidation thresholds (example 0.5 / 2.0). | VERIFIED https://learn.microsoft.com/nb-no/dotnet/desktop/wpf/advanced/optimizing-performance-2d-graphics-and-imaging |
| Drawing vs Shape, DrawingVisual, StreamGeometry | Drawings are lighter than Shapes (FrameworkElement overhead); DrawingVisual has no layout/events; StreamGeometry is faster than many PathGeometry objects. `BitmapScalingMode.LowQuality` avoids stutter during animated scaling. | VERIFIED (same page) |
| OpacityMask cost | Not covered on the pages read. Practical guidance: an OpacityMask backed by an animated VisualBrush re-renders per frame unless cached (follows from the TileBrush note). | UNKNOWN (direct) / INFERRED |
| CompositionTarget.Rendering | Raised during WPF's rendering process, "once per frame", but also when WPF marshals render data to the composition tree, so it can fire more often; rate depends on system/workload (not frame-rate independent); handler order not guaranteed. Use elapsed time, and unsubscribe when the intro ends. | VERIFIED https://learn.microsoft.com/en-us/dotnet/desktop/wpf/graphics-multimedia/how-to-render-on-a-per-frame-interval-using-compositiontarget |
| Timeline.DesiredFrameRate | Hint, not a guarantee; set only on a root timeline; children inherit; lower for slow background motion, raise for fast horizontal motion to reduce tearing. Default value not stated on the page. | VERIFIED https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.animation.timeline.desiredframerate |
| SystemParameters.ClientAreaAnimation | Read-only bool, "whether the client area animation feature is enabled". | VERIFIED (link in §3.4) |
| DropShadowEffect / BlurEffect cost | Not read on Microsoft Learn this pass. Both are built-in ShaderEffects rendered per frame over the element's bounds; large-radius blur over the full window is the costly case. | UNKNOWN (direct) / INFERRED |
| D3DImage (Direct3D9 interop) | "Use D3DImage sparingly": surface copy and command-buffer flush are costly and degrade as instances grow. Needs `IDirect3DDevice9Ex` on WDDM for hardware sharing, else software copy; `D3DCREATE_MULTITHREADED` required (slower) with a locking protocol; `D3DCREATE_FPU_PRESERVE` if on a WPF thread; cross-adapter copies are expensive. The page does not cover D3D10/11 shared surfaces. | VERIFIED https://learn.microsoft.com/en-au/dotnet/desktop/wpf/advanced/performance-considerations-for-direct3d9-and-wpf-interoperability |
| Win2D in WPF | Win2D targets UWP/WinUI; WPF would need D3D11 → D3D9Ex shared-surface interop through D3DImage. Not verified on a Microsoft page this pass. | INFERRED |
| SkiaSharp.Views.WPF | NuGet: latest 4.159.0 (listed updated 2 Dec 2026), MIT, ~4.9M total downloads; targets include net9.0-windows10.0.19041 and is compatible with net10.0-windows; `SKElement` class documented on Learn. SkiaSharp gives real blend modes (additive/screen), runtime shaders (SkSL) and gradients. | VERIFIED https://www.nuget.org/packages/SkiaSharp.Views.WPF/ , https://learn.microsoft.com/dotnet/api/skiasharp.views.wpf.skelement |
| SKElement performance | `SKElement` draws on CPU into a WriteableBitmap (GPU `SKGLElement` exists in some versions). Not verified this pass. | INFERRED/UNKNOWN |

### 7.1 Build recommendation (INFERRED)
- **Primary path:** plain WPF + **one or two custom `ShaderEffect`s** (compiled HLSL .ps), targeting **ps_2_0 where possible** so the effect also renders in software; use a ps_3_0 variant only if `IsPixelShaderVersionSupported(3,0)` and tier ≥ 1.
  - Shader A "Chroma-Glitch": per-channel radial scale (CA), lateral RGB offset, per-row displacement, scanline multiply; parameters driven from a `CompositionTarget.Rendering` clock. ~10 texture reads.
  - Shader B "Ray Matte Composite": inputs = app snapshot (as `ImageBrush`/`VisualBrush` sampler) + rays layer; outputs rays additively over bg and the app where the ray luma is above a moving threshold (luma matte with soft edge). This avoids `OpacityMask` entirely and gives real additive blending.
- **App snapshot:** the live shell is already painted behind the overlay; give the overlay host `CacheMode = BitmapCache` and drive scale/translate via `RenderTransform` (cache stays valid under parent transforms). Avoid `RenderTargetBitmap` during the intro (software path).
- **Fallbacks:** Tier 0 or `ClientAreaAnimation == false` → reduced-motion version. Software-only ps_2_0 works but could be slow at 4K; cap the overlay's render size or drop to the reduced version if the first 3 frames take > 20 ms each.
- **SkiaSharp** is a valid alternative for the ray layer only (true additive blending and SkSL), at the cost of a new dependency and CPU rasterisation for `SKElement`. Only adopt if the ShaderEffect route can't hit the look.
- **Avoid** D3DImage/Win2D for a 2-second intro: interop cost and complexity are out of proportion.

---

## 8. Three intro sequence options for the TV-rays concept (INFERRED)

Assumptions: 60 fps, 1080p reference, window already showing branded overlay at t=0; app data load runs in parallel; any input → jump to "settle" beat. Frames at 60 fps = ms / 16.7.

### Option A: "Broadcast Punch" (full, 2,200 ms): the owner's brief, literal

| t (ms) | Beat | What happens | Glitch/CA level |
|---|---|---|---|
| 0–150 | Power-on (anticipation) | CRT TV logo on #05060A. Screen "thunks" on: a horizontal white line expands vertically (classic CRT on), bloom. | CA 3 px steady; 1 spike (3 frames) at 100 ms |
| 150–500 | Charge | Inside the screen, a fan of cyan/violet/magenta rays gathers into a play-triangle silhouette; scanlines crawl; TV body gets a chrome specular sweep (molten-metal highlight, 250 ms). | CA 4 → 10 px rising; scanline displacement on 10% rows |
| 500–650 | Launch (hit 1) | Play button detaches and shoots toward camera: scale 1 → 3.5 with Slow-Out-Fast-In; Liquid-Glass rim with RGB-dispersed refraction; motion-smear trail (3 ghost copies, one per channel). | Spike: lateral RGB 32 px, block glitch 2 frames |
| 650–800 | Pass-through | Play button passes the camera (scale → 12, opacity → 0); camera pushes into the ray fan behind it. | Radial CA 3% per channel; row displacement 100 px on 15% rows, 3 frames |
| 800–1,250 | Zoom into rays | Rays scale 1 → 6 from TV origin, ease-in; radial speed lines added (48 lines); VHS tracking band rolls top→bottom once (300 ms). | Radial CA 2–4%; ≤ 2 spikes in this window |
| 1,250–1,400 | Punch-through (hit 2, sound) | Rays fill frame; ray luma becomes a **traveling matte**: the app UI is revealed *inside* the brightest rays first, with refraction at ray edges (materialize, not fade). Single anamorphic streak through centre. | Brightest frame of the sequence (counts as 1 flash) |
| 1,400–1,900 | Spread | Matte threshold drops so rays widen until the matte edge is beyond the window edge (≥1.15× diagonal); app scale 1.04 → 1.00 with Fast-Out-Slow-In, matching ray velocity at 1,400 ms. | CA decays 12 px → 2 px; no spikes |
| 1,900–2,200 | Settle / handoff | Residual ray glow fades (additive → 0); CA → 0; overlay removed; input enabled (input was already accepted from 1,400 ms). | Clean |

Flash count check: power-on spike (~100 ms), launch spike (~550 ms), pass-through (~700 ms) fall in one second = 3 → at the limit; keep the punch-through (1,300 ms) in the next second. INFERRED; verify luminance deltas if the spikes are bright.

**Reduced motion (A-RM, 400 ms):** static TV logo with a static, non-animated ray triangle (CA baked, no movement) for 0–200 ms; 200–400 ms cross-dissolve to the app (or Apple-style materialize with refraction ramp to zero, no scale). No flashes, no sound.

### Option B: "Signal Lock" (compact, 1,600 ms): glitch as tuning

| t (ms) | Beat | What happens |
|---|---|---|
| 0–300 | No-signal | TV screen shows a block/scanline glitch "searching" over the play triangle; CA 6–12 px; 2 short spikes (3 frames each at 80 and 240 ms). |
| 300–450 | Lock (hit 1) | Channels snap into alignment (CA 24 px → 2 px in 150 ms, overshoot −2 px then 0); triangle reads clean chrome-edged glass for one beat. |
| 450–900 | Fire + push | Triangle launches forward (scale 1 → 8, accelerating); rays unfold behind it from the TV and the camera follows into them; radial CA 2%. |
| 900–1,050 | Through (hit 2) | Matte reveal: app appears inside rays; one bright frame. |
| 1,050–1,600 | Spread + settle | Rays widen beyond frame edge; app settles 1.03 → 1.00; CA to 0 by 1,450 ms; handoff. |

**Reduced motion (B-RM, 300 ms):** TV logo with locked (non-glitched) triangle shown still; 300 ms opacity cross-fade to the app.

### Option C: "Repeat Launch" (short, 900 ms): for second and later launches the same day

| t (ms) | Beat | What happens |
|---|---|---|
| 0–150 | Hit | Overlay already shows the TV mark; triangle fires toward camera immediately (Slow-Out-Fast-In) with a single RGB spike (24 px, 2 frames). |
| 150–450 | Through rays | Ray fan scales 1 → 5 with radial CA 3%; app revealed through ray matte from 300 ms. |
| 450–900 | Settle | Rays widen past edges and fade; CA → 0; handoff at 900 ms (under NN/g's 1 s flow limit). |

**Reduced motion (C-RM, 200 ms):** 200 ms cross-fade from branded overlay to app.

### Cross-option rules (INFERRED)
- Intro never awaits data; data never awaits intro beyond the current beat.
- Any key/click → skip to the option's settle beat (≥150 ms of settle so it still lands clean).
- Honour `SystemParameters.ClientAreaAnimation == false` and Tier 0 → use the RM version.
- Max 3 bright spikes in any 1 s window; at most one full-frame bright frame per run; avoid saturated-red on/off alternation.
- Stop the `CompositionTarget.Rendering` handler and drop shader effects and `BitmapCache` the moment the overlay is removed, so the library UI renders normally afterwards.

---

## Source list
All URLs below were opened this pass unless marked "(search result only)".

1. Imaginary Forces, Netflix Originals: https://imaginaryforces.com/project/netflix-originals
2. Netflix, new ident announcement (2019): http://about.netflix.com/en/news/your-new-netflix-ident-animation-cue-netflix-sound
3. Design Week, DixonBaxi Max identity: https://www.designweek.co.uk/issues/17-april-21-april-2023/dixonbaxi-max-identity/
4. 9to5Mac, Apple TV intro made with real glass: https://9to5mac.com/2025/11/06/apple-tvs-colorful-new-intro-was-created-with-real-glass-and-practical-effects/
5. Creative Bloq, PlayStation startup screen: https://www.creativebloq.com/news/how-playstation-nailed-its-iconic-startup-screen
6. GadgetReview, Xbox Series boot animation shortened (secondary): https://www.gadgetreview.com/xbox-series-x-gets-slicker-boot-animation-that-actually-loads-faster
7. Siliconera, Edgerunners opening: https://www.siliconera.com/trigger-reveals-cyberpunk-edgerunners-opening/
8. Adobe, Track Mattes and Traveling Mattes: https://helpx.adobe.com/after-effects/using/track-mattes-and-traveling-mattes.html
9. PremiumBeat, glitch effect tutorial: https://www.premiumbeat.com/blog/glitch-effect-tutorial-after-effects
10. W3C, Understanding SC 2.3.1 (WCAG 2.2): https://www.w3.org/WAI/WCAG22/Understanding/three-flashes-or-below-threshold.html
11. Microsoft, Client area animation parameter: https://learn.microsoft.com/en-gb/windows/win32/winauto/client-area-animation
12. Microsoft, SystemParameters.ClientAreaAnimation: https://learn.microsoft.com/en-us/dotnet/api/system.windows.systemparameters.clientareaanimation?view=dotnet-uwp-10.0
13. Apple, WWDC25 Meet Liquid Glass: https://developer.apple.com/videos/play/wwdc2025/219/
14. Apple newsroom, new software design (search result only): https://www.apple.com/newsroom/2025/06/apple-introduces-a-delightful-and-elegant-new-software-design/
15. NVIDIA, GPU Gems 3 ch. 13: https://developer.nvidia.com/gpugems/gpugems3/part-ii-light-and-shadows/chapter-13-volumetric-light-scattering-post-process
16. NN/g, Response Times: The 3 Important Limits: https://www.nngroup.com/articles/response-times-3-important-limits/
17. Apple HIG, Launching: https://developer.apple.com/design/human-interface-guidelines/launching
18. Microsoft, Display a splash screen for more time: https://learn.microsoft.com/en-za/windows/uwp/launch-resume/create-a-customized-splash-screen
19. Microsoft, Timing and easing: https://learn.microsoft.com/en-us/windows/apps/design/motion/timing-and-easing
20. Microsoft, Graphics rendering tiers: https://learn.microsoft.com/nb-no/dotnet/desktop/wpf/advanced/graphics-rendering-tiers
21. Microsoft, Optimizing performance: 2D graphics and imaging: https://learn.microsoft.com/nb-no/dotnet/desktop/wpf/advanced/optimizing-performance-2d-graphics-and-imaging
22. Microsoft (archive), New WPF features: PixelShader3 support: https://learn.microsoft.com/en-us/archive/blogs/llobo/new-wpf-features-pixelshader3-support
23. Microsoft, RenderCapability.IsPixelShaderVersionSupportedInSoftware (pt-BR): https://learn.microsoft.com/pt-br/dotnet/api/system.windows.media.rendercapability.ispixelshaderversionsupportedinsoftware
24. Microsoft, RenderCapability.IsShaderEffectSoftwareRenderingSupported (de-DE): https://learn.microsoft.com/de-de/dotnet/api/system.windows.media.rendercapability.isshadereffectsoftwarerenderingsupported
25. Microsoft, BitmapCache class: https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.bitmapcache
26. Microsoft, Render on a per-frame interval using CompositionTarget: https://learn.microsoft.com/en-us/dotnet/desktop/wpf/graphics-multimedia/how-to-render-on-a-per-frame-interval-using-compositiontarget
27. Microsoft, Timeline.DesiredFrameRate: https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.animation.timeline.desiredframerate
28. Microsoft, Performance considerations for Direct3D9 and WPF interoperability: https://learn.microsoft.com/en-au/dotnet/desktop/wpf/advanced/performance-considerations-for-direct3d9-and-wpf-interoperability
29. NuGet, SkiaSharp.Views.WPF: https://www.nuget.org/packages/SkiaSharp.Views.WPF/
30. Microsoft, SKElement class (search result only): https://learn.microsoft.com/dotnet/api/skiasharp.views.wpf.skelement

### Gaps to close if needed (UNKNOWN)
Nintendo Switch click, Steam Deck boot, Arc, Raycast, Figma, Linear, Cyberpunk 2077 boot, Riot/Battle.net launch durations; Netflix ident exact durations; Saul Bass/Elastic/Buck/ManvsMachine mask-reveal case studies; ps_2_0 instruction/texture-read limits; Microsoft Learn pages on BlurEffect/DropShadowEffect/OpacityMask cost; Windows 11 Settings label for the animation toggle; SKGLElement availability in SkiaSharp 4.x.
