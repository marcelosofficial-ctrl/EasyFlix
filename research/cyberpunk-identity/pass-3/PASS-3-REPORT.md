# Pass 3: tools, skills, plugins and workflows

Date: 2027-01-01. The full tables are in `research-tools.md` in this folder. For each tool they cover what it does, where it works, its type, cost, install effort, maintenance date, licence and alternatives.

## The AI logo sites from the owner's search screenshot (checked as claims)

| Site | What the research found | Verdict |
|---|---|---|
| Dreamina (CapCut) | PNG only, with no ownership statement for outputs. VERIFIED | Fine for mood boards, not for the final logo. |
| ailogogenerator.online | The operator is not named. SVG and commercial use are only on the paid Pro plan. VERIFIED (directory listing) | Avoid. |
| BrandCrowd | Templates are non-exclusive, so other businesses can use the same design. VERIFIED (third-party review) | Avoid for a brand you want to own. |
| Design.com | Sells templates. The review didn't cover who owns the result. UNKNOWN | Same concern as BrandCrowd. |

The screenshot's claim that these tools "generate [cyberpunk logos] in seconds" is true, but what they make is generic: neon, circuits and template layouts, which is exactly the cliché list from Pass 1. **Recraft** is the only AI route that gives a real SVG, and it has an official MCP server usable from both Duet and Code. On its free plan Recraft owns the images and they are public, so a final logo made there needs a paid plan. VERIFIED.

## Ranked shortlist

| # | Tool | Use | Where |
|---|---|---|---|
| 1 | Built-in WPF: layered vector shapes, transforms, `OpacityMask`, Storyboard or a frame clock; optional `ShaderEffect` (fxc, ps_2_0/ps_3_0) | Builds the whole intro with no new NuGet | Code |
| 2 | Recraft (+ official MCP), paid only for a final | Vector logo alternatives if the owner wants AI options | Duet for drafts |
| 3 | Rendered storyboard frames and, if wanted, an HTML prototype | Approve the look before C# | Duet (done: `storyboard/`) |
| 4 | Blender (EEVEE) + Blender MCP (`ahujasid/mcp-for-blender`, updated 2026-12-29) | A true molten-metal and glass render of the TV for the website hero or a poster | Code |
| 5 | Inkscape + SVGO | Clean SVGs; Inkscape can save XAML | Code |
| 6 | vtracer 1.1.0 (2026-12-25) | Turn raster concepts into vectors | Both |
| 7 | Geist (OFL) | Wordmark font, safe to bundle | Both |
| 8 | ScreenToGif 2.43.4 / OBS / FFmpeg | Record the intro and pull frames to compare with the storyboard | Code |
| 9 | Shadertoy | Prototype a shader fast, then write our own HLSL (its default licence is non-commercial, so don't copy shaders) | Duet or owner |
| 10 | Skills already installed: apple-design, emil-design-eng, taste-skill, impeccable | Critique motion and polish | Both |

## Do not use

- Rive for WPF: there is no WPF runtime. VERIFIED
- Win2D and ComputeSharp.D2D1 UI: they target WinUI/UWP. VERIFIED
- Shazzam: abandoned; the last copy found is from 2016. VERIFIED
- LottieSharp: last commit 2025-06. VERIFIED
- D3DImage interop: too costly for a 2 s intro. VERIFIED (Microsoft Learn)
- Free-tier Recraft, Ideogram or Jitter output as final assets: licence or watermark problems. VERIFIED
- The deprecated `claude-code-plugins` and `claude-community` marketplaces. VERIFIED

## What to install before the build

Nothing is required for the chosen build. It is XAML and C# only. The installs below are optional; confirm each `winget` ID with `winget search` first (the IDs are INFERRED).
- Only if the shader step is used: the Windows SDK, for `fxc.exe`.
- For recording: ScreenToGif or OBS, and FFmpeg.
- For a 3D hero render of the TV: Blender and the Blender MCP.
- For AI logo drafts: the Recraft MCP (`claude mcp add --transport http recraft https://mcp.recraft.ai/mcp`, VERIFIED in Recraft's docs).

Nothing was installed or signed up for during this research.
