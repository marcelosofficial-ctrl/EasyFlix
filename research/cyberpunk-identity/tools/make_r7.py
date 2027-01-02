"""Round 7: version A (short splayed legs) is the pick. Builds the playable concept opening and its script.
- A red light on the antenna tip with a red glow. It is the one light that is always on, even with the TV off.
- The beam has no drawn lines any more: a soft, wide glow from the whole glass to the title.
- All screen light (room, beam, title, stand lights) is fully off while the TV is off and while the glass flickers.
  Only the glass itself flickers; the room lights up when the TV comes fully on.
- Timing is fitted to the measured start (see ../round-7/ROUND-7-REPORT.md): about 1.3 s until usable, holding in
  the storm only while the app is still loading.
- Sound is optional and synthesised here from scratch (no samples, so no licence questions).
Writes ../prototype/ (index.html, layers/, sound/, cue-sheet.json) and ../round-7/CUE-SHEET.md.
"""
import json, math, os, random, wave
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter
import make_logos as L
import make_crt as K
import make_r6 as R6
import make_projection as P
import make_storyboard as S
import make_storyboard2 as V
import make_storyboard3 as T3

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'prototype')
W, H = S.W, S.H
R6.VERSION = 'A'
RED = (255, 59, 92)                      # antenna light, #FF3B5C
TIP = None                               # antenna tip in frame px, set by tip_px()


def tip_px(angle=22.0):
    a = math.radians(180 - angle)
    d = (math.cos(a), -math.sin(a))
    k = (87.6, 26.0)
    p = (k[0] + d[0] * (22 + 19 + 16 + 3.2), k[1] + d[1] * (22 + 19 + 16 + 3.2))
    return R6.OX + p[0] * R6.KX, R6.OY + p[1] * R6.KY, p


_old_antenna = R6.antenna_svg


def antenna_svg(angle=22.0, lit=True):
    rod, knuckle = _old_antenna(angle, lit)
    _, _, p = tip_px(angle)
    bulb = (f'<circle cx="{p[0]:.2f}" cy="{p[1]:.2f}" r="1.6" fill="#FF3B5C"/>'
            f'<circle cx="{p[0] - 0.4:.2f}" cy="{p[1] - 0.4:.2f}" r="0.55" fill="#FFD0D8"/>')
    return rod + bulb, knuckle


R6.antenna_svg = antenna_svg


def red_glow(strength=1.0):
    """The antenna's red glow: always on, independent of the screen."""
    x, y, _ = tip_px()
    m = Image.new('L', (W, H), 0)
    ImageDraw.Draw(m).ellipse([x - 5, y - 5, x + 5, y + 5], fill=255)
    g = ImageChops.add(m.filter(ImageFilter.GaussianBlur(9)).point(lambda v: min(255, int(v * 4.0))),
                       m.filter(ImageFilter.GaussianBlur(55)).point(lambda v: min(255, int(v * 9.0))))
    return S.tint(g.point(lambda v: int(v * strength)), RED)


def beam(bright, colour=R6.ON):
    """Soft, spread-out glow from the whole glass down to the title: no drawn edges."""
    if bright <= 0:
        return Image.new('RGB', (W, H))
    fl, fr, nr, nl = P.title_corners()
    bl, br, tr, tl = [P.project(p) for p in R6.glass_corners()]
    FL, FR, NR, NL = [P.project(p) for p in (fl, fr, nr, nl)]
    m = Image.new('L', (W, H), 0)
    d = ImageDraw.Draw(m)
    d.polygon([bl, br, FR, FL], fill=120)
    d.polygon([tl, tr, NR, NL], fill=60)
    d.polygon([bl, tl, NL, FL], fill=80)
    d.polygon([br, tr, NR, FR], fill=80)
    y0, y1 = min(p[1] for p in (bl, tl)), max(p[1] for p in (NL, NR))
    fall = np.clip(1 - (np.arange(H) - y0) / max(1, y1 - y0) * 0.55, 0.35, 1)[:, None]
    a = np.asarray(m.filter(ImageFilter.GaussianBlur(26)), float) * fall * 0.75
    wide = np.asarray(m.filter(ImageFilter.GaussianBlur(90)), float) * 0.45     # the spread
    rnd = random.Random(5)
    dust = Image.new('L', (W, H), 0)
    dd = ImageDraw.Draw(dust)
    for _ in range(120):
        s, t = rnd.random(), rnd.random()
        top = (tl[0] + (tr[0] - tl[0]) * s, tl[1] + (tr[1] - tl[1]) * s)
        bot = (NL[0] + (NR[0] - NL[0]) * s, NL[1] + (NR[1] - NL[1]) * s)
        x, y = top[0] + (bot[0] - top[0]) * t, top[1] + (bot[1] - top[1]) * t
        dd.ellipse([x - 0.9, y - 0.9, x + 0.9, y + 0.9], fill=rnd.randrange(60, 160))
    a = np.clip(a + wide + np.asarray(dust.filter(ImageFilter.GaussianBlur(0.7)), float) * 0.5, 0, 255) * bright
    return S.tint(Image.fromarray(a.astype('uint8')), colour)


R6.frustum = lambda bright, colour=R6.ON, reveal=1.0, seed=1, stutter=1.0: beam(bright * stutter, colour)


def tv_layer(play=False, lit=True, screen_fx='', tilt=0.0, bob=0.0, antenna=22.0):
    return R6.tv(play, lit, tilt, bob, screen_fx, antenna)[0]


def play_layer():
    sx, sy, sw, sh, _ = R6.screen_rect()
    inner = K.prism_play(sx + sw * 0.24, sx + sw * 0.82, sy + sh * 0.1, sy + sh * 0.9, n=7, gap=0.24,
                         shifts=[0, 1.5, 0, -1.2, 2.2, 0, 0.6])
    body = K.screen_clip(R6.screen_rect()) + f'<g clip-path="url(#crtscr)">{inner}</g>'
    return S.svg_layer(f'<g transform="translate({R6.OX:.2f},{R6.OY:.2f}) scale({R6.KX:.4f},{R6.KY:.4f})">{body}</g>')


def save_rgb(img, name, q=80):
    img.convert('RGB').save(os.path.join(OUT, 'layers', name), quality=q)


def save_rgba(img, name):
    img.save(os.path.join(OUT, 'layers', name), quality=85)


# ---------------- sound (44.1 kHz mono, synthesised) ----------------
SR = 44100


def env(n, a, d, sustain=0.0, r=0.0):
    t = np.arange(n) / SR
    e = np.minimum(1, t / max(a, 1e-4)) * np.exp(-np.maximum(0, t - a) / max(d, 1e-4))
    return np.maximum(e, sustain * (t < (n / SR - r)))


def noise(n, seed):
    return np.random.default_rng(seed).uniform(-1, 1, n)


def lowpass(x, fc):
    a = math.exp(-2 * math.pi * fc / SR)
    y = np.empty_like(x); acc = 0.0
    for i, v in enumerate(x):
        acc = (1 - a) * v + a * acc; y[i] = acc
    return y


def bandpass(x, lo, hi):
    return lowpass(x, hi) - lowpass(x, lo)


def write_wav(name, x, gain=0.9):
    x = x / max(1e-9, np.max(np.abs(x))) * gain
    n = len(x); fade = min(n, int(SR * 0.004))
    x[-fade:] *= np.linspace(1, 0, fade)
    with wave.open(os.path.join(OUT, 'sound', name), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype('<i2').tobytes())


def sounds():
    t = lambda s: np.arange(int(SR * s)) / SR
    # 1. CRT cold start: a relay thunk, the degauss hum (60 Hz, warbling down) and the flyback whine fading in
    tt = t(1.3)
    thunk = np.sin(2 * math.pi * 52 * tt) * np.exp(-tt / 0.07) + lowpass(noise(len(tt), 1), 900) * np.exp(-tt / 0.02) * 1.5
    hum = (np.sin(2 * math.pi * 60 * tt) + 0.5 * np.sin(2 * math.pi * 120 * tt + 1) + 0.3 * np.sign(np.sin(2 * math.pi * 180 * tt))) \
        * (0.5 + 0.5 * np.sin(2 * math.pi * 9 * tt * np.exp(-tt * 2))) * np.exp(-tt / 0.35) * 0.55
    whine = np.sin(2 * math.pi * 15734 * tt) * np.clip((tt - 0.15) / 0.4, 0, 1) * np.exp(-np.maximum(0, tt - 0.9) / 0.2) * 0.05
    write_wav('crt-cold-start.wav', thunk + hum + whine)
    # 2. old-bulb flicker buzz: a short, gritty 120 Hz burst for each flicker step
    tt = t(0.09)
    buzz = (np.sign(np.sin(2 * math.pi * 120 * tt)) * 0.6 + bandpass(noise(len(tt), 2), 600, 4000)) * env(len(tt), 0.004, 0.03)
    write_wav('flicker-buzz.wav', buzz, 0.7)
    # 3. glass break: a crack, then dozens of tiny shards and tinkles
    tt = t(1.1)
    x = bandpass(noise(len(tt), 3), 1500, 9000) * np.exp(-tt / 0.05) * 2
    rnd = random.Random(4)
    for _ in range(46):
        s = int(SR * rnd.uniform(0.01, 0.6) ** 1.6); n = int(SR * rnd.uniform(0.01, 0.06))
        f = rnd.uniform(2200, 7500)
        seg = np.sin(2 * math.pi * f * np.arange(n) / SR) * np.exp(-np.arange(n) / (n / 4)) * rnd.uniform(0.2, 0.6)
        x[s:s + n] += seg[:len(x) - s]
    write_wav('glass-break.wav', x)
    # 4. electric burst: a fast crackle and a falling zap
    tt = t(0.7)
    crackle = bandpass(noise(len(tt), 5), 200, 6000) * (np.random.default_rng(6).random(len(tt)) > 0.6) * np.exp(-tt / 0.12)
    zap = np.sin(2 * math.pi * np.cumsum(1800 * np.exp(-tt / 0.08) + 90) / SR) * np.exp(-tt / 0.18)
    boom = lowpass(noise(len(tt), 7), 160) * np.exp(-tt / 0.2) * 3
    write_wav('electric-burst.wav', crackle + 0.6 * zap + boom)
    # 5. the swell while the light lines pass: an original, slow-blooming major-ninth pad with a shimmer.
    #    In the spirit of a console boot, but not a copy of any: no melody, no known chord sequence.
    tt = t(1.6)
    pad = np.zeros(len(tt))
    for f, g in ((130.81, 1), (196.0, 0.8), (246.94, 0.7), (293.66, 0.6), (392.0, 0.35)):    # C3 G3 B3 D4 G4
        for det in (-0.35, 0.35):
            pad += g * np.sin(2 * math.pi * f * (1 + det / 100) * tt + np.sin(2 * math.pi * 0.3 * tt))
    shimmer = sum(np.sin(2 * math.pi * f * tt) * 0.08 * (0.5 + 0.5 * np.sin(2 * math.pi * r * tt))
                  for f, r in ((1174.66, 5.1), (1567.98, 6.3), (1975.5, 7.2)))
    swell = (pad * 0.2 + shimmer) * np.clip(tt / 0.5, 0, 1) ** 2 * np.exp(-np.maximum(0, tt - 0.9) / 0.35)
    write_wav('light-swell.wav', swell, 0.6)
    # 6. wind rush during the dive: noise through a rising band
    tt = t(0.9)
    nz = noise(len(tt), 8)
    wind = np.zeros(len(tt))
    step = 2205
    for i in range(0, len(tt), step):
        k = i / len(tt)
        seg = bandpass(nz[max(0, i - 400):i + step], 300 + 1500 * k, 900 + 3500 * k)[-min(step, len(tt) - i):]
        wind[i:i + len(seg)] = seg
    wind *= np.sin(np.pi * np.clip(tt / 0.9, 0, 1)) ** 1.5
    write_wav('dive-wind.wav', wind, 0.7)
    # 7. the calm hold loop (only while the app is still loading): a quiet pad that loops cleanly
    tt = t(2.0)
    loop = sum(np.sin(2 * math.pi * f * tt) for f in (130.81, 196.0, 293.66)) * 0.2 * (0.8 + 0.2 * np.sin(2 * math.pi * 0.5 * tt))
    write_wav('hold-loop.wav', loop, 0.25)


# ---------------- the script ----------------
CUES = {
    'title': 'EasyFlix OPEN, round 7 concept (version A)',
    'frame': [W, H],
    'px': {},
    'usable_ms': 1300, 'gate_ms': 1000, 'end_ms': 1400,
    'why_this_long': 'A warm start of the real app is ready in about 1.0 to 1.2 s (measured, see ROUND-7-REPORT.md), so the reveal lands at about 1.2 s and input works at 1.3 s. A cold first start (about 3 s) holds calmly in the storm until ready.',
    'brightness': [[0, 0], [60, 0], [60, 0.7], [110, 0.7], [110, 0], [150, 0], [150, 0.8], [190, 0.8], [190, 0],
                   [230, 0], [230, 0.5], [330, 0.85], [560, 0.95], [650, 1.15], [660, 1.2], [740, 0.6], [800, 0]],
    'brightness_rule': 'glass flicker steps 60-230 light only the glass; room, beam, title and stand lights follow brightness only from 230 on (they are 0 before)',
    'layers': [
        {'id': 'antenna-glow', 'file': 'antenna-glow.jpg', 'blend': 'screen', 'on': [[0, 1], [1400, 1]], 'note': 'always on'},
        {'id': 'tv-off', 'file': 'tv-off.png', 'on': [[0, 1], [660, 1], [661, 0]]},
        {'id': 'tv-flicker', 'file': 'tv-flicker.png', 'on': 'glass flicker steps 60-110 and 150-190'},
        {'id': 'room', 'file': 'room.jpg', 'blend': 'screen', 'opacity': 'brightness from 230'},
        {'id': 'tv-on', 'file': 'tv-on.png', 'opacity': 'brightness from 230 (0.5 to 1 maps to 0 to 1)'},
        {'id': 'beam', 'file': 'beam.jpg', 'blend': 'screen', 'opacity': 'brightness from 330'},
        {'id': 'title', 'file': 'title.jpg', 'blend': 'screen', 'opacity': 'brightness from 330', 'reveal': [330, 450], 'note': 'scans in far to near'},
        {'id': 'play', 'file': 'play.png', 'draw_in': [450, 560]},
        {'id': 'title-broken-1', 'file': 'title-broken-1.jpg', 'blend': 'screen', 'on': [[660, 1], [700, 0]]},
        {'id': 'title-broken-2', 'file': 'title-broken-2.jpg', 'blend': 'screen', 'on': [[700, 1], [760, 0]]},
        {'id': 'burst', 'file': 'burst.jpg', 'blend': 'screen', 'on': [[660, 1], [800, 0]], 'motion': 'scale 1 to 1.35 toward the camera'},
        {'id': 'dive', 'file': 'dive.jpg', 'on': [[740, 0], [800, 1], [900, 1], [920, 0]], 'motion': 'scale 1 to 2.2 (the camera dives in)'},
        {'id': 'storm', 'file': 'storm.jpg', 'on': [[880, 0], [920, 1]], 'motion': 'drifts left; holds here until ready'},
        {'id': 'overwhelm', 'file': 'overwhelm.jpg', 'on': [[1070, 0], [1110, 1], [1170, 1], [1190, 0]]},
        {'id': 'reveal', 'file': 'reveal.jpg', 'on': [[1170, 0], [1190, 1], [1260, 1], [1300, 0]]},
        {'id': 'app', 'file': 'app.jpg', 'on': [[1170, 0], [1300, 1]], 'motion': 'scale 1.02 to 1.00'},
    ],
    'motion': [
        'tv: shudder +-1.5 deg on each flicker step (60, 150); still from 330 until the breakout',
        'breakout 660: tv kicks back -4 deg and bobs 1.4 units, settles on a spring (bounce 0.2) while it fades by 800',
        'antenna: whips +14 deg at 660, swings back past the rest (-10) at 740, settles by 900 (a damped spring, ~6 Hz)',
        'shards carry momentum: each keeps its launch velocity, with spin, and fades by 900',
        'title 660-760: torn slices slip sideways, the frame is knocked and skewed, prism colours separate, then the beam dies',
    ],
    'flashes': 'exactly 3 in the first second: glass flicker at 60 and 150 (small area; the room stays dark), breakout at 660. Overwhelm at 1,070 to 1,170 is a smooth swell, more than 1 s after the first flash',
    'sound': {
        'default': 'off; a setting "Opening sound" turns it on (Settings > Look and feel). Never plays with reduced motion or when the system is muted',
        'cues': [
            {'t': 0, 'file': 'crt-cold-start.wav', 'gain': 0.8, 'what': 'relay thunk, degauss hum, flyback whine'},
            {'t': 60, 'file': 'flicker-buzz.wav', 'gain': 0.6, 'what': 'old-bulb buzz'},
            {'t': 150, 'file': 'flicker-buzz.wav', 'gain': 0.5, 'what': 'old-bulb buzz'},
            {'t': 240, 'file': 'flicker-buzz.wav', 'gain': 0.25, 'what': 'the struggle, quieter'},
            {'t': 655, 'file': 'glass-break.wav', 'gain': 0.9, 'what': 'the play breaks the glass'},
            {'t': 660, 'file': 'electric-burst.wav', 'gain': 0.8, 'what': 'electric explosion'},
            {'t': 720, 'file': 'light-swell.wav', 'gain': 0.7, 'what': 'original console-style swell while the lines pass'},
            {'t': 740, 'file': 'dive-wind.wav', 'gain': 0.6, 'what': 'wind rush during the dive'},
            {'t': 'on HOLD', 'file': 'hold-loop.wav', 'gain': 0.4, 'what': 'quiet loop only while still loading; fades out over 200 ms at ready'},
        ],
    },
}


def build_layers():
    os.makedirs(os.path.join(OUT, 'layers'), exist_ok=True)
    os.makedirs(os.path.join(OUT, 'sound'), exist_ok=True)
    roll = '<rect x="0" y="0" width="100" height="100" fill="#C9D6FF" opacity="0.6"/><rect x="0" y="30" width="100" height="5" fill="#FFFFFF"/>'
    save_rgba(tv_layer(lit=False), 'tv-off.png')
    save_rgba(tv_layer(lit=False, screen_fx=roll), 'tv-flicker.png')
    save_rgba(tv_layer(lit=True), 'tv-on.png')
    save_rgba(play_layer(), 'play.png')
    rect = R6.tv()[1]
    save_rgb(T3.screen_light(rect, 1.0, R6.ON), 'room.jpg')
    save_rgb(beam(1.0), 'beam.jpg')
    save_rgb(P.projected_title(1.0, 1.0, 0.04, (0, 0), R6.ON, 5), 'title.jpg')
    save_rgb(R6.broken_title(1.0, 0.8, 7), 'title-broken-1.jpg')
    save_rgb(R6.broken_title(0.9, 1.7, 13), 'title-broken-2.jpg')
    save_rgb(R6.burst(Image.new('RGB', (W, H))), 'burst.jpg')
    save_rgb(red_glow(), 'antenna-glow.jpg')
    storm = V.open_frames()[5:]
    for (ms, _, _, im), n in zip(storm, ('dive', 'storm', 'overwhelm', 'reveal', 'app')):
        save_rgb(im, f'{n}.jpg', 82)
    # a still of the whole set lit, for the page and for checking
    lay = tv_layer(lit=True, play=True)
    still = T3.lit_scene(lay, rect, 1.0, R6.ON)
    for layer in (beam(1.0), P.projected_title(1.0, 1.0, 0.04, (0, 0), R6.ON, 5), red_glow()):
        still = ImageChops.add(still, layer)
    still.save(os.path.join(OUT, 'still-on.jpg'), quality=90)
    off = T3.lit_scene(tv_layer(lit=False), rect, 0)
    ImageChops.add(off, red_glow()).save(os.path.join(OUT, 'still-off.jpg'), quality=90)


def cue_sheet_md():
    c = CUES
    rows = '\n'.join(f"| {x['t']} | `{x['file']}` | {x['gain']} | {x['what']} |" for x in c['sound']['cues'])
    lay = '\n'.join(f"| `{l['file']}` | {l.get('blend', 'normal')} | {l.get('note', l.get('motion', ''))} |" for l in c['layers'])
    mot = '\n'.join(f'- {m}' for m in c['motion'])
    return f"""# EasyFlix OPEN: the script (round 7 concept, version A)

This is the reference for the playable concept in `../prototype/index.html` and for the EasyFlix Claude Code chat, which makes its own version to compare. The machine-readable copy is `../prototype/cue-sheet.json`.

## Timing

- **Usable at {c['usable_ms']} ms**, clean at {c['end_ms']} ms. The storm gate is at {c['gate_ms']} ms: if the app is still loading there, it holds calmly (no flashes) until ready.
- {c['why_this_long']}
- Later launches the same day: skip the flicker and the title scan (about 0.8 s).

## Beats

| ms | Beat | Light | Sound |
|---|---|---|---|
| 0 | Dark. Only the antenna's red light glows | all screen light 0 | CRT cold start: thunk, degauss hum, whine |
| 60–110 | Flicker 1: only the glass flashes; the room stays dark | glass only | buzz |
| 150–190 | Flicker 2 | glass only | buzz |
| 230–330 | The struggle: low, unsteady, then it catches | room, stand lights on from here | quieter buzz |
| 330–450 | The beam leaves the whole glass and EASYFLIX scans onto the floor, far to near | beam and title follow brightness | (whine continues) |
| 450–560 | The prism play lines draw in on the glass; the TV holds still | | |
| 560–660 | Charged: everything swells toward violet | brightness to 1.2 | |
| 660 | Breakout: the play explodes out; the TV kicks back; the antenna whips; shards fly | flash 3 | glass break + electric burst |
| 660–760 | Broken projector: the title tears, slips and splits into prism colours, then the beam dies | | |
| 720–900 | The dive into the light lines | | original swell, wind rush |
| 900–1,000 | The storm | | |
| 1,000 | Gate: hold here until ready | | quiet loop only while holding |
| 1,070–1,170 | Overwhelm: a smooth swell, the app shows through the gaps | | |
| 1,170–1,300 | Reveal | | |
| 1,300 | Input on | | |
| 1,400 | Clean | | |

## Light

- {c['brightness_rule']}.
- Brightness keyframes (ms, value): `{c['brightness']}`
- {c['flashes']}.
- The antenna's red light (`#FF3B5C`) and its glow are always on, even with the TV off.

## Motion

{mot}

## Layers (prototype)

| File | Blend | Note |
|---|---|---|
{lay}

## Sound (optional)

- {c['sound']['default']}.
- Every sound is synthesised by `tools/make_r7.py` from scratch, so there is nothing to license. They are rough placeholders: replace them with better ones if you like, under the rules below.

| ms | File | Gain | What |
|---|---|---|---|
{rows}

**Rules for any other sound:**
- Don't use the PlayStation 2 start-up sound or anything close to it: it is Sony's and copyrighted. The swell here is an original in the same spirit.
- Only CC0 or self-made files. On Freesound, filter by the "Creative Commons 0" licence and check each file's own licence line before using it; keep the link in `SOURCES.md`.
"""


def main():
    sx, sy, sw, sh, _ = R6.screen_rect()
    q = [P.project(p) for p in P.title_corners()]
    CUES['px'] = {'play_x': [round(R6.OX + (sx + sw * 0.22) * R6.KX), round(R6.OX + (sx + sw * 0.84) * R6.KX)],
                  'title_y': [round(min(p[1] for p in q)) - 20, round(max(p[1] for p in q)) + 30],
                  'tv_pivot': [round(R6.OX + 50 * R6.KX), round(R6.OY + R6.FLOOR * R6.KY)]}
    build_layers()
    sounds()
    json.dump(CUES, open(os.path.join(OUT, 'cue-sheet.json'), 'w'), indent=1)
    os.makedirs(os.path.join(HERE, '..', 'round-7'), exist_ok=True)
    open(os.path.join(HERE, '..', 'round-7', 'CUE-SHEET.md'), 'w').write(cue_sheet_md())
    # self-check: every file the script names exists
    for l in CUES['layers']:
        assert os.path.exists(os.path.join(OUT, 'layers', l['file'])), l['file']
    for c in CUES['sound']['cues']:
        assert os.path.exists(os.path.join(OUT, 'sound', c['file'])), c['file']
    print('ok r7', sorted(os.listdir(os.path.join(OUT, 'layers'))))


if __name__ == '__main__':
    main()
