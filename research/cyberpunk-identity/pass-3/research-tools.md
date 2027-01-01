# EasyFlix logo + intro animation: tool research (pass 3)

Date of research: 2027-01-01. Scope: tools to make a new EasyFlix logo (retro CRT TV emitting chromatic-aberration rays shaped like a play button, molten metal and Apple-style liquid glass materials) and a startup intro animation for a C#/.NET 10 WPF desktop app on Windows.

Two environments:
- **Duet** = Claude Duet (cloud chat app: connectors/MCP, skills, plugins, artifacts, no local GPU). Does research and visual assets.
- **Code** = Claude Code on the owner's Windows PC (builds .NET, runs the app, records video, installs NuGet). Implements.

**Evidence tags.** VERIFIED = read on the linked page (or in the GitHub API for that repo) during this pass. INFERRED = from general knowledge or a page title/snippet, not read in full this pass; the URL is the canonical home page, not re-checked. UNKNOWN = could not confirm. Dates are GitHub release or last-commit dates read via the GitHub API on 2027-01-01 unless stated.

**Headline findings**
1. Most "AI logo generators" from the search summary are either raster-only (Dreamina), template marketplaces with non-exclusive licences (BrandCrowd), or paywall SVG and commercial rights (ailogogenerator.online, Looka Basic). None is a good source for a trademark-able, bespoke mark. VERIFIED (sources per row).
2. Recraft is the strongest AI-to-SVG option, and it has an official remote MCP server usable from both Duet and Code. But on the Free plan **Recraft keeps ownership, images are public, and commercial use is not licensed** - a paid plan is needed for a real logo. VERIFIED.
3. WPF's built-in `ShaderEffect` (HLSL `ps_3_0` via fxc.exe) plus `Storyboard` is enough for chromatic aberration, scanlines and a ray zoom. No new runtime is required. PS 3.0 shaders silently do not run under software rendering. VERIFIED.
4. Rive has no WPF runtime (only a community, experimental UWP C# runtime). Win2D and the ComputeSharp.D2D1 UI packages target WinUI/UWP, not WPF. VERIFIED.
5. Shazzam (the classic WPF shader tool) is effectively abandoned; the only GitHub mirror found was last pushed in 2016. VERIFIED.

---

## (A) Logo and visual asset creation

### A1. AI logo generators named in the owner's search summary (claims checked)

| Tool | What it really does | Why useful here | Duet/Code | Type | Free / paid / limits | Install | Maintained | Licence / ownership of output | Better than alternatives? |
|---|---|---|---|---|---|---|---|---|---|
| **Dreamina** (CapCut/ByteDance) | Logo *concept* images from prompts; PNG previews; 4K upscale is still raster. Its own page: "native SVG or vector export was not found". VERIFIED [D1] | Fast mood exploration for the CRT/ray idea | Duet (browse) or owner in browser | Web app | "Start for free", no card; credit amounts not stated. VERIFIED [D1] | None | Active (page dated 2026) INFERRED | Page gives no ownership grant; tells users to check terms and do trademark review. VERIFIED [D1] | No. Raster-only, rights unclear. Concepts only. |
| **ailogogenerator.online** | Text-to-logo, "150+ styles", 2 free generations/day. VERIFIED (directory listing, not vendor) [D2] | Little | Owner in browser | Web app | Free 2/day; Starter $16/mo, Pro $42/mo; SVG appears Pro-only (listing contradicts itself). VERIFIED [D2] | None | UNKNOWN; operator not named on the listing [D2] | "Full commercial rights on Pro plan"; free/Starter rights unstated. VERIFIED [D2] | No. Unknown operator, SVG and rights behind paywall. |
| **BrandCrowd** | Editable *templates* made by BrandCrowd users/partners, each showing the designer's username. VERIFIED (third-party review) [D3] | None for a bespoke mark | Owner in browser | Web app | Free to edit; Premium Logo Pack $60/yr; files PNG, PDF, EPS, JPG, SVG. VERIFIED [D3] | None | Active INFERRED | Standard licence = **non-exclusive** rights; exclusivity costs extra. VERIFIED [D3] | No. Non-exclusive template = generic and weak for trademark. |
| **Design.com** | AI variations from name/keywords on top of a large template library. VERIFIED [D4] | None for a bespoke mark | Owner in browser | Web app | ~EUR 3-6/mo annual, 9-14/mo monthly; JPG, PNG, SVG, EPS, PDF. VERIFIED [D4] | None | Active INFERRED | Not addressed in review; UNKNOWN [D4] | No. Same template problem as BrandCrowd (same parent, DesignCrowd, INFERRED). |
| **Looka** | AI logo maker + brand kit. | None for this brief | Owner in browser | Web app | Basic = one 1000x1000 PNG, no vector. Premium = SVG, EPS, PDF, PNG, transparent variants, "full ownership". Prices on pricing page. VERIFIED [D5] | None | Active INFERRED | Premium grants full ownership for commercial use. VERIFIED [D5] | Only if a quick wordmark is ever needed; not for this illustrated mark. |

### A2. Stronger alternatives for creating the mark

| Tool | What it does | Why useful here | Duet/Code | Type | Free / paid / limits | Install | Maintained | Licence / ownership | Better? |
|---|---|---|---|---|---|---|---|---|---|
| **Recraft** | AI image + true vector/SVG generation, vectorize, upscale, background removal, custom styles. VERIFIED [R2] | Best path from prompt to editable SVG of the TV + play-ray mark | Both (web app; official MCP) | Web app + remote MCP | Free: 30 credits/day up to 100/month. VERIFIED [R2] Paid plans on pricing page [R3] | None (web) | Active; docs current 2026 VERIFIED [R2] | **Free plan: Recraft owns images, they are public in the community gallery, no commercial use. Paid: you own them, private.** VERIFIED [R1] | Yes, for SVG. Must pay for the final logo generation. |
| **Adobe Firefly** (+ Illustrator Text to Vector) | Image, video and vector generation; Illustrator holds the vector tools. | Material studies (molten metal, glass) that Adobe says are commercially safe | Owner in browser/app | Web app / desktop app | Free plan: limited daily generations, 1 concurrent. Paid plans include unlimited standard image and vector generations. VERIFIED [F1] Illustrator needs a CC plan INFERRED | None / CC installer | Active VERIFIED [F1] | Adobe says Firefly-model outputs are "safe for commercial use"; partner models are user's responsibility. VERIFIED [F1] | Good for material references; Illustrator costs money. |
| **Midjourney** | High-end raster image generation | Best-looking material/mood references (chrome, liquid glass) | Owner in browser | Web app | Paid plans; free trial not mentioned. VERIFIED [M1] | None | Active INFERRED | You own outputs; companies grossing > USD 1M/yr need Pro/Mega. VERIFIED [M1] | Best moodboards; raster only, needs tracing/redraw. |
| **Ideogram** | Image gen strong at text; has "Vector 1" artwork and image-to-vector. VERIFIED [I1] | Wordmark experiments; vector option | Owner in browser | Web app | New accounts get **zero** free credits; free/PAYG images are **public**; Plus $20/mo ($16 yearly) private. Vector 13-20 credits/image, convert to vector 10. VERIFIED [I1] | None | Active (docs mention 2026 changes) VERIFIED [I1] | Commercial terms not on plans page; UNKNOWN [I1] | Only if text rendering matters; Recraft better for SVG. |
| **Kittl** | Browser design studio with AI models, vector export. | Optional | Owner in browser | Web app | Free = 100 tokens once (trial). SVG and commercial rights on free not confirmed. VERIFIED (third-party) [K1] | None | Active INFERRED | UNKNOWN for free tier [K1] | No clear advantage over Figma+Recraft. |
| **Figma** (+ Figma MCP) | Vector design; MCP server lets Claude read designs (and write to canvas). | Lay out the final mark, variants, app icon sizes; hand off to Code | Both. Figma plugin skills are present in this Duet session's skill list (figma-use, figma-shaders, figma-implement-motion) VERIFIED (session) | Web/desktop app + MCP | MCP limits: Starter plan View/Collab seats = **20 calls/month**; Professional Full seat 5,000/day, Dev seat 200/day. VERIFIED [FG1] | None (web) | Active VERIFIED [FG1] | Your own designs are yours INFERRED | Yes for layout/handoff; free MCP quota is tiny. |
| **Inkscape** | Free vector editor (Windows) | Clean up Recraft/vtracer SVGs; path boolean ops; export PNG/ICO | Code (owner's PC) | Desktop app | Free | `winget install Inkscape.Inkscape` INFERRED | Active INFERRED [IN1] | GPL app; your artwork is yours INFERRED | Yes, best free desktop SVG editor. |
| **SVGO / SVGOMG** | SVG optimiser (CLI / web UI) | Shrink and clean SVG before converting to XAML Path data | Both | Library/CLI, web app | Free, MIT INFERRED | `npx svgo logo.svg` INFERRED [SV1] | Active INFERRED | MIT INFERRED | Yes, standard. |
| **vtracer** | Raster-to-vector, colour tracing; v1.1.0 adds line-art mode; Windows installer and CLI. VERIFIED [VT1] | Convert Midjourney/Firefly raster into editable paths | Both (CLI runs in Duet's Linux sandbox or on Windows) | Desktop app + CLI + Python/Node | Free | Windows installer/CLI zip on release page VERIFIED [VT1] | **1.1.0 released 2026-12-25** VERIFIED [VT1] | MIT INFERRED | Better than potrace for colour art. |
| **potrace** | Black-and-white bitmap tracing | Single-colour silhouettes | Both | CLI | Free | INFERRED [PT1] | Old but stable INFERRED | GPL INFERRED | Only for monochrome; vtracer covers more. |

---

## (B) Animation design and prototyping

| Tool | What it does | Why useful here | Duet/Code | Type | Free / paid / limits | Install | Maintained | Licence | Better? |
|---|---|---|---|---|---|---|---|---|---|
| **After Effects** | Industry compositor | Reference render of the intro | Owner's PC | Desktop app | Paid CC subscription INFERRED | CC installer | Active INFERRED | Proprietary | Overkill and paid; only if owner already has it. |
| **Saber** (Video Copilot) | AE glow/energy-beam plugin | Neon rays | Owner's PC | AE plugin | Free (per Video Copilot post title) INFERRED [AE1] | Installer | Old (2016 release) INFERRED | Free | Only with AE. |
| **Deep Glow** (aescripts) | Physically based AE glow | Bloom on rays/metal | Owner's PC | AE plugin | USD 49.95; free trial. VERIFIED [AE2] | Installer | Lists AE 2025 builds VERIFIED [AE2] | Commercial | Only with AE; a bloom shader in WPF is free. |
| **Blender (EEVEE)** | Free 3D suite with real-time renderer | Molten-metal/liquid-glass TV render, ray tunnel; render PNG sequences or stills for the logo | Code (owner's PC); Duet via Blender MCP? no (needs local Blender) | Desktop app | Free | `winget install BlenderFoundation.Blender` INFERRED [BL1] | Active INFERRED | GPL app; renders are yours INFERRED | Yes, best free way to get real metal/glass materials. |
| **Cavalry** (now "Cavalry by Canva") | 2D procedural motion design, Windows + macOS | Prototype ray spread, glitch timing | Owner's PC | Desktop app | "Completely free to download and use" for individuals; Lottie Export listed but free-tier availability unclear. VERIFIED [CV1] | Installer | Active VERIFIED [CV1] | Proprietary | Good free prototyping tool. |
| **Rive** | Interactive vector animation + state machines | Would be ideal *if* WPF could play it | - | Web/desktop app + runtimes | Free tier INFERRED | - | Active | Proprietary editor | **No WPF runtime.** C# runtime is community-maintained, UWP-only, experimental in Windows Community Toolkit Labs. VERIFIED [RV1] |
| **Lottie / Bodymovin** | AE-to-JSON vector animation | Play a vector intro in WPF | Both | AE plugin + format | Free INFERRED [LT1] | AE extension | Active INFERRED | MIT INFERRED | Limited: no shader effects (no real chromatic aberration). |
| **LottieSharp** | Lottie player for WPF | Plays Lottie JSON in WPF | Code | NuGet | Free | `dotnet add package LottieSharp` INFERRED | MIT; 236 stars; **last commit 2025-06-09** VERIFIED [LS1] | MIT VERIFIED [LS1] | Only if a Lottie path is chosen; slow maintenance. SkiaSharp's Skottie is an alternative INFERRED. |
| **Jitter** | Browser motion design | Quick storyboard/animatic for the owner to approve | Duet (owner views) / owner | Web app | Free exports GIF, MP4, Lottie **with watermark**; 1080p/60fps need Pro; transparent WebM/GIF only Max/Ultra. VERIFIED [J1] | None | Active VERIFIED [J1] | Proprietary | Fast, but watermark on free. |
| **Motion Canvas** | TypeScript code-driven animation | Code-authored animatic | Duet or Code | npm library | Free | `npm init @motion-canvas@latest` INFERRED | **Last release v3.17.2, 2024-12-14** VERIFIED [MC1] | MIT INFERRED | Slowing down; Remotion or HTML artifact better. |
| **Theatre.js** | JS animation sequencer with studio UI | Timeline tuning for web prototypes | Duet | npm library | Free | npm INFERRED | **Last commit 2024-04-11** VERIFIED [TH1] | Apache-2.0/AGPL parts INFERRED | Stale; skip. |
| **Remotion** | React-based video rendering | Render a reference MP4 of the intro from code | Both (Duet can author; Code renders) | npm library | Free for individuals and orgs of up to 3 people, commercial use allowed; Company licence from USD 25/creator/mo. VERIFIED [RM1] | `npx create-video@latest` INFERRED | Active (license FAQ current) VERIFIED [RM1] | Remotion License VERIFIED [RM1] | Good for a shareable reference video; not needed in the app. |
| **Shadertoy** | Browser GLSL playground | Prototype chromatic aberration/glitch/ray shaders, then port to HLSL | Duet (owner views) | Web app | Free | None | Active INFERRED [ST1] | **Default licence for shaders there is CC BY-NC-SA 3.0** unless the author says otherwise INFERRED [ST1] | Great for prototyping; do not paste others' shaders into a commercial app. |
| **HTML/WebGL artifact in Duet** | A page Claude builds with a canvas/WebGL prototype | Owner approves the motion in a browser before Code ports it | Duet | Artifact | Free | None | n/a | Own work | Yes: fastest feedback loop, zero installs. INFERRED |

---

## (C) Implementation in WPF (.NET 10)

| Tool | What it does | Why useful here | Duet/Code | Type | Free / paid | Install | Maintained | Licence | Better? |
|---|---|---|---|---|---|---|---|---|---|
| **Storyboard / DoubleAnimation** (built in) | Timeline animation of any dependency property | Scale/zoom of play button, opacity masks, shader parameter animation | Code | Built-in WPF | Free | None | Ships with .NET 10 INFERRED | MIT (.NET) | Yes. Use first. |
| **ShaderEffect + HLSL** (built in) | Custom pixel shaders on any element | Chromatic aberration (RGB split), scanlines, glitch offsets, ray zoom blur | Code | Built-in WPF | Free | fxc.exe (Windows SDK) compiles `.fx` to `.ps` with `/T ps_3_0` | Built in | MIT (.NET) | Yes. Key facts: PS 3.0 gives 8 samplers, 224 float constants; `ps_3_sw` invalid; **PS 3.0 shaders do not run in software rendering** and are ignored on hardware without PS 3.0; invalid shaders throw no exception (hook `InvalidPixelShaderEncountered`). VERIFIED [W1] |
| **SkiaSharp.Views.WPF** | Skia 2D drawing surface for WPF | Only if the ray field needs thousands of procedural lines per frame | Code | NuGet | Free | `dotnet add package SkiaSharp.Views.WPF` INFERRED | **SkiaSharp 4.159.0, 2026-12-02** (repo now dotnet/SkiaSharp) VERIFIED [SK1] | MIT INFERRED | Fallback, not first choice. |
| **ComputeSharp.D2D1** | Write D2D1 pixel shaders in C# instead of HLSL | Nicer shader authoring | Code | NuGet | Free | - | **3.2.0, 2025-04-14** VERIFIED [CS1][CS2] | MIT INFERRED | **Not for WPF.** NuGet page does not mention WPF; UI integration packages are `.WinUI` and `.Uwp` only. VERIFIED [CS2] WPF would need custom D3D/D2D interop. Skip. |
| **Win2D** | Direct2D wrapper | - | - | NuGet | Free | - | Active | MIT INFERRED | **WinUI (Windows App SDK) only** per Microsoft docs. VERIFIED [W2D1] Skip for WPF. |
| **Vortice.Windows** (SharpDX successor) + D3DImage | Raw Direct3D 11/12 bindings; D3DImage hosts D3D9Ex surfaces in WPF | Only for a full GPU ray renderer | Code | NuGet | Free | - | Last commit 2026-12-14 ("4.0.0-beta ... only .net10.0 and .net11.0"); GitHub Releases page stale (2021). VERIFIED [VX1] | MIT INFERRED | Overkill. SharpDX itself is archived INFERRED. |
| **Microsoft.Xaml.Behaviors.Wpf** | Triggers/behaviors in XAML | Start intro storyboard on `Loaded` without code-behind | Code | NuGet | Free | `dotnet add package Microsoft.Xaml.Behaviors.Wpf` INFERRED | **1.1.161, 2026-09-15, added .NET 10 target** VERIFIED [XB1] | MIT INFERRED | Optional; `EventTrigger` in plain XAML already covers Loaded. |
| **WPF-UI** (lepoco) | Fluent controls for WPF | Not needed for the intro | Code | NuGet | Free | - | 4.3.0, 2026-05-04 VERIFIED [WU1] | MIT INFERRED | Not needed; only if EasyFlix already uses it. |
| **ModernWpf** | Fluent-ish styles | Not needed | Code | NuGet | Free | - | **Last release 0.9.6, 2022-06-25** VERIFIED [MW1] | MIT INFERRED | Do not add (stale). |
| **Shazzam** | Shader editor that generated WPF ShaderEffect C# | Was the go-to WPF shader tool | Code | Desktop app | Free | - | Only mirror found (Siyy/Shazzam) last pushed **2016-08-29**; original CodePlex site is gone. VERIFIED [SZ1] | UNKNOWN | Skip. Use Shadertoy/HTML prototype + fxc + hand-written ShaderEffect class. |
| **NAudio** | .NET audio library | "Whoosh/hit" sound synced to the play-button shot | Code | NuGet | Free | `dotnet add package NAudio` INFERRED | **3.4.0, 2026-12-17** VERIFIED [NA1] | MIT INFERRED | Only if mixing/low latency is needed; built-in `System.Media.SoundPlayer` or WPF `MediaPlayer` can play one WAV. INFERRED |
| **Geist font in-app** | Embed OFL font as resource | Wordmark "EasyFlix" under the logo | Code | Font | Free | Add .ttf as `Resource` | see (F) | OFL 1.1 VERIFIED [G1] | Yes. |

**Recommended WPF approach (INFERRED, from the verified capabilities above):** a splash `Window` (borderless, transparent) or an overlay `Grid` over the main window; the logo as XAML `Path` geometry (from SVG via Inkscape "Save as XAML" or manual conversion); a ray layer of `Path`/`Line` elements; one or two `ShaderEffect`s (RGB-split + glitch band offset + scanlines) with parameters animated by a `Storyboard`; an `OpacityMask` (radial/linear gradient or `VisualBrush`) on the ray layer so the app shows through; then remove the overlay. Check `RenderCapability.Tier` / `IsPixelShaderVersionSupported(3,0)` and fall back to a plain fade for software rendering (RDP, VMs) INFERRED, because PS 3.0 shaders are ignored there VERIFIED [W1].

---

## (D) Claude skills, plugins and MCP servers

| Item | What it does | Why useful here | Duet/Code | Type | Free / paid / keys | Install | Maintained | Licence | Better? |
|---|---|---|---|---|---|---|---|---|---|
| **anthropics/skills** | Official skill repo. Folders: academy-guide, **algorithmic-art**, brand-guidelines, **canvas-design**, claude-api, discernment-nudge, doc-coauthoring, docx, **frontend-design**, internal-comms, mcp-builder, pdf, pptx, skill-creator, **slack-gif-creator**, **theme-factory**, **web-artifacts-builder**, **webapp-testing**, xlsx. VERIFIED [SK-A1] | algorithmic-art / canvas-design for generative ray art and posters; web-artifacts-builder for the HTML motion prototype; webapp-testing for checking it | Both | Skills (also a plugin marketplace) | Free | Code: `/plugin marketplace add anthropics/skills` then `/plugin install` VERIFIED [CC1] | **Last commit 2026-12-22** VERIFIED [SK-A2] | "Many" skills Apache 2.0; README says skills are for demonstration/education VERIFIED [SK-A1] | Yes, free and official. |
| **claude-plugins-official** marketplace | Official Claude Code plugin catalog, added by default; `claude-code-plugins` and `claude-community` marketplaces are deprecated. VERIFIED [CC1] | Find Figma/Playwright and similar plugins | Code (and claude.ai sync) | Plugin marketplace | Free catalog | `/plugin` Discover tab, or `claude plugin install <name>@claude-plugins-official` VERIFIED [CC1] | Active VERIFIED [CC1] | Per plugin | Use this, not deprecated ones. |
| **Skills already in this Duet session** | choom-skills:apple-design, emil-design-eng, improve-animations, impeccable, taste-skill; figma:figma-shaders, figma-implement-motion, figma-use-motion. VERIFIED (session skill list) | Apple-style fluid motion and "not vibe-coded" polish critique | Duet | Skills | Free | Already loaded | n/a | n/a | Use for design critique of the motion spec. |
| **Figma MCP server** (Dev Mode / remote) | Lets Claude read Figma designs and write to canvas | Pull exact paths/colours of the final mark into Code | Both | MCP server | **Starter plan: 20 calls/month**; Pro Full seat 5,000/day; Dev seat 200/day; write tools exempt from limits. VERIFIED [FG1] | Via Figma plugin/connector INFERRED | Active VERIFIED [FG1] | Figma terms | Only useful if designing in Figma; free quota small. |
| **Blender MCP** (ahujasid) | Lets Claude drive a local Blender | Code could build the TV + materials scene in Blender by prompt | Code only (needs local Blender) | MCP server (Python) + Blender add-on | Free; no API key INFERRED | Repo README (uvx) INFERRED | Repo renamed to **ahujasid/mcp-for-blender**; last commit **2026-12-29**; no GitHub releases VERIFIED [BM1] | MIT INFERRED | Useful; note it runs Python code in Blender (review before running). |
| **Playwright MCP** (Microsoft) | Browser automation for agents | Code can open the HTML prototype, screenshot frames | Code (Duet has its own browser) | MCP server (npm) | Free | `claude mcp add playwright npx @playwright/mcp@latest` INFERRED; pin `npx @playwright/mcp@0.0.88` VERIFIED [PW1] | **v0.0.88, 2026-12-17** VERIFIED [PW1] | Apache-2.0 INFERRED | Yes, for verifying web prototypes; not for WPF windows. |
| **Recraft MCP** (official, remote) | Generate images and SVGs, vectorize, upscale, remove background | Duet or Code generates/vectorizes logo drafts directly into files | Both | Remote MCP (OAuth) | Uses Recraft credits: free 30/day up to 100/month; same ownership rules as Recraft plan. VERIFIED [R1][R2] | Duet: add custom connector `https://mcp.recraft.ai/mcp`. Code: `claude mcp add --transport http recraft https://mcp.recraft.ai/mcp` then `/mcp` to sign in. VERIFIED [R2] | Active VERIFIED [R2] | See Recraft | Yes: the one reputable image-gen MCP confirmed this pass. |
| **Other image-generation MCPs** | - | - | - | - | - | - | - | - | UNKNOWN. None verified as reputable this pass; Recraft's is vendor-official. |

---

## (E) Verification and recording

| Tool | What it does | Why useful here | Duet/Code | Type | Free / paid | Install | Maintained | Licence | Better? |
|---|---|---|---|---|---|---|---|---|---|
| **ScreenToGif** | Record screen region to GIF/video, frame editor | Record the WPF intro and step through frames to check the glitch timing | Code (owner's PC) | Desktop app | Free | `winget install NickeManarin.ScreenToGif` INFERRED | **2.43.4, 2026-12-29** (fixes a .NET 11 crash) VERIFIED [SG1] | MS-PL INFERRED | Yes for frame-by-frame review. |
| **OBS Studio** | Screen/window capture to MP4 | High-quality 60fps capture of the intro | Code (owner's PC) | Desktop app | Free | `winget install OBSProject.OBSStudio` INFERRED [OB1] | Active INFERRED | GPL INFERRED | Best quality capture. |
| **FFmpeg** | Video CLI | Trim, convert to MP4/WebM, extract frames for Claude to inspect; `gdigrab`/`ddagrab` desktop capture | Both (Duet sandbox can process uploaded video) | CLI | Free | `winget install Gyan.FFmpeg` INFERRED [FF1] | Active INFERRED | LGPL/GPL INFERRED | Yes; lets Code record without a GUI. |
| **Windows Graphics Capture API** | OS API to capture a window | Automated capture from a test harness | Code | Windows API | Free | Built into Windows 10 1803+ INFERRED [WGC1] | Active | n/a | Only if automating; FFmpeg/OBS simpler. |
| **WPF performance tools** | Visual Studio profiler / `RenderCapability.Tier` check | Confirm the shader runs in hardware mode | Code | Built in | Free | None | n/a | n/a | Required check (see C). INFERRED |

---

## (F) Typography

| Font | Look | Licence | Where | Verified? |
|---|---|---|---|---|
| **Geist** (Vercel + basement.studio) | Clean, premium sans for "EasyFlix" wordmark | **SIL OFL 1.1** - may be embedded/bundled with software; cannot be sold alone; keep licence text with it. VERIFIED [G1] | github.com/vercel/geist-font releases; also Google Fonts INFERRED | VERIFIED licence |
| **Geist Mono** | Monospace companion | Same repo/licence INFERRED [G1] | same | INFERRED |
| **Departure Mono** | Pixel-ish retro mono, good CRT accent; "set size in increments of 11px" | **SIL OFL**; v1.500, 2025-05-25 VERIFIED [DM1] | departuremono.com / GitHub release | VERIFIED |
| **VT323** | Classic terminal/CRT bitmap look | OFL INFERRED [GF1] | Google Fonts | INFERRED |
| **Space Mono** | Retro-futurist mono | OFL INFERRED [GF1] | Google Fonts | INFERRED |

Suggested pairing (INFERRED): Geist for the wordmark (premium, matches "sleek, not AI-looking"), Departure Mono only for tiny CRT-style accents (e.g., a channel number) if any.

---

## Ranked shortlist: 10 most valuable

| # | Item | Why | Who |
|---|---|---|---|
| 1 | **WPF ShaderEffect (HLSL ps_3_0) + Storyboard** | Does chromatic aberration, glitch bands, scanlines and zoom with no new dependency; verified limits known | Code |
| 2 | **Recraft (web + official MCP), paid tier for the final** | Only AI tool here that outputs real SVG; MCP works from both environments; free tier cannot legally be the final logo | Duet drafts, owner pays once for final |
| 3 | **HTML/WebGL prototype artifact in Duet** (+ anthropics/skills web-artifacts-builder / algorithmic-art) | Owner approves motion in a browser before any C# is written | Duet |
| 4 | **Blender (EEVEE) + Blender MCP** | Free, real molten-metal and liquid-glass materials for the TV render; Code can drive it by prompt | Code |
| 5 | **Inkscape + SVGO** | Clean SVG, export XAML/PNG/ICO sizes | Code (SVGO also Duet) |
| 6 | **vtracer** | Turns raster concepts (Midjourney/Firefly/Blender renders) into paths; fresh 1.1.0 release | Both |
| 7 | **Geist (OFL)** | Premium wordmark font, safe to embed | Both |
| 8 | **ScreenToGif / OBS / FFmpeg** | Record and frame-check the real intro; FFmpeg extracts frames for Claude review | Code |
| 9 | **Shadertoy (prototype only)** | Fast GLSL iteration, then port by hand to HLSL | Duet / owner |
| 10 | **Design skills already in Duet** (apple-design, emil-design-eng, figma-shaders) | Motion critique against "sleek, not vibe-coded" | Duet |

## Install / activate before implementation

Code (Windows PC):
1. Windows SDK for **fxc.exe** (Visual Studio Installer -> Individual components -> Windows 11 SDK). INFERRED. Typical path `C:\Program Files (x86)\Windows Kits\10\bin\<ver>\x64\fxc.exe`. Compile: `fxc /T ps_3_0 /E main /Fo Aberration.ps Aberration.fx` (flag `ps_3_0` VERIFIED [W1]; other flags per fxc docs [FXC1]).
2. `winget install Inkscape.Inkscape` INFERRED.
3. `winget install BlenderFoundation.Blender` INFERRED (only if doing the 3D material render).
4. Blender MCP: follow README at github.com/ahujasid/mcp-for-blender (add-on + `uvx` server) INFERRED [BM1].
5. `winget install NickeManarin.ScreenToGif`, `winget install Gyan.FFmpeg` (optionally `OBSProject.OBSStudio`) INFERRED.
6. Recraft MCP: `claude mcp add --transport http recraft https://mcp.recraft.ai/mcp` then `/mcp` to sign in. VERIFIED [R2]
7. Playwright MCP (only for web prototype checks): `claude mcp add playwright npx @playwright/mcp@0.0.88` INFERRED syntax; package/version VERIFIED [PW1].
8. Skills marketplace: `/plugin marketplace add anthropics/skills` VERIFIED [CC1].
9. NuGet only if needed: `dotnet add package NAudio` (sound with mixing), `dotnet add package Microsoft.Xaml.Behaviors.Wpf` (optional). Neither required for a first version.
10. Download Geist from github.com/vercel/geist-font releases and add the `.ttf` + `OFL.txt` to the project. VERIFIED licence [G1].

Duet:
- Add Recraft as a custom connector with URL `https://mcp.recraft.ai/mcp` (OAuth sign-in by owner). VERIFIED [R2]
- No install needed for HTML prototypes or the design skills already present.

## Do not use

| Item | Reason |
|---|---|
| **Recraft Free plan output as the final logo** | Recraft owns it, it is public, no commercial licence. VERIFIED [R1] |
| **BrandCrowd / Design.com templates** | Non-exclusive template designs (BrandCrowd verified [D3]); weak for trademark; generic. |
| **Dreamina for the final mark** | Raster only, no ownership statement. VERIFIED [D1] |
| **ailogogenerator.online** | Unknown operator, SVG and commercial rights only on paid Pro. VERIFIED [D2] |
| **Looka Basic** | 1000px PNG only, no vector. VERIFIED [D5] |
| **Ideogram free/PAYG for private work** | Outputs are public; new accounts have zero free credits. VERIFIED [I1] |
| **Rive for the WPF intro** | No WPF runtime; C# runtime is community, UWP, experimental. VERIFIED [RV1] |
| **Win2D, ComputeSharp.D2D1 UI packages** | WinUI/UWP targets, not WPF. VERIFIED [W2D1][CS2] |
| **Shazzam** | Abandoned (2016 mirror). VERIFIED [SZ1] |
| **ModernWpf** | Last release 2022; not needed. VERIFIED [MW1] |
| **Theatre.js, Motion Canvas** | Stale (2024). VERIFIED [TH1][MC1] |
| **Copying Shadertoy shaders verbatim** | Default CC BY-NC-SA (non-commercial). INFERRED [ST1] - write own shader. |
| **SharpDX** | Archived; Vortice is its successor, and neither is needed here. INFERRED |
| **`claude-code-plugins` / `claude-community` marketplaces** | Deprecated. VERIFIED [CC1] |
| **Jitter free tier for final deliverables** | Watermarked exports. VERIFIED [J1] |

---

## Sources

Logo generators and image tools
- [D1] https://dreamina.capcut.com/ai-image/ai-logo-makers-dreamina-tools-2026 (VERIFIED)
- [D2] https://dokeyai.com/item/ailogogenerator-online (VERIFIED, directory listing, not vendor)
- [D3] https://crazyegg.com/blog/brandcrowd-review (VERIFIED, third-party review)
- [D4] https://www.techradar.com/pro/software-services/design-com-logo-maker-review (VERIFIED)
- [D5] https://help.looka.com/en/articles/485739-what-s-included-in-each-of-the-packages (VERIFIED)
- [R1] https://www.recraft.ai/docs/plans-and-billing/commercial-rights-and-ownership.md (VERIFIED)
- [R2] https://www.recraft.ai/docs/mcp-reference/remote-server.md (VERIFIED)
- [R3] https://recraft.ai/pricing (not fetched)
- [F1] https://www.adobe.com/products/firefly/plans.html?locale=en_US (VERIFIED; prices shown in JPY)
- [M1] https://docs.midjourney.com/hc/en-us/articles/27870375276557-Using-Images-Commercially (VERIFIED)
- [I1] https://docs.ideogram.ai/plans-and-pricing/available-plans (VERIFIED)
- [K1] https://www.activepieces.com/blog/kittl-pricing-2026-plans-tokens-and-export-limits.md (VERIFIED, third-party)
- [FG1] https://developers.figma.com/docs/figma-mcp-server/rate-limits-access/ (VERIFIED)
- [IN1] https://inkscape.org (INFERRED, not fetched)
- [SV1] https://github.com/svg/svgo and https://jakearchibald.github.io/svgomg/ (INFERRED, not fetched)
- [VT1] https://github.com/visioncortex/vtracer/releases/tag/1.1.0 (VERIFIED)
- [PT1] https://potrace.sourceforge.net (INFERRED, not fetched)

Animation
- [AE1] https://videocopilot.net/blog/2016/03/new-plug-in-saber-now-available-100-free (title only, INFERRED)
- [AE2] https://aescripts.com/deep-glow/ (VERIFIED)
- [BL1] https://www.blender.org (INFERRED, not fetched)
- [CV1] https://cavalry.studio/en/ (VERIFIED; redirected from cavalry.scenegroup.co/pricing)
- [RV1] https://rive.app/docs/runtimes/community-runtimes/c-sharp (VERIFIED)
- [LT1] https://airbnb.io/lottie (INFERRED, not fetched)
- [LS1] https://github.com/quicoli/LottieSharp (VERIFIED via GitHub API)
- [J1] https://help.jitter.video/en/articles/5369843-export-your-work (VERIFIED)
- [MC1] https://github.com/motion-canvas/motion-canvas/releases/tag/v3.17.2 (VERIFIED)
- [TH1] https://github.com/theatre-js/theatre (VERIFIED via GitHub API, last commit)
- [RM1] https://www.remotion.dev/docs/license/faq (VERIFIED)
- [ST1] https://www.shadertoy.com/terms (INFERRED, not fetched)

WPF implementation
- [W1] https://learn.microsoft.com/dotnet/api/system.windows.media.effects.shadereffect (VERIFIED)
- [FXC1] https://learn.microsoft.com/en-ie/Windows/Win32/direct3dtools/dx-graphics-tools-fxc-syntax (not fetched)
- [SK1] https://github.com/dotnet/SkiaSharp/releases/tag/v4.159.0 (VERIFIED)
- [CS1] https://github.com/Sergio0694/ComputeSharp/releases/tag/v3.2.0 (VERIFIED)
- [CS2] https://www.nuget.org/packages/ComputeSharp.D2D1 (VERIFIED)
- [W2D1] https://learn.microsoft.com/en-us/windows/apps/develop/win2d (VERIFIED)
- [VX1] https://github.com/amerkoleci/Vortice.Windows/commit/df396c9f568c7e94a967f7da4b7f3d9e921b1604 (VERIFIED)
- [XB1] https://github.com/microsoft/XamlBehaviorsWpf/releases/tag/v1.1.161 (VERIFIED)
- [WU1] https://github.com/lepoco/wpfui/releases/tag/4.3.0 (VERIFIED)
- [MW1] https://github.com/Kinnara/ModernWpf/releases/tag/v0.9.6 (VERIFIED)
- [SZ1] https://github.com/Siyy/Shazzam (VERIFIED via GitHub API, pushed 2016-08-29)
- [NA1] https://github.com/naudio/NAudio/releases/tag/v3.4.0 (VERIFIED)

Claude side
- [SK-A1] https://github.com/anthropics/skills (VERIFIED; folder list via GitHub API)
- [SK-A2] https://github.com/anthropics/skills/commit/719bc4d770751e89b8937629f83a2f87bcdef070 (VERIFIED)
- [CC1] https://code.claude.com/docs/en/plugins/anthropic-marketplaces.md (VERIFIED)
- [BM1] https://github.com/ahujasid/mcp-for-blender (VERIFIED via GitHub API; old name ahujasid/blender-mcp)
- [PW1] https://github.com/microsoft/playwright-mcp/releases/tag/v0.0.88 (VERIFIED)

Recording
- [SG1] https://github.com/NickeManarin/ScreenToGif/releases/tag/2.43.4 (VERIFIED)
- [OB1] https://obsproject.com (INFERRED, not fetched)
- [FF1] https://ffmpeg.org (INFERRED, not fetched)
- [WGC1] https://learn.microsoft.com/windows/uwp/audio-video-camera/screen-capture (INFERRED, not fetched)

Typography
- [G1] https://github.com/vercel/geist-font/blob/main/LICENSE.txt (VERIFIED)
- [DM1] https://github.com/rektdeckard/departure-mono/releases/tag/v1.500 (VERIFIED)
- [GF1] https://fonts.google.com (INFERRED, not fetched; VT323 and Space Mono licences not checked)

Not checked this pass (kept INFERRED/UNKNOWN above): Inkscape, potrace, SVGO, Blender, After Effects pricing, Bodymovin, Shadertoy terms, OBS, FFmpeg, Windows Graphics Capture, VT323/Space Mono licences, winget package IDs, Kittl and Design.com ownership terms, Figma free-plan write-to-canvas access.
