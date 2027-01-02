"""Round 8 playable concept: the rebuilt version A, two clear flickers, nothing lit but the antenna while the glass
is off, the play bursting out of the glass with shards, and its lines as a window onto the app.
Writes ../prototype/ (index.html, layers/, sound/, cue-sheet.json, test-dark.mjs) and ../round-9/CUE-SHEET.md, and the dive frames in ../round-9/frames/."""
import json, math, os, shutil
from PIL import Image, ImageDraw, ImageFilter
import make_r7 as R7            # sound synthesis (imports the round-6/7 scene code, re-hooked below)
import make_r8 as G
import make_projection as P
import make_storyboard as S
import make_storyboard2 as V
import make_storyboard3 as T3
import sys

# make_r7 pointed the scene code at round 6; point it back at round 8
P.M = G
P.CAM = dict(P.CAM, f=1060.0, cy=S.H / 2 - 20)
P.SX, P.SY, P.SW, P.SH, P.SR = G.glass_rect()
P.GLASS = dict(x0=G.GX - 50, x1=G.GX + G.WG - 50, y0=G.FLOOR - (G.GY + G.HG), y1=G.FLOOR - G.GY)
P.TITLE = dict(x0=-G.TITLE_W / 2, x1=G.TITLE_W / 2, z_far=-G.LEG, z_near=-G.LEG - G.TITLE_D)
P.tanker_paths = G.tanker_paths_optical
P._TEX = None
G.OX, G.OY, G.KX, G.KY = P.tv_affine()
T3.G, T3.OX, T3.OY, T3.SIZE = G, G.OX, G.OY, G.KX * 100

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'prototype')
W, H = S.W, S.H

CUES = {
    'title': 'EasyFlix OPEN, round 9 concept (version A, the dive into the play)',
    'frame': [W, H], 'gate_ms': 1000, 'usable_ms': 1260, 'end_ms': 1360,
    'why_this_long': 'A warm start of the real app is ready in about 1.0 to 1.2 s (measured). The app is visible inside and behind the lines from the breakout (760 ms) and is usable at 1.26 s. A cold first start (about 3 s) holds inside the lines until ready.',
    'glass': [[0, 0], [80, 0], [80, 0.75], [170, 0.75], [170, 0], [260, 0], [260, 0.85], [340, 0.85], [340, 0],
              [400, 0], [400, 0.55], [460, 0.85], [580, 0.9], [700, 1.1], [760, 1.2], [761, 0]],
    'light_on_ms': 400,
    'rules': [
        'Only the antenna light (and its red glow) shows before 400 ms, during the two flickers, and after the breakout. The room, beam, title, stand lights and play lines are exactly 0 whenever the glass is not steadily on.',
        'The two flickers light the glass only (80-170 and 260-340 ms): nothing around it.',
        'The title never shows glitched before the breakout; the broken-projector glitch is only 760-860 ms.',
        'Exactly 3 flashes in the first second: the two flickers and the breakout.',
        'From the breakout on, the centre of the frame is never black: the app is always visible through the strands or dimly behind them (tested).',
        'No fade to the app: the strands thicken until they cover the frame, so the last frame of the dive is the app itself.',
    ],
    'beats': [
        [0, 'Dark. Only the red antenna light and its glow.', 'crt-cold-start'],
        [80, 'Flicker 1: the glass flashes like an old bulb. Nothing else lights.', 'flicker-buzz'],
        [170, 'Dark again, antenna light only.', ''],
        [260, 'Flicker 2.', 'flicker-buzz'],
        [340, 'Dark again.', ''],
        [400, 'It catches: the glass ramps on, and with it the room, the stand lights and the LED.', ''],
        [460, 'The beam leaves the whole glass and EASYFLIX scans onto the floor, far to near (120 ms).', ''],
        [580, 'The prism play lines draw in on the glass (100 ms). The TV holds still.', ''],
        [700, 'Charged: everything swells toward violet.', ''],
        [760, 'Breakout: the glass cracks and the play jumps out of it, throwing shards outward. The TV kicks back, the antenna whips, the beam dies, the title tears like a broken projector. The play is now its strands: each of its 7 stripes is a bundle of thin scanline strands at different depths, still lined up so it looks exactly like the play.', 'electric-burst'],
        [800, 'The dive: we fly into the play. The strands separate in depth (near ones grow faster), their colour thins, and through them you see the app, as if it is inside the lines. Behind them, the app shows dimly.', 'dive-wind'],
        [840, 'The play opens: its triangle outline widens faster than the strands, so the strands are seen to continue far past it as long scanlines: the lines come out of the play.', ''],
        [960, 'Inside: strands rush past the camera on all sides; the app fills every line.', ''],
        [1000, 'Gate: if the app is still loading, hold here inside the lines (no flashes).', 'hold-loop while holding'],
        [1000, 'When ready: the strands thicken until they merge, so the app is fully there (260 ms). No fade from black.', ''],
        [1260, 'Usable.', ''],
        [1360, 'Clean.', ''],
    ],
    'motion': [
        'TV: still, except a 1.2 degree shudder on each flicker; at 760 it kicks back 4 degrees and drops 1.4 units, settling on a damped spring (3 Hz), while it fades by 900.',
        'Antenna: whips up 16 degrees at 760 and swings back past its rest on a damped spring (5 Hz); the red light rides on its tip.',
        'The dive is a camera move through the play own strands: 56 strands (8 per stripe) on 7 depth layers, d = 0, 0.06, 0.14, 0.25, 0.38, 0.52, 0.7, all lined up at 760 so it reads as one flat play. A log-zoom L runs from 0 to ln 1.5 by 820 (the jump out), to ln 60 by 1000 (slight ease-in: slow, then a steady rush) and to ln 400 by 1260. Layer k scales by exp(L / (1 + 3 d_k)), so far strands lag (parallax). A layer fades as it passes the camera (scale 35 to 70).',
        'The play outline (the aperture) scales by exp(1.15 L), a little faster than the nearest strands, covering the frame by about 985, so the strands are revealed as long scanlines that come out of the play.',
        'Strand colour (the play spectrum, white at the left end) is full at 760 to 840, thins to 35% by 960 and to 0 by 1200, so the app inside the strands takes over.',
        'The app behind the strands: 22% from the breakout at 760 (hidden by the crack and the shards), 50% by 1000, 100% by 1260. Strands are windows onto the app at 100%.',
        'From 1000 the strands thicken (a stroke that grows to 900 screen px by 1260, ease-in) until they cover the frame: the app is fully there.',
        'Shards: 28 triangles from the glass, each launched outward from the glass centre with its own speed and spin, toward the camera, with a little gravity; they fade by 1,000.',
        'Title 760-860: torn slices slip sideways, the frame is knocked and skewed, prism colours split, then it fades.',
    ],
    'sound': {
        'default': 'off; a setting "Opening sound" turns it on. Never with reduced motion',
        'cues': [
            {'t': 0, 'file': 'crt-cold-start.wav', 'gain': 0.8, 'what': 'relay thunk, degauss hum, flyback whine'},
            {'t': 80, 'file': 'flicker-buzz.wav', 'gain': 0.6, 'what': 'old-bulb buzz, flicker 1'},
            {'t': 260, 'file': 'flicker-buzz.wav', 'gain': 0.6, 'what': 'old-bulb buzz, flicker 2'},
            {'t': 400, 'file': 'tv-static.wav', 'gain': 0.55, 'what': 'TV static as the set catches (the owner asked for static instead of the pew)'},
            {'t': 760, 'file': 'electric-burst.wav', 'gain': 0.8, 'what': 'electric crackle and a low thump, no falling zap'},
            {'t': 800, 'file': 'dive-wind.wav', 'gain': 0.6, 'what': 'wind rush during the dive'},
            {'t': 'on HOLD', 'file': 'hold-loop.wav', 'gain': 0.4, 'what': 'only while still loading; fades out over 200 ms at ready'},
        ],
    },
    'px': {},
    'layers': ['antenna-glow.jpg', 'antenna.png', 'tv-off.png', 'tv-flicker.png', 'tv-on.png', 'room.jpg', 'beam.jpg',
               'title.jpg', 'play.png', 'crack.png', 'title-broken-1.jpg', 'title-broken-2.jpg', 'app.jpg'],
    'dive': {},
}


def save(img, name, q=82):
    p = os.path.join(OUT, 'layers', name)
    (img.convert('RGB') if name.endswith('.jpg') else img).save(p, quality=q)


def build_layers():
    shutil.rmtree(os.path.join(OUT, 'layers'), ignore_errors=True)
    os.makedirs(os.path.join(OUT, 'layers'), exist_ok=True)
    flash = f'<rect x="{G.GX}" y="{G.GY}" width="{G.WG}" height="{G.HG}" fill="#C9D6FF" opacity="0.6"/><rect x="{G.GX}" y="{G.GY + G.HG * 0.3}" width="{G.WG}" height="{G.HG / 7}" fill="#FFFFFF"/>'
    save(G.layer(G.legs_svg(False) + G.housing_svg(False, False)), 'tv-off.png')
    save(G.layer(G.legs_svg(False) + G.housing_svg(False, False, flash)), 'tv-flicker.png')
    save(G.layer(G.legs_svg(True) + G.housing_svg(True, False)), 'tv-on.png')
    save(G.layer(G.antenna_svg()), 'antenna.png')
    cl = f'<defs><clipPath id="gp"><rect x="{G.GX}" y="{G.GY}" width="{G.WG}" height="{G.HG}" rx="{G.RG}"/></clipPath></defs>'
    save(G.layer(G.play_svg()), 'play.png')
    cracks = []
    import random
    rnd = random.Random(8)
    for i in range(9):   # cracks radiating from the play's centroid
        a = i * 2 * math.pi / 9 + rnd.uniform(-0.2, 0.2)
        r1 = rnd.uniform(G.HG * 0.5, G.HG * 0.9)
        pts = [(G.CX, G.CY), (G.CX + math.cos(a) * r1 * 0.5 + rnd.uniform(-1, 1), G.CY + math.sin(a) * r1 * 0.5), (G.CX + math.cos(a) * r1, G.CY + math.sin(a) * r1)]
        cracks.append('<polyline points="' + ' '.join(f'{x:.2f},{y:.2f}' for x, y in pts) + f'" fill="none" stroke="#E8EEFF" stroke-width="{G.U / 3:.3f}" opacity="0.9"/>')
    save(G.layer(cl + f'<g clip-path="url(#gp)">{"".join(cracks)}</g>'), 'crack.png')
    rect = (G.to_px(G.CX, G.CY)[0], G.to_px(G.CX, G.CY)[1], G.WG * G.KX, G.HG * G.KY, 0)
    save(T3.screen_light(rect, 1.0, G.ON), 'room.jpg')
    save(G.beam(1.0), 'beam.jpg')
    save(P.projected_title(1.0, 1.0, 0.04, (0, 0), G.ON, 5), 'title.jpg')
    import make_r6 as R6
    save(R6.broken_title(1.0, 0.8, 7), 'title-broken-1.jpg')
    save(R6.broken_title(0.9, 1.7, 13), 'title-broken-2.jpg')
    save(G.red_glow(), 'antenna-glow.jpg')
    save(V.open_frames()[-1][3], 'app.jpg')          # the app, clean
    # the dive: every stripe of the play is a bundle of thin strands, each on one of 7 depth layers
    import random as rr
    r = rr.Random(9)
    tri = [G.to_px(*p) for p in G.play_points()]
    yt = G.CY - G.HP / 2
    strands = []
    for i in range(7):
        top = yt + G.BAR_PITCH * i + (G.BAR_PITCH - G.BAR) / 2
        cuts = sorted(r.uniform(0, 1) for _ in range(7))
        edges = [0] + cuts + [1]
        for j in range(8):
            y0 = G.to_px(0, top + G.BAR * edges[j])[1]; y1 = G.to_px(0, top + G.BAR * edges[j + 1])[1]
            strands.append([round(y0, 2), round(y1, 2), r.randrange(7), i])
    CUES['dive'] = {'strands': strands, 'tri': [[round(x, 2), round(y, 2)] for x, y in tri], 'spectrum': G.SPEC,
                    'depth': [0, 0.06, 0.14, 0.25, 0.38, 0.52, 0.7], 'reach_px': 1300}
    q = [P.project(p) for p in P.title_corners()]
    cx, cy = G.to_px(G.CX, G.CY)
    tri = [G.to_px(*p) for p in G.play_points()]
    CUES['px'] = {'centroid': [round(cx, 1), round(cy, 1)], 'glass': [round(v, 1) for v in (*G.to_px(G.GX, G.GY), G.WG * G.KX, G.HG * G.KY)],
                  'title_y': [round(min(p[1] for p in q)) - 20, round(max(p[1] for p in q)) + 30],
                  'play_x': [round(min(p[0] for p in tri)), round(max(p[0] for p in tri))],
                  'tv_pivot': [round(G.to_px(G.CX, G.FLOOR)[0], 1), round(G.to_px(G.CX, G.FLOOR)[1], 1)],
                  'antenna_base': [round(v, 1) for v in G.to_px(*G.antenna_base())]}
    # stills for the page
    lay = G.layer(G.mark())
    still = T3.lit_scene(lay, rect, 1.0, G.ON)
    from PIL import ImageChops
    for l in (G.beam(1.0), P.projected_title(1.0, 1.0, 0.04, (0, 0), G.ON, 5), G.red_glow()):
        still = ImageChops.add(still, l)
    still.save(os.path.join(OUT, 'still-on.jpg'), quality=90)
    off = T3.lit_scene(G.layer(G.mark(lit=False, play=False)), rect, 0)
    ImageChops.add(off, G.red_glow()).save(os.path.join(OUT, 'still-off.jpg'), quality=90)


def write_md():
    c = CUES
    beats = '\n'.join(f'| {t} | {w} | {s} |' for t, w, s in c['beats'])
    snd = '\n'.join(f"| {x['t']} | `{x['file']}` | {x['gain']} | {x['what']} |" for x in c['sound']['cues'])
    return f"""# EasyFlix OPEN: the script (round 9, version A, the dive into the play)

This is everything the EasyFlix Claude Code chat needs to build its own opening from the current choices: the beats, the light rules, the motion, the sound and the geometry. It doesn't need the older rounds. The playable concept is `../prototype/index.html`, and the same data is in `../prototype/cue-sheet.json`. The logo and its construction are in `../logo/r8/` and `CONSTRUCTION.md`.

## Timing

- {c['why_this_long']}
- The gate is at {c['gate_ms']} ms. The app is usable at {c['usable_ms']} ms and clean at {c['end_ms']} ms. On later launches the same day, skip both flickers and the title scan (about 0.8 s).

## Beats

| ms | What happens | Sound |
|---|---|---|
{beats}

## Light rules (tested in `../prototype/test-dark.mjs`)

""" + '\n'.join(f'- {r}' for r in c['rules']) + f"""
- Glass brightness keyframes (ms, value): `{c['glass']}`. The room, beam, title, stand lights, LED and play lines follow it only from {c['light_on_ms']} ms; before that, they are 0.

## Motion

""" + '\n'.join(f'- {m}' for m in c['motion']) + f"""

## The dive into the play (round 9)

- **The play is made of its strands.** Each of its 7 stripes is a bundle of 8 thin scanline strands, and each strand sits on one of 7 depth layers (data: `../prototype/cue-sheet.json` → `dive.strands`, `[y0, y1, layer, stripe]` in frame pixels). At 760 ms all layers line up, so it looks exactly like the play.
- **The camera flies into it.** A log-zoom drives every layer; far layers lag (parallax), near ones grow, rush past and fade as they pass the camera. It is a fly-through, not a picture being scaled.
- **The lines come out of the play.** The triangle outline opens a little faster than its strands, so the strands are seen to continue past it as long scanlines (white-hot at their left ends, the spectrum to the right).
- **The app is inside and behind the lines.** Strands are windows onto the app at full brightness; between them the app shows dimly (22% at 760, 50% by 1000). Strand colour thins from 840 so the app takes over inside them.
- **No fade.** From 1000 the strands thicken (a stroke growing to 900 screen px by 1260) until they cover the frame, so the last dive frame is the app itself. The test checks that the centre is never black and that the frame is fully covered before the switch.
- Frames: `frames/`. The numbers and the SVG for each frame come from `dive()` and `diveSVG()` in the prototype, so the frames and the prototype are the same code.
- In WPF (INFERRED): a `DrawingGroup` of strand rectangles per layer, each with its own `ScaleTransform` about the centroid, used as the app's `OpacityMask`; a second copy filled with the spectrum brushes on top at the tint opacity; the triangle as a `Clip` with its own scale. Or pre-render it (the research's pass C question, now the Claude Code chat's).

## Sound (optional)

- {c['sound']['default']}. All sounds are synthesised from scratch (`tools/make_r7.py`); replace them only with CC0 or self-made ones. Never use the PlayStation 2 sound or anything close to it. No glass-break sound (the owner removed it).

| ms | File | Gain | What |
|---|---|---|---|
{snd}
"""


HTML_JS = r"""
const C = __CUES__;
const stage = document.getElementById('stage'), wrap = document.getElementById('wrap');
const fit = () => { stage.style.transform = `scale(${wrap.clientWidth / 1600})`; };
addEventListener('resize', fit); fit();
const mk = (file, add, parent) => { const im = new Image(); im.src = 'layers/' + file; im.alt = ''; if (add) im.className = 'add'; (parent || stage).appendChild(im); return im; };
const L = {};
L.glow = mk('antenna-glow.jpg', 1);
L.room = mk('room.jpg', 1);
L.off = mk('tv-off.png'); L.flick = mk('tv-flicker.png'); L.on = mk('tv-on.png');
L.play = mk('play.png'); L.crack = mk('crack.png'); L.ant = mk('antenna.png');
L.beam = mk('beam.jpg', 1); L.title = mk('title.jpg', 1);
L.b1 = mk('title-broken-1.jpg', 1); L.b2 = mk('title-broken-2.jpg', 1);
const dv = document.createElement('div'); dv.id = 'dive'; stage.appendChild(dv);   // the dive, drawn as vector SVG each frame
L.app = mk('app.jpg');
const sh = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
sh.setAttribute('width', 1600); sh.setAttribute('height', 900); sh.style.position = 'absolute'; sh.style.left = 0; sh.style.top = 0; sh.style.pointerEvents = 'none';
stage.appendChild(sh);
const [gx, gy, gw, gh] = C.px.glass, [ccx, ccy] = C.px.centroid, [pvx, pvy] = C.px.tv_pivot, [abx, aby] = C.px.antenna_base;
const [ty0, ty1] = C.px.title_y, [px0, px1] = C.px.play_x;
let seed = 7; const rnd = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
const shards = [];
for (let i = 0; i < 28; i++) {
  const x = gx + rnd() * gw, y = gy + rnd() * gh, a = Math.atan2(y - ccy, x - ccx), v = 380 + rnd() * 820;
  const p = document.createElementNS('http://www.w3.org/2000/svg', 'polygon');
  const s = 5 + rnd() * 16;
  p.setAttribute('points', `0,${-s} ${s * 0.7},${s * 0.6} ${-s * 0.6},${s * 0.4}`);
  p.setAttribute('fill', 'rgba(200,214,255,0.85)'); p.setAttribute('stroke', ['#35D3FF', '#FF4FD8', '#7B6CFF'][i % 3]); p.setAttribute('stroke-width', 1.5);
  sh.appendChild(p); shards.push({ p, x, y, vx: Math.cos(a) * v, vy: Math.sin(a) * v - 120, spin: (rnd() - .5) * 900, z: 1 + rnd() * 2 });
}
const clamp = (v, a = 0, b = 1) => Math.min(b, Math.max(a, v));
const lerp = (k, t) => { if (t <= k[0][0]) return k[0][1]; for (let i = 1; i < k.length; i++) if (t <= k[i][0]) { const [t0, v0] = k[i - 1], [t1, v1] = k[i]; return t1 === t0 ? v1 : v0 + (v1 - v0) * (t - t0) / (t1 - t0); } return k[k.length - 1][1]; };
const spring = (s, f, z) => s < 0 ? 0 : Math.exp(-z * s) * Math.sin(2 * Math.PI * f * s);
const flickering = t => (t >= 80 && t < 170) || (t >= 260 && t < 340);
const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;
const O = {};   // last opacities, read by the test
const set = (id, el, o, tf) => { O[id] = o; el.style.opacity = o; if (tf !== undefined) el.style.transform = tf; };

const E = C.dive, [ccx9, ccy9] = C.px.centroid;
const smooth = u => u * u * (3 - 2 * u);
function dive(t) {          // every number the dive needs at time t (pure, so the test and the stills use it too)
  // log-zoom: slow at first, then a steady exponential rush past the camera
  const l15 = Math.log(1.5), l60 = Math.log(60), l400 = Math.log(400);
  const c = t < 760 ? 0 : t < 820 ? l15 * (1 - (1 - (t - 760) / 60) ** 2) : t < 1000 ? l15 + (l60 - l15) * ((t - 820) / 180) ** 1.3 : l60 + (l400 - l60) * clamp((t - 1000) / 260);
  const s = E.depth.map(d => Math.exp(c / (1 + 3 * d)));        // far strands lag: parallax
  const op = s.map(v => clamp((70 - v) / 35));                   // a layer fades as it passes the camera
  const sA = Math.exp(c * 1.15);                                 // the play outline opens a little faster than its strands
  const lift = t < 760 ? 0 : -18 * clamp((t - 760) / 60) * (1 - clamp((t - 800) / 60));
  const tint = t < 840 ? 1 : t < 960 ? 1 - 0.65 * (t - 840) / 120 : 0.35 * clamp(1 - (t - 960) / 240);
  const bg = t < 760 ? 0 : t < 1000 ? 0.22 + 0.28 * (t - 760) / 240 : 0.5 + 0.5 * clamp((t - 1000) / 260);
  const w = t < 1000 ? 0 : 900 * clamp((t - 1000) / 260) ** 2;
  return { t, c, s, op, sA, lift, tint, bg, w };
}
function diveSVG(D, app) {
  const T = k => `translate(${ccx9} ${ccy9 + D.lift}) scale(${D.s[k]}) translate(${-ccx9} ${-ccy9})`;
  const [[x0], , [x1]] = E.tri, R = E.reach_px;
  let grad = '', mask = '', col = '';
  E.spectrum.forEach((c, i) => { grad += `<linearGradient id="sg${i}" gradientUnits="userSpaceOnUse" x1="${x0}" x2="${x1}" y1="0" y2="0"><stop offset="0" stop-color="#FFFFFF"/><stop offset="0.2" stop-color="${c}"/><stop offset="1" stop-color="${c}"/></linearGradient>`; });
  for (let k = 0; k < E.depth.length; k++) {
    if (!(D.op[k] > 0)) continue;
    const rs = E.strands.filter(q => q[2] === k);
    const rects = f => rs.map(([y0, y1, , b]) => `<rect x="${ccx9 - R}" y="${y0}" width="${2 * R}" height="${y1 - y0}"${f(b)}/>`).join('');
    mask += `<g transform="${T(k)}" opacity="${D.op[k]}" fill="#FFF" stroke="#FFF" stroke-width="${D.w / D.s[k]}">${rects(() => '')}</g>`;
    col += `<g transform="${T(k)}" opacity="${D.op[k] * D.tint}">${rects(b => ` fill="url(#sg${b})"`)}</g>`;
  }
  const ap = `translate(${ccx9} ${ccy9 + D.lift}) scale(${D.sA}) translate(${-ccx9} ${-ccy9})`;
  return `<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="1600" height="900" viewBox="0 0 1600 900"><defs>${grad}` +
    `<clipPath id="ap"><polygon transform="${ap}" points="${E.tri.map(p => p.join(',')).join(' ')}"/></clipPath>` +
    `<mask id="m" maskUnits="userSpaceOnUse" x="0" y="0" width="1600" height="900"><rect width="1600" height="900" fill="#000"/>${mask}</mask></defs>` +
    `<g clip-path="url(#ap)"><rect width="1600" height="900" fill="#000"/><image href="${app}" xlink:href="${app}" width="1600" height="900" opacity="${D.bg}"/>` +
    `<image href="${app}" xlink:href="${app}" width="1600" height="900" mask="url(#m)"/>${col}</g></svg>`;
}

function frame(t, ready) {
  const g = lerp(C.glass, t);
  const light = t >= C.light_on_ms && t < 760 ? g : 0;       // everything the screen lights
  let tilt = 0, drop = 0, whip = 0;
  if (t >= 80 && t < 170) tilt = 1.2; if (t >= 260 && t < 340) tilt = -1.2;
  if (t >= 760) { const s = (t - 760) / 1000; tilt = -4 * Math.exp(-6 * s) * Math.cos(2 * Math.PI * 3 * s); drop = 1.4 * 3 * Math.exp(-6 * s); whip = 16 * spring(s + 0.05, 5, 5); }
  const tv = `translateY(${drop}px) rotate(${tilt}deg)`, tvFade = t < 760 ? 1 : clamp(1 - (t - 760) / 140);
  for (const el of [L.off, L.flick, L.on, L.play, L.crack]) { el.style.transformOrigin = `${pvx}px ${pvy}px`; }
  L.ant.style.transformOrigin = `${abx}px ${aby}px`;
  set('off', L.off, tvFade, tv);
  set('flick', L.flick, flickering(t) ? 1 : 0, tv);
  set('on', L.on, clamp((light - 0.3) / 0.55) * tvFade, tv);
  set('ant', L.ant, t < 900 ? 1 : clamp(1 - (t - 900) / 120), `${tv} rotate(${whip}deg)`);
  set('glow', L.glow, t < 900 ? 1 : clamp(1 - (t - 900) / 120), tv);
  set('room', L.room, light * 0.9);
  const lit = t >= 460 && t < 760 ? light : 0;
  set('beam', L.beam, lit); set('title', L.title, lit);
  const yCut = ty0 + (ty1 - ty0) * clamp((t - 460) / 120);
  L.title.style.clipPath = L.beam.style.clipPath = `inset(0 0 ${900 - yCut}px 0)`;
  const xCut = px0 + (px1 - px0) * clamp((t - 580) / 100);
  set('play', L.play, t >= 580 && t < 760 ? clamp(light * 1.1) : 0, tv);
  L.play.style.clipPath = `inset(0 ${1600 - xCut}px 0 0)`;
  set('crack', L.crack, t >= 760 && t < 810 ? 1 : 0, tv);
  for (const [id, el, a, b] of [['b1', L.b1, 760, 800], ['b2', L.b2, 800, 860]]) {
    const o = t >= a && t < b ? 1 - (t - a) / (b - a) * 0.5 : 0;
    set(id, el, o, o ? `translate(${(rnd() - .5) * 26}px, ${(rnd() - .5) * 8}px)` : 'none');
  }
  // the dive: fly into the play's own strands; the app is inside and behind them
  const D = dive(t);
  set('dive', dv, t >= 760 && t < C.usable_ms ? 1 : 0);
  if (O.dive) dv.innerHTML = diveSVG(D, 'layers/app.jpg');
  set('app', L.app, t >= C.usable_ms ? 1 : 0);
  const st = (t - 760) / 1000;
  for (const d of shards) {
    const on = t >= 760 && t < 1000;
    d.p.style.opacity = on ? clamp(1 - (t - 880) / 120) : 0;
    const k = 1 + st * d.z * 2;
    d.p.setAttribute('transform', on ? `translate(${d.x + d.vx * st * k},${d.y + d.vy * st * k + 500 * st * st}) rotate(${d.spin * st}) scale(${k})` : 'scale(0)');
  }
  O.shards = t >= 760 && t < 1000 ? 1 : 0;
  return O;
}
"""

HTML = r"""<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>EasyFlix opening: playable concept</title>
<style>
  :root { color-scheme: dark; --t:#F8FAFF; --t2:#8E9AAD; --bg:#05060A; --line:#1A1D26; --violet:#7B6CFF; }
  * { box-sizing: border-box; }
  body { margin:0; background:var(--bg); color:var(--t); font:15px/1.5 system-ui, "Segoe UI", sans-serif; }
  main { max-width:1100px; margin:0 auto; padding:28px 20px 48px; }
  h1 { font-size:22px; font-weight:620; letter-spacing:-0.01em; margin:0 0 6px; }
  p { color:var(--t2); margin:0 0 14px; }
  .wrap { position:relative; width:100%; aspect-ratio:16/9; background:#000; border:1px solid var(--line); overflow:hidden; cursor:pointer; }
  #stage { position:absolute; left:0; top:0; width:1600px; height:900px; transform-origin:0 0; background:#000; overflow:hidden; }
  #stage img, #dive { position:absolute; left:0; top:0; width:1600px; height:900px; opacity:0; pointer-events:none; }
  #stage img.add { mix-blend-mode:screen; }
  .bar { display:flex; flex-wrap:wrap; gap:10px; align-items:center; margin:14px 0 6px; }
  button { font:inherit; color:var(--t); background:#12141B; border:1px solid #2A2F3B; padding:8px 14px; cursor:pointer; }
  button.primary { background:var(--violet); border-color:var(--violet); color:#fff; }
  button:active { transform:scale(.97); }
  label { color:var(--t2); display:flex; gap:6px; align-items:center; }
  #clock { color:var(--t2); font:13px ui-monospace, monospace; margin-left:auto; }
  table { border-collapse:collapse; width:100%; margin-top:18px; font-size:13.5px; }
  td { border-bottom:1px solid var(--line); padding:6px 8px; vertical-align:top; }
</style>
</head>
<body>
<main>
  <h1>EasyFlix opening: playable concept (round 8)</h1>
  <p>A reference for your Claude Code chat, which makes its own version so you can compare both. Click the picture to skip, as in the app.</p>
  <div class="wrap" id="wrap"><div id="stage"></div></div>
  <div class="bar">
    <button class="primary" id="playSound">Play with sound</button>
    <button id="playSilent">Play without sound</button>
    <label><input type="checkbox" id="cold"> Slow first start (about 3 s)</label>
    <label><input type="checkbox" id="slow"> Slow motion (4×)</label>
    <span id="clock">0 ms</span>
  </div>
  <p id="note"></p>
  <table id="beats"></table>
</main>
<script>
__JS__
let ctx, buffers = {}, playing = false, holdLoop = null;
async function loadSound() {
  ctx = ctx || new AudioContext();
  await Promise.all(C.sound.cues.map(async c => { if (buffers[c.file]) return; const r = await fetch('sound/' + c.file); buffers[c.file] = await ctx.decodeAudioData(await r.arrayBuffer()); }));
}
function playCue(file, gain, rate, loop) { const s = ctx.createBufferSource(), g = ctx.createGain(); s.buffer = buffers[file]; s.playbackRate.value = rate; s.loop = !!loop; g.gain.value = gain; s.connect(g).connect(ctx.destination); s.start(); return { s, g }; }
async function run(withSound) {
  if (playing) return; playing = true;
  const slow = document.getElementById('slow').checked ? 4 : 1;
  const readyAt = document.getElementById('cold').checked ? 3100 : 1100;   // measured warm 1.0-1.2 s, cold about 3.1 s
  document.getElementById('note').textContent = withSound ? 'Playing with sound.' : 'Playing without sound.';
  if (withSound) { try { await loadSound(); await ctx.resume(); } catch (e) { withSound = false; document.getElementById('note').textContent = 'Sound could not load here, so this plays without sound.'; } }
  if (reduced) { frame(700); await new Promise(r => setTimeout(r, readyAt)); frame(1360, 1); playing = false; return; }
  const fired = new Set(); let skip = false; wrap.onclick = () => { skip = true; };
  const t0 = performance.now(); let holdMs = 0, holding = false, readySince = null;
  const step = now => {
    const real = (now - t0) / slow; let t = real - holdMs;
    if (skip && t < C.gate_ms) { holdMs -= C.gate_ms - t; t = C.gate_ms; }
    const isReady = real >= readyAt;
    if (t >= C.gate_ms && !isReady) { if (!holding && withSound) holdLoop = playCue('hold-loop.wav', 0.4, 1, true); holding = true; holdMs = real - C.gate_ms; t = C.gate_ms; }
    else if (holding && holdLoop) { holdLoop.g.gain.setTargetAtTime(0, ctx.currentTime, 0.07); holdLoop = null; }
    if (withSound && !skip) for (const c of C.sound.cues) if (typeof c.t === 'number' && !fired.has(c) && t >= c.t) { fired.add(c); playCue(c.file, c.gain, 1 / slow); }
    frame(t);
    document.getElementById('clock').textContent = `${Math.round(t)} ms scene · ${Math.round(real)} ms since launch${holding && !isReady ? ' · holding (still loading)' : ''}`;
    if (t < C.end_ms) requestAnimationFrame(step); else { playing = false; wrap.onclick = null; }
  };
  requestAnimationFrame(step);
}
document.getElementById('playSound').onclick = () => run(true);
document.getElementById('playSilent').onclick = () => run(false);
frame(0);
const tb = document.getElementById('beats');
for (const [ms, w] of C.beats) tb.insertAdjacentHTML('beforeend', `<tr><td>${ms}</td><td>${w}</td></tr>`);
</script>
</body>
</html>
"""

TEST = r"""// node test-dark.mjs : runs the opening's frame code for every millisecond and checks the light rules.
import { readFileSync } from 'node:fs';
import assert from 'node:assert/strict';
const html = readFileSync(new URL('./index.html', import.meta.url), 'utf8');
let js = html.slice(html.indexOf('<script>') + 8, html.indexOf('let ctx, buffers'));
const el = () => ({ style: {}, appendChild() {}, setAttribute() {}, insertAdjacentHTML() {}, set src(v) {}, set alt(v) {}, className: '', clientWidth: 1100 });
globalThis.document = { getElementById: () => el(), createElement: () => el(), createElementNS: () => el() };
globalThis.Image = function () { return el(); };
globalThis.addEventListener = () => {};
globalThis.matchMedia = () => ({ matches: false });
const frame = new Function(js + '; return { frame, dive, diveSVG, C };')();
const C = frame.C;
const screenLit = ['room', 'beam', 'title', 'on', 'play'];
let checked = 0, dark = 0, diveFrames = 0;
const E = C.dive, [cx, cy] = C.px.centroid;
const ring = [...Array(12).keys()].map(i => [cx + 40 * Math.cos(i * Math.PI / 6), cy + 40 * Math.sin(i * Math.PI / 6)]);
function inTri(D, x, y) {   // inside the play aperture at time t
  const P = E.tri.map(([px, py]) => [cx + (px - cx) * D.sA, cy + D.lift + (py - cy) * D.sA]);
  const side = (a, b) => (b[0] - a[0]) * (y - a[1]) - (b[1] - a[1]) * (x - a[0]);
  const s = [side(P[0], P[1]), side(P[1], P[2]), side(P[2], P[0])];
  return s.every(v => v >= 0) || s.every(v => v <= 0);
}
function covered(D, x, y) {  // is screen point (x, y) inside a strand that shows the app at full brightness
  if (!inTri(D, x, y)) return false;
  for (const [y0, y1, k] of E.strands) {
    if (!(D.op[k] > 0.5)) continue;
    const s = D.s[k], half = D.w / 2, Y0 = cy + D.lift + (y0 - cy) * s - half, Y1 = cy + D.lift + (y1 - cy) * s + half;
    const X0 = cx + (-E.reach_px) * s - half, X1 = cx + E.reach_px * s + half;
    if (y >= Y0 && y <= Y1 && x >= X0 && x <= X1) return true;
  }
  return false;
}
for (let t = 0; t <= C.end_ms; t++) {
  const O = frame.frame(t);
  const steady = t >= C.light_on_ms && t < 760;
  if (!steady) for (const k of screenLit) assert.equal(O[k], 0, `${k} must be dark at ${t} ms`);
  if (t < 760) for (const k of ['b1', 'b2', 'dive', 'app', 'shards', 'crack']) assert.equal(O[k] || 0, 0, `${k} must not show before the breakout, ${t} ms`);
  if (t >= 760 && t < C.usable_ms) {
    const D = frame.dive(t), lit = Math.max(D.bg, covered(D, cx, cy) ? 1 : 0);
    assert.ok(lit >= 0.2, `the centre must never be black, ${t} ms`);
    for (const [x, y] of ring) assert.ok(D.bg >= 0.2 || covered(D, x, y), `near the centre must not be black, ${t} ms`);
    dark = Math.max(dark, 1 - lit); diveFrames++;
  }
  if (t < 900) assert.equal(O.ant, 1, `the antenna light stays on, ${t} ms`);
  if (t < 900) assert.equal(O.glow, 1, `the antenna glow stays on, ${t} ms`);
  checked++;
}
// two clear flickers before the breakout, with dark between them
const flick = [...Array(760).keys()].map(t => frame.frame(t).flick);
const starts = flick.filter((v, i) => v === 1 && (i === 0 || flick[i - 1] === 0)).length;
assert.ok(starts >= 2, 'the TV flickers at least twice before the breakout');
// the last dive frame is fully covered by strands, so the switch to the app is seamless (no fade)
const last = frame.dive(C.usable_ms - 1);
for (let y = 0; y <= 900; y += 25) for (let x = 0; x <= 1600; x += 25) assert.ok(covered(last, x, y), `the strands cover the whole frame before the app takes over (${x}, ${y})`);
console.log(`ok: ${diveFrames} dive frames never black at the centre; the strands cover the frame before the app takes over`);
console.log(`ok: ${checked} frames checked, ${starts} flickers before the breakout, nothing but the antenna lit while the glass is off`);
"""


def new_sounds():
    """Round 9: TV static when the set catches (replaces the swell), and the electric burst without its falling zap (the pew)."""
    import numpy as np
    SR = R7.SR
    tt = np.arange(int(SR * 0.75)) / SR
    hiss = R7.bandpass(R7.noise(len(tt), 31), 1800, 9500)
    pops = R7.bandpass(R7.noise(len(tt), 32), 300, 5000) * (np.random.default_rng(33).random(len(tt)) > 0.985) * 3
    hum = np.sin(2 * math.pi * 15734 * tt) * 0.03 + np.sign(np.sin(2 * math.pi * 60 * tt)) * 0.04
    env = np.clip(tt / 0.02, 0, 1) * np.where(tt < 0.25, 1, np.exp(-(tt - 0.25) / 0.16))
    R7.write_wav('tv-static.wav', (hiss + pops + hum) * env, 0.7)
    tt = np.arange(int(SR * 0.7)) / SR
    crackle = R7.bandpass(R7.noise(len(tt), 5), 200, 6000) * (np.random.default_rng(6).random(len(tt)) > 0.6) * np.exp(-tt / 0.12)
    boom = R7.lowpass(R7.noise(len(tt), 7), 160) * np.exp(-tt / 0.2) * 3
    R7.write_wav('electric-burst.wav', crackle + boom)
    for f in ('light-swell.wav', 'glass-break.wav'):
        p = os.path.join(OUT, 'sound', f)
        if os.path.exists(p): os.remove(p)


def still_frames():
    """Render frames of the dive from the same JS the prototype runs (node gives the numbers and the SVG)."""
    import subprocess, cairosvg
    from PIL import ImageChops
    d = os.path.join(HERE, '..', 'round-9', 'frames'); os.makedirs(d, exist_ok=True)
    app = os.path.abspath(os.path.join(OUT, 'layers', 'app.jpg'))
    times = [760, 800, 840, 880, 920, 960, 1000, 1100, 1200, 1259]
    js = open(os.path.join(OUT, 'index.html')).read()
    js = js[js.index('<script>') + 8:js.index('let ctx, buffers')]
    stub = ("const el = () => ({ style: {}, appendChild() {}, setAttribute() {}, insertAdjacentHTML() {}, className: '', clientWidth: 1100 });"
            "globalThis.document = { getElementById: () => el(), createElement: () => el(), createElementNS: () => el() };"
            "globalThis.Image = function () { return el(); }; globalThis.addEventListener = () => {}; globalThis.matchMedia = () => ({ matches: false });")
    code = stub + js + f";const out = {{}}; for (const t of {times}) out[t] = diveSVG(dive(t), 'file://{app}'); process.stdout.write(JSON.stringify(out));"
    svgs = json.loads(subprocess.run(['node', '-e', code], capture_output=True, text=True, check=True).stdout)
    for t in times:
        png = cairosvg.svg2png(bytestring=svgs[str(t)].encode(), unsafe=True)
        Image.open(__import__('io').BytesIO(png)).convert('RGB').save(os.path.join(d, f'dive-{t:04d}ms.jpg'), quality=84)


def main():
    os.makedirs(OUT, exist_ok=True)
    build_layers()
    R7.OUT = OUT
    os.makedirs(os.path.join(OUT, 'sound'), exist_ok=True)
    R7.sounds()
    new_sounds()
    for f in ('cue-sheet.json',):
        pass
    json.dump(CUES, open(os.path.join(OUT, 'cue-sheet.json'), 'w'), indent=1)
    js = HTML_JS.replace('__CUES__', json.dumps(CUES))
    open(os.path.join(OUT, 'index.html'), 'w').write(HTML.replace('__JS__', js))
    open(os.path.join(OUT, 'test-dark.mjs'), 'w').write(TEST)
    os.makedirs(os.path.join(HERE, '..', 'round-9'), exist_ok=True)
    open(os.path.join(HERE, '..', 'round-9', 'CUE-SHEET.md'), 'w').write(write_md())
    still_frames()
    for f in CUES['layers']:
        assert os.path.exists(os.path.join(OUT, 'layers', f)), f
    print('ok prototype9')


if __name__ == '__main__':
    main()
