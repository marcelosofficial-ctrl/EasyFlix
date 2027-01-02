# Recreations and source code

Deep-dive pass A. None of these is Netflix's source. Each is an independent recreation. Licences are what the source states; where it states none, reuse is not allowed without asking the author.

## 1. Claudio Bonfati, "Netflix intro animation, pure CSS" (DEV + CodePen `mdryxPv`)

- **Links:** article https://dev.to/claudiobonfati/netflix-intro-animation-pure-css-1m0c ; pen https://codepen.io/claudio_bonfati/pen/mdryxPv ; a copy at https://gist.github.com/martinfabian-pixel/404c8d75aa97184fc111ba4e6161495c (the gist itself says it is a copy of the pen).
- **Licence:** the pen is **MIT** (CodePen's pen licence page for `mdryxPv`). VERIFIED. The gist copy adds nothing of its own.
- **Inspected (from the gist copy; VERIFIED unless marked):**
  - HTML: a `<netflixintro letter="N">` with four `helper` divs; each helper has an `effect-brush` of 31 `fur-N` spans, and an `effect-lumieres` with 28 `lamp` spans. No JavaScript (`script.js` is only a comment). Sass for loops and `random()`.
  - Container: 300×300 px, `zoom-in` 3.5 s, delay 0.5 s, `ease-in`, forwards; `zoom-in` is `scale(1) → scale(15)`; `transform-origin: 30% center` for N (aims the zoom at the left stroke).
  - Strokes for N: helper-1 (left upright, 19.5% wide, left 22.4%), helper-2 (right upright, left 57.8%), helper-3 (diagonal, 19% wide, 150% tall, `rotate(-19.5deg)`, soft shadow). Brush reveal `brush-moving` (`translateY(0) → translateY(-100%)`), 2 to 2.5 s, delays 0.5, 0.8, 1.2 s.
  - Fur: 31 absolutely placed strips whose widths (about 1% to 6%) add up across the stroke; each is `linear-gradient(to bottom, #e40913 … X%, transparent …)` with X from 9% to 47%: the ragged brush edge.
  - Lights: 28 lamps per stroke, each a vertical strip 1.1% to 2.4% wide, a saturated colour (for example `#ff00bf`, `#04fd8f`, `#01ffff`, `#a201ff`, `#0078fe`), a glow `box-shadow`. Odd lamps `lumieres-moving-left`, even ones `-right`: `translate(0) → ±10px → ±60px → ±120px scaleX(3)`, 5 s, random delay 0 to 2 s. `effect-lumieres` fades in (`showing-lumieres` 2 s, delay 1.6 s).
  - Not read: the exact keyframes of `fading-lumieres-box` and the last step of `showing-lumieres` (page text cut). UNKNOWN.
- **Gets right:** the lights live inside the stroke box, not behind the logo; they spread sideways to "avoid the camera"; the zoom is aimed at one stroke; strong staggered timing.
- **Gets wrong:** no real depth or parallax (one container scale); no motion blur; the red is a flat box fading; uses Netflix's logo image and colours (fine as a study, not reusable as a brand).
- **Reusable for EasyFlix:** the *techniques* (strand strips inside a stroke box, a tint that fades off, sideways spread to open a path, a zoom aimed at one stroke through `transform-origin`). MIT allows copying code with the notice kept; we only need the ideas. Do not use the Netflix image or colours.

## 2. Chris (thisischris.dev), Android splash screen recreation

- **Link:** https://www.thisischris.dev/projects/project-2/
- **Technique (VERIFIED):** the public brand SVG cut from 103 paths / 40 KB to 11 paths / about 5 KB; an Android vector drawable; three clip-path wipes animated with `objectAnimator` (`left_clip` up, `diag_clip` toward bottom-right, `right_clip` up), 250 ms each, at 0/250/500 ms; the first accelerates, the others are linear; hooked into the AndroidX SplashScreen API.
- **Why it matters for us:** the author **rejected GIF, video and Lottie** because a splash must start at cold launch, and cut path count for speed. Same constraint as EasyFlix's startup (pass C).
- **Gets right:** the draw-on, tiny and fast. **Does not do:** the zoom or the colours at all.
- **Licence:** none stated; no repository linked. Use as a reference only.

## 3. Raghav Venkat, "Creating the Netflix logo animation in Blender" (BlenderNation)

- **Link:** https://www.blendernation.com/2020/11/14/creating-the-netflix-logo-animation-in-blender/
- **What it covers (VERIFIED, table of contents only):** modelling the logo, a logo rework, two lighting setups, camera setup, colour and material animation, animating the first letter then copying it, post-processing, render and export. Project files sold through Gumroad.
- **Not inspected:** the video and files (paid). Licence of the files: UNKNOWN. Treat as a workflow reference only.

## 4. Reddit r/blender "Netflix intro animation"

- https://www.reddit.com/r/blender/comments/xdxuhr/netflix_intro_animation/ : **blocked** for this browser (site refused). NOT READ.

## 5. mrchaarlie/Netflix-Logo (GitHub)

- https://github.com/mrchaarlie/Netflix-Logo : the fetch service's GitHub limit stopped both tries (the limit is the fetch service's, not GitHub's). NOT READ. Pass C can retry.

## 6. Geometry Nodes references (YouTube, not Netflix-specific)

- https://www.youtube.com/watch?v=V8JdlvpkUcg : "Blender – Stunning Geo-Nodes Logo Effect", CG Cookie. VERIFIED title and author.
- https://www.youtube.com/watch?v=oC6guqEK9J4 : "Particle Flow Logo Animation in Blender (Geometry Nodes Tutorial)", Ducky 3D. VERIFIED title and author.
- Videos not watched here (NOT RUN). Both teach the relevant tool (instancing on points, attributes for colour and delay), not the Netflix look.

## 7. Searched, not useful

- "Netflix Dark opening effect" (Canvas 2D mirrored image, https://itnext.io/recreating-the-netflixs-dark-opening-effect-in-html-javascript-4f06e17b88dd): a different show's title, not the ident.
- GitHub/WebGL searches turned up no serious three.js or shader recreation of the ident. INFERRED: most public recreations are CSS or After Effects/Blender videos.

## Summary for EasyFlix

| Recreation | Technique worth keeping | Licence |
|---|---|---|
| Bonfati CSS | strands inside the stroke, tint-off, spread to open a path, aimed zoom | MIT |
| thisischris splash | tiny vector draw-on; no video at cold start | none stated |
| Venkat Blender | a full 3D workflow order | files UNKNOWN |

No recreation does real parallax in real time. That is the gap EasyFlix's build has to solve (pass C: pre-rendered 3D or a 2.5D layer stack).
