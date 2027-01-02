# How the zoom into the N works: technical breakdown

Deep-dive pass A. Everything here is **INFERRED** from the verified facts in `NETFLIX_IDENT_DEEP_DIVE.md`, the shot list [AV1] and the recreations in `RECREATIONS_AND_SOURCE_CODE.md`. It is not Netflix's or Imaginary Forces' production method, which is not public. I did not step through the video frame by frame (NOT RUN); where a point needs that, it says so.

## A. The logo

- **Parts:** three strokes: left upright, diagonal, right upright. The diagonal sits in front in the brighter red; the uprights are a deeper red, so it reads as one ribbon folded twice. VERIFIED for the static symbol [DR1].
- **Why it survives the effect:** the shading is just two flat reds and a soft shadow where the diagonal crosses. No outlines, no gradients. A shape this simple still reads when every stroke is replaced by a bundle of lines.
- **The key construction (INFERRED):** each stroke behaves as a **bundle of many thin emissive strands lying side by side, parallel to the stroke**. From far away they merge into one flat red band. Bonfati's CSS version builds exactly this: each stroke is a "helper" box, and its fill is 31 vertical "fur" strips with their own gradients [BF1].

## B. The transition, step by step

| Step | What the viewer sees | How to build it |
|---|---|---|
| 1. Draw | The N paints on stroke by stroke. | A wipe per stroke (clip or mask moving along the stroke). Bonfati: a brush of fur strips sliding up (`brush-moving`, `translateY(0 → -100%)`), strokes staggered 0.5/0.8/1.2 s. Android version: three clip-path wipes, 250 ms each, offsets 0/250/500 ms [TC1]. |
| 2. Approach | The N grows. | Either the camera dollies forward or the logo scales up. In 2D these look the same until depth appears. Bonfati scales the container 1 → 15 over 3.5 s, `ease-in` [BF1]. |
| 3. Split | The stroke separates into coloured lines. | Three things together, not a dissolve: (a) the **red tint fades** off each strand, showing its own colour; (b) strands **spread apart** so gaps open; (c) strands sit at **different depths**, so as the camera moves they drift apart by parallax. (c) is what makes it look dimensional rather than a cross-fade. |
| 4. Enter | We go inside one stroke (the leftmost). | The camera aims at one stroke and keeps going; the other strokes leave the frame. Inside, the strands now fill the view. |
| 5. Pass through | Lines rush past; back to black. | Strands nearest the camera get wide and fast (perspective) and leave the frame sideways. Bonfati's lights move outward (`±120px`, `scaleX(3)`) to "open a gap in the middle so they avoid the camera" [BF1]. |

**Camera or scale?** In a true 3D scene it is a camera move (a dolly), because parallax between strands at different depths is visible. A pure 2D scale cannot give parallax, which is why 2D recreations fake it by moving strands outward on their own. Confirming Netflix's exact camera path needs frame-by-frame viewing: NOT RUN.

**Why it does not look like a dissolve:** nothing fades into something else. The same objects are on screen the whole time; they only change colour, spacing and depth. The eye follows them, so it feels continuous.

**Motion blur and light:** fast near strands stretch along their motion; emissive strands with bloom on black give the glow. Exposure falls off with distance so the far end of the tunnel stays dark and gives depth.

## C. The coloured environment

What makes a line field read as a deep space (INFERRED, standard motion-design practice, consistent with the recreations):

| Element | Role | Static or moving |
|---|---|---|
| Thin emissive strands (cuboids or ribbons), parallel to the stroke | the "inside" of the logo | static in world space; the camera moves |
| A few thick beams | scale reference, rhythm | static |
| Depth spread (strands placed over a long z range) | gives parallax | static |
| Colour by position (hue along x, brightness by depth) | the spectrum; reads as order, not noise | static |
| Bloom / glow | light, richness | render setting |
| Motion blur | speed | render setting |
| Light haze (thin volumetric, optional) | soft depth | static |
| Procedural jitter (width, spacing, brightness) | avoids a fake regular look | set once, seeded |
| Particles | optional sparkle; easy to overdo | sparse, slow |

**Rule: the world stays still, the camera moves.** That is what makes it feel like travelling. Animate the strands only for the split (tint off, small spread) and let the camera do the rest.

**How to make the lines come from within the logo (the owner's key question):**
1. Build the logo stroke **out of the strands** from the start. Do not place a logo in front of a line field.
2. Give every strand a tint uniform `t` (0 = logo colour, 1 = own colour). At `t = 0` the bundle is a flat logo stroke.
3. Keep the bundle tight at a distance and spread its strands through depth (a short z range). From far the depth is invisible; close up, parallax pulls them apart.
4. Animate `t` from 0 to 1 only as the camera reaches the stroke, so the colour appears exactly where the eye is looking.
5. Keep the strands going in the stroke's own direction and extend them far past its ends, so once inside, the "stroke" becomes the whole tunnel.

## D. Three ways to build it

| | 3D scene (Blender) | 2.5D layers | Pure CSS/vector 2D |
|---|---|---|---|
| Strands | instanced cuboids (Geometry Nodes, "Instance on Points", seeded random width/colour/z) | 3 to 6 pre-rendered strand layers at different depths | divs or paths |
| Camera | real dolly, focal length 35 to 50 mm | each layer scaled by its own depth factor `s = z0/(z0 − dz)` | one scale on the container |
| Parallax | real | approximate, convincing for a short move | none, faked by sideways motion |
| Bloom / motion blur | EEVEE or Cycles + compositor | baked into layers | box-shadow glow only |
| Quality | highest | high | low to medium |

Pass C compares these against WPF and picks one.

## E. For EasyFlix (leads into pass B)

- Whatever mark EasyFlix picks, its strokes must be **bundles of lines** so the same trick works from inside its own geometry. Our play button already has 7 spectrum bars: that is the seed.
- EasyFlix's own meaning for the lines should come from a CRT: **scanlines and phosphor stripes**. A screen is literally made of coloured lines. That is a reason, not a borrowed look, and it is different from Netflix's vertical ribbons.
- The owner's note on round 8 matches this: the play should not swallow the camera; it should **pass us**, and its lines should engulf the screen. In a 3D build that is the camera flying through the play's own bars.

## Sources

[AV1] https://www.avid.wiki/Netflix_Originals · [DR1] https://www.designrush.com/best-designs/logo/netflix-n-logo · [BF1] https://dev.to/claudiobonfati/netflix-intro-animation-pure-css-1m0c and the copy of its pen, https://gist.github.com/martinfabian-pixel/404c8d75aa97184fc111ba4e6161495c · [TC1] https://www.thisischris.dev/projects/project-2/
