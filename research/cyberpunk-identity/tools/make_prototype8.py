"""Round 8 playable concept: the rebuilt version A, two clear flickers, nothing lit but the antenna while the glass
is off, the play bursting out of the glass with shards, and its lines as a window onto the app.
Writes ../prototype/ (index.html, layers/, sound/, cue-sheet.json, test-dark.mjs) and ../round-8/CUE-SHEET.md."""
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
    'title': 'EasyFlix OPEN, round 8 concept (version A, rebuilt on the construction)',
    'frame': [W, H], 'gate_ms': 1000, 'usable_ms': 1260, 'end_ms': 1360,
    'why_this_long': 'A warm start of the real app is ready in about 1.0 to 1.2 s (measured); the app shows inside the lines from about 1.0 s when ready and is usable at 1.26 s. A cold first start (about 3 s) holds in the lines until ready.',
    'glass': [[0, 0], [80, 0], [80, 0.75], [170, 0.75], [170, 0], [260, 0], [260, 0.85], [340, 0.85], [340, 0],
              [400, 0], [400, 0.55], [460, 0.85], [580, 0.9], [700, 1.1], [760, 1.2], [761, 0]],
    'light_on_ms': 400,
    'rules': [
        'Only the antenna light (and its red glow) shows before 400 ms, during the two flickers, and after the breakout. The room, beam, title, stand lights and play lines are exactly 0 whenever the glass is not steadily on.',
        'The two flickers light the glass only (80-170 and 260-340 ms): nothing around it.',
        'The title never shows glitched before the breakout; the broken-projector glitch is only 760-860 ms.',
        'Exactly 3 flashes in the first second: the two flickers and the breakout.',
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
        [760, 'Breakout: the glass cracks and the play jumps out of it, throwing shards outward. The TV kicks back, the antenna whips, the beam dies, the title tears like a broken projector.', 'electric-burst'],
        [800, 'The play zooms toward the viewer and past the camera. As it passes, its light lines stream outward and engulf the whole screen; inside its bars you glimpse what is behind.', 'light-swell + dive-wind'],
        [900, 'The play has passed: the viewer is surrounded by light lines rushing past.', ''],
        [1000, 'Gate: if the app is still loading, hold here, surrounded by the drifting light lines (no flashes).', 'hold-loop while holding'],
        [1000, 'When ready: the light lines part and thin out, and the app is there behind them (120 ms, then 140 ms to clean).', ''],
        [1260, 'Usable.', ''],
        [1360, 'Clean.', ''],
    ],
    'motion': [
        'TV: still, except a 1.2 degree shudder on each flicker; at 760 it kicks back 4 degrees and drops 1.4 units, settling on a damped spring (3 Hz), while it fades by 900.',
        'Antenna: whips up 16 degrees at 760 and swings back past its rest on a damped spring (5 Hz); the red light rides on its tip.',
        'Play: jumps out of the glass at 760 (scale 1 to 1.5 in 60 ms), then accelerates toward the viewer (exponential scale, about 40x by 900) and passes the camera: it is not a camera dropped into a window, the play flies past us.',
        'Light lines: from 820 radial spectrum streaks start at the play and rush outward past the frame edges (scale 0.6 to 3), engulfing the whole screen by 900; the storm fills the space behind them.',
        'Shards: 28 triangles from the glass, each launched outward from the glass centre with its own speed and spin, toward the camera, with a little gravity; they fade by 1,000.',
        'Title 760-860: torn slices slip sideways, the frame is knocked and skewed, prism colours split, then it fades.',
    ],
    'sound': {
        'default': 'off; a setting "Opening sound" turns it on. Never with reduced motion',
        'cues': [
            {'t': 0, 'file': 'crt-cold-start.wav', 'gain': 0.8, 'what': 'relay thunk, degauss hum, flyback whine'},
            {'t': 80, 'file': 'flicker-buzz.wav', 'gain': 0.6, 'what': 'old-bulb buzz, flicker 1'},
            {'t': 260, 'file': 'flicker-buzz.wav', 'gain': 0.6, 'what': 'old-bulb buzz, flicker 2'},
            {'t': 760, 'file': 'electric-burst.wav', 'gain': 0.8, 'what': 'electric explosion'},
            {'t': 800, 'file': 'light-swell.wav', 'gain': 0.7, 'what': 'original console-style swell as the lines pass'},
            {'t': 800, 'file': 'dive-wind.wav', 'gain': 0.6, 'what': 'wind rush during the dive'},
            {'t': 'on HOLD', 'file': 'hold-loop.wav', 'gain': 0.4, 'what': 'only while still loading; fades out over 200 ms at ready'},
        ],
    },
    'px': {},
    'layers': ['antenna-glow.jpg', 'antenna.png', 'tv-off.png', 'tv-flicker.png', 'tv-on.png', 'room.jpg', 'beam.jpg',
               'title.jpg', 'play.png', 'play-mask.png', 'crack.png', 'title-broken-1.jpg', 'title-broken-2.jpg', 'storm.jpg', 'streaks.jpg', 'app.jpg'],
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
    save(G.layer(''.join(G.poly(b, '#FFFFFF') for b in G.play_bars())), 'play-mask.png')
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
    storm = V.open_frames()
    save(storm[6][3], 'storm.jpg')         # the ray storm
    save(storm[-1][3], 'app.jpg')          # the app, clean
    import numpy as np, random as rr
    r = rr.Random(21)                       # radial light lines rushing past the camera
    im = Image.new('RGB', (W, H)); d = ImageDraw.Draw(im)
    cx, cy = G.to_px(G.CX, G.CY)
    spec = [tuple(int(c[i:i + 2], 16) for i in (1, 3, 5)) for c in G.SPEC]
    for i in range(420):
        a = r.uniform(0, 2 * math.pi); r0 = r.uniform(60, 520); r1 = r0 + r.uniform(220, 1400)
        col = spec[r.randrange(len(spec))]
        d.line([(cx + math.cos(a) * r0, cy + math.sin(a) * r0), (cx + math.cos(a) * r1, cy + math.sin(a) * r1)], fill=col, width=r.choice((1, 2, 2, 3, 5)))
    im = Image.blend(im, im.filter(ImageFilter.GaussianBlur(3)), 0.5)
    yy, xx = np.mgrid[0:H, 0:W]
    fade = np.clip((np.hypot(xx - cx, yy - cy) - 40) / 260, 0, 1)[:, :, None]     # dark hole where the play was
    save(Image.fromarray((np.asarray(im, float) * fade).astype('uint8')), 'streaks.jpg')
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
    return f"""# EasyFlix OPEN: the script (round 8, version A)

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

## The zoom past the camera, and the window into the app

- After the breakout, the play flies toward the viewer and **past the camera**: it accelerates (exponential scale, about 40x by 900 ms) rather than the camera dropping into it.
- As it passes, its **light lines engulf the whole screen**: radial spectrum streaks start at the play and rush outward past the frame edges, with the colour storm behind them.
- The play's 7 bars are also a **mask**. While it flies past, you glimpse the app through them, as if the app is inside the lines. After it has passed, the viewer is surrounded by light lines until the app is ready. Then the lines part and thin out, and the app is there.
- In WPF: an `OpacityMask` built from the 7 bar polygons (`construction.json` → `bars`), with a `ScaleTransform` about the centroid, plus a cached streak layer scaled about the same point. On the web: `mask-image` and transforms.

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
const win = document.createElement('div'); win.id = 'win'; stage.appendChild(win);
L.storm = mk('storm.jpg', 0, win); L.appIn = mk('app.jpg', 0, win);
L.streak = mk('streaks.jpg', 1);
L.fly = mk('play.png');                       // the coloured bars that jump out and fly past the camera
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
  // the play jumps out of the glass, then flies toward us and past the camera; its light lines engulf the screen
  const s = t < 760 ? 1 : 1 + 0.5 * clamp((t - 760) / 60) + (Math.exp(3.7 * clamp((t - 800) / 100)) - 1);
  const lift = t < 760 ? 0 : -18 * clamp((t - 760) / 60) * (1 - clamp((t - 800) / 60));
  const org = `${ccx}px ${ccy}px`;
  L.fly.style.transformOrigin = org; win.style.transformOrigin = org; L.streak.style.transformOrigin = org; L.storm.style.transformOrigin = org;
  const passing = t >= 760 && t < 920;
  set('fly', L.fly, passing ? clamp(1 - (t - 860) / 50) : 0, `translateY(${lift}px) scale(${s})`);
  set('win', win, passing ? clamp(1 - (t - 870) / 40) : 0, `translateY(${lift}px) scale(${s})`);
  for (const el of [L.appIn]) { el.style.transformOrigin = org; el.style.transform = `scale(${1 / s}) translateY(${-lift}px)`; }
  set('appIn', L.appIn, passing ? 1 : 0);
  const eng = t < 820 ? 0 : clamp((t - 820) / 80);
  const hold = t >= 900 && t < 1000;
  set('streak', L.streak, t < 820 ? 0 : eng * (t < 1120 ? 1 : clamp(1 - (t - 1120) / 120)), `scale(${0.6 + 2.4 * clamp((t - 820) / 280)}) rotate(${(t - 820) * 0.004}deg)`);
  set('storm', L.storm, t < 820 ? 0 : eng * (t < 1000 ? 1 : clamp(1 - (t - 1000) / 160)), `scale(${1.6 - 0.5 * clamp((t - 820) / 300)})`);
  const appIn = ready === undefined ? clamp((t - 1000) / 120) : ready;
  set('app', L.app, t < 1000 ? 0 : appIn, `scale(${1.02 - 0.02 * clamp((t - 1120) / 140)})`);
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
  #stage img, #win { position:absolute; left:0; top:0; width:1600px; height:900px; opacity:0; pointer-events:none; }
  #win img { opacity:1; }
  #win { -webkit-mask-image:url(layers/play-mask.png); mask-image:url(layers/play-mask.png); -webkit-mask-size:1600px 900px; mask-size:1600px 900px; }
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
const frame = new Function(js + '; return { frame, C };')();
const C = frame.C;
const screenLit = ['room', 'beam', 'title', 'on', 'play'];
let checked = 0;
for (let t = 0; t <= C.end_ms; t++) {
  const O = frame.frame(t);
  const steady = t >= C.light_on_ms && t < 760;
  if (!steady) for (const k of screenLit) assert.equal(O[k], 0, `${k} must be dark at ${t} ms`);
  if (t < 760) for (const k of ['b1', 'b2', 'fly', 'win', 'app', 'shards', 'crack', 'streak', 'storm']) assert.equal(O[k] || 0, 0, `${k} must not show before the breakout, ${t} ms`);
  if (t < 900) assert.equal(O.ant, 1, `the antenna light stays on, ${t} ms`);
  if (t < 900) assert.equal(O.glow, 1, `the antenna glow stays on, ${t} ms`);
  checked++;
}
// two clear flickers before the breakout, with dark between them
const flick = [...Array(760).keys()].map(t => frame.frame(t).flick);
const starts = flick.filter((v, i) => v === 1 && (i === 0 || flick[i - 1] === 0)).length;
assert.ok(starts >= 2, 'the TV flickers at least twice before the breakout');
console.log(`ok: ${checked} frames checked, ${starts} flickers before the breakout, nothing but the antenna lit while the glass is off`);
"""


def main():
    os.makedirs(OUT, exist_ok=True)
    build_layers()
    R7.OUT = OUT
    os.makedirs(os.path.join(OUT, 'sound'), exist_ok=True)
    R7.sounds()
    for f in ('cue-sheet.json',):
        pass
    json.dump(CUES, open(os.path.join(OUT, 'cue-sheet.json'), 'w'), indent=1)
    js = HTML_JS.replace('__CUES__', json.dumps(CUES))
    open(os.path.join(OUT, 'index.html'), 'w').write(HTML.replace('__JS__', js))
    open(os.path.join(OUT, 'test-dark.mjs'), 'w').write(TEST)
    os.makedirs(os.path.join(HERE, '..', 'round-8'), exist_ok=True)
    open(os.path.join(HERE, '..', 'round-8', 'CUE-SHEET.md'), 'w').write(write_md())
    for f in CUES['layers']:
        assert os.path.exists(os.path.join(OUT, 'layers', f)), f
    print('ok prototype8')


if __name__ == '__main__':
    main()
