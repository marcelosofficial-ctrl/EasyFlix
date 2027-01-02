"""Round 6, the last concept round. Concept mockups only: the EasyFlix Claude Code chat does the final logo files
and all motion, and should improve on these, not trace them.
- Version A: short, splayed, tapered cyberpunk legs (mid-century TV shape). Version B: the round-5 stand.
- Both: a telescopic antenna that comes out of the side and leans in over the top at an angle.
- The beam now leaves the WHOLE glass, edge to edge: a hard-edged frustum from the four glass corners to the title
  on the floor (glass bottom edge -> far edge of the title, glass top edge -> near edge), with faceted faces.
- The breakout glitches the title like a broken projector: torn slices, a knocked frame, prism colour dispersion.
Writes ../logo/r6/{A-legs,B-stand}/ and ../storyboard-v6/{A,B}/ plus projection-r6.json.
Tanker is read from TANKER_OTF (never committed). Array could not be downloaded here (fontshare.com is blocked).
"""
import json, math, os, random
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter
import make_logos as L
import make_crt as K
import make_stand as ST
import make_projection as P
import make_storyboard as S
import make_storyboard2 as V
import make_storyboard3 as T3

HERE = os.path.dirname(os.path.abspath(__file__))
W, H = S.W, S.H
BODY = dict(x=14, y=16, w=72, h=54)       # housing; underside at y=70, room above for the antenna
DY = 8.0                                  # the round-5 stand was drawn for an underside at 62
FLOOR = 91.0
PIVOT = (50.0, 71.2)
VERSION = 'B'


def poly(pts, fill, extra=''):
    return L.poly(pts, fill, extra)


def taper(a, b, w0, w1, fill):
    ang = math.atan2(b[1] - a[1], b[0] - a[0]); nx, ny = -math.sin(ang), math.cos(ang)
    return poly([(a[0] + nx * w0, a[1] + ny * w0), (b[0] + nx * w1, b[1] + ny * w1),
                 (b[0] - nx * w1, b[1] - ny * w1), (a[0] - nx * w0, a[1] - ny * w0)], fill)


def antenna_svg(angle=22.0, lit=True):
    """Telescopic rod from a knuckle on the right side, leaning in over the top. angle = degrees above horizontal."""
    k = (87.6, 26.0)
    a = math.radians(180 - angle)
    d = (math.cos(a), -math.sin(a))
    out, p, r = [], k, 0.0
    for ln, w in ((22, 1.6), (19, 1.15), (16, 0.8)):
        q = (p[0] + d[0] * ln, p[1] + d[1] * ln)
        out.append(taper(p, q, w, w * 0.92, 'url(#steel)'))
        out.append(taper(p, (p[0] + d[0] * 1.4, p[1] + d[1] * 1.4), w * 1.25, w * 1.25, '#5D6678'))   # collar
        p = q
    tip = (p[0] + d[0] * 3.2, p[1] + d[1] * 3.2)
    out.append(taper(p, tip, 0.9, 0.0, '#9AA3B4'))
    out.append(f'<circle cx="{p[0]:.2f}" cy="{p[1]:.2f}" r="0.9" fill="{"#35D3FF" if lit else "#1C2A34"}"/>')
    knuckle = ST.hexagon(k, 2.4, '#20242E', 'stroke="#9AA3B4" stroke-width="0.45"') + ST.hexagon(k, 0.9, '#35D3FF' if lit else '#1C2A34')
    return ''.join(out), knuckle


def legs_svg(lit=True):
    """Four short splayed legs, tapered, with a cyan collar light and a chamfered steel foot."""
    o = [poly([(25, 69.4), (75, 69.4), (77, 71.2), (75, 73.0), (25, 73.0), (23, 71.2)], '#20242E'),
         poly([(26, 69.4), (74, 69.4), (74.6, 70.1), (25.4, 70.1)], '#9AA3B4')]
    back = [((35, 72.4), (30.5, 88.6)), ((65, 72.4), (69.5, 88.6))]
    front = [((29, 72.6), (20.5, FLOOR - 0.6)), ((71, 72.6), (79.5, FLOOR - 0.6))]
    legs = ''
    for (a, b), fill, w in [(l, '#2A2F3B', 1.7) for l in back] + [(l, 'url(#steel)', 2.3) for l in front]:
        legs += taper(a, b, w, w * 0.42, fill)
        c0 = (a[0] + (b[0] - a[0]) * 0.18, a[1] + (b[1] - a[1]) * 0.18)
        c1 = (a[0] + (b[0] - a[0]) * 0.26, a[1] + (b[1] - a[1]) * 0.26)
        legs += taper(c0, c1, w * 0.95, w * 0.9, ('#35D3FF' if lit else '#1C2A34') if fill != '#2A2F3B' else '#3A4050')
        f0 = (a[0] + (b[0] - a[0]) * 0.86, a[1] + (b[1] - a[1]) * 0.86)
        legs += taper(f0, b, w * 0.55, w * 0.2, '#FF4FD8' if (lit and fill != '#2A2F3B') else '#6F788B')
    return legs + ''.join(o)


def mark(play=True, lit=True, tilt=0.0, bob=0.0, shadow=True, screen_fx='', antenna=22.0, version=None):
    v = version or VERSION
    body, scr = K.crt(stand=False, led=lit, glow=lit, **BODY)
    sx, sy, sw, sh, _ = scr
    inner = K.prism_play(sx + sw * 0.24, sx + sw * 0.82, sy + sh * 0.1, sy + sh * 0.9, n=7, gap=0.24,
                         shifts=[0, 1.5, 0, -1.2, 2.2, 0, 0.6]) if play else ''
    inner += screen_fx
    rod, knuckle = antenna_svg(antenna, lit)
    housing = rod + body + K.screen_clip(scr) + f'<g clip-path="url(#crtscr)">{inner}</g>' + K.T.sheen(scr) + knuckle
    sh_ = f'<ellipse cx="50" cy="{FLOOR}" rx="36" ry="1.6" fill="#000" opacity="0.5"/>' if shadow else ''
    if v == 'A':   # the whole set rocks about the middle of the floor line
        return sh_ + f'<g transform="translate(0,{-bob:.2f}) rotate({tilt:.2f} 50 {FLOOR})">{legs_svg(lit)}{housing}</g>'
    stand = f'<g transform="translate(0,{DY})">{ST.stand_svg(lit)}</g>'
    return sh_ + stand + f'<g transform="translate(0,{-bob:.2f}) rotate({tilt:.2f} {PIVOT[0]} {PIVOT[1]})">{housing}</g>'


def screen_rect():
    return K.crt(stand=False, **BODY)[1]


# ---- hook the projection and storyboard code up to this monitor ----
import sys
P.M = sys.modules[__name__]
P.SX, P.SY, P.SW, P.SH, P.SR = screen_rect()
P.GLASS = dict(x0=P.SX - 50, x1=P.SX + P.SW - 50, y0=FLOOR - (P.SY + P.SH), y1=FLOOR - P.SY)
OX, OY, KX, KY = P.tv_affine()
T3.G, T3.OX, T3.OY, T3.SIZE = sys.modules[__name__], OX, OY, KX * 100
ON, FLICK, CHARGED, BREAK = (150, 112, 255), (170, 200, 255), (175, 95, 255), (200, 90, 240)


def glass_corners():
    g = P.GLASS
    return [(g['x0'], g['y0'], 0.0), (g['x1'], g['y0'], 0.0), (g['x1'], g['y1'], 0.0), (g['x0'], g['y1'], 0.0)]   # BL BR TR TL


def frustum(bright, colour=ON, reveal=1.0, seed=1, stutter=1.0):
    """The beam from the whole glass: glass bottom edge -> far edge of the title, top edge -> near edge."""
    if bright <= 0 or reveal <= 0:
        return Image.new('RGB', (W, H))
    fl, fr, nr, nl = P.title_corners()
    if reveal < 1:
        nr = (nr[0], 0.0, fr[2] + (nr[2] - fr[2]) * reveal); nl = (nl[0], 0.0, fl[2] + (nl[2] - fl[2]) * reveal)
    bl, br, tr, tl = [P.project(p) for p in glass_corners()]
    FL, FR, NR, NL = [P.project(p) for p in (fl, fr, nr, nl)]
    faces = [([bl, br, FR, FL], 150), ([bl, tl, NL, FL], 95), ([br, tr, NR, FR], 95), ([tl, tr, NR, NL], 55)]
    m = Image.new('L', (W, H), 0)
    for pts, a in faces:
        f = Image.new('L', (W, H), 0)
        ImageDraw.Draw(f).polygon(pts, fill=a)
        m = ImageChops.add(m, f)
    y0, y1 = min(p[1] for p in (bl, br, tl, tr)), max(p[1] for p in (NL, NR))
    fall = np.clip(1 - (np.arange(H) - y0) / max(1, y1 - y0) * 0.6, 0.3, 1)[:, None]
    a = np.asarray(m.filter(ImageFilter.GaussianBlur(2.5)), float) * fall * 0.55
    e = Image.new('L', (W, H), 0)
    de = ImageDraw.Draw(e)
    for g, f in ((bl, FL), (br, FR), (tl, NL), (tr, NR)):   # hard corner edges make it read as angular
        de.line([g, f], fill=150, width=2)
    de.line([tl, tr, br, bl, tl], fill=120, width=2)
    rnd = random.Random(seed)
    for _ in range(140):   # dust caught in the beam
        s, t = rnd.random(), rnd.random()
        top = (tl[0] + (tr[0] - tl[0]) * s, tl[1] + (tr[1] - tl[1]) * s)
        bot = (NL[0] + (NR[0] - NL[0]) * s, NL[1] + (NR[1] - NL[1]) * s)
        x, y = top[0] + (bot[0] - top[0]) * t, top[1] + (bot[1] - top[1]) * t
        de.ellipse([x - 0.9, y - 0.9, x + 0.9, y + 0.9], fill=rnd.randrange(80, 200))
    a = np.clip(a + np.asarray(e.filter(ImageFilter.GaussianBlur(1.0)), float) * 0.55, 0, 255) * bright * stutter
    return S.tint(Image.fromarray(a.astype('uint8')), colour)


PRISM = [(0x35, 0xD3, 0xFF), (0xB1, 0x4D, 0xFF), (0xFF, 0x4F, 0xD8), (0xFF, 0xB2, 0x3E)]


def broken_title(bright, severity=1.0, seed=11, colour=BREAK):
    """The title as if from a broken projector: torn, shifted slices; a knocked, skewed frame; prism dispersion."""
    if P._TEX is None:
        P._TEX = P.title_texture()
    tex = P._TEX[0]
    tw, th = tex.size
    rnd = random.Random(seed)
    torn = Image.new('RGB', (tw, th))
    y = 0
    while y < th:   # horizontal tears, the way a jammed film gate slips
        h = rnd.randrange(th // 14, th // 5)
        dx = int(rnd.gauss(0, 0.07 * tw * severity))
        band = tex.crop((0, y, tw, min(th, y + h)))
        if rnd.random() < 0.15 * severity:
            band = band.point(lambda v: v // 3)
        torn.paste(band, (dx, y))
        y += h
    quad = [P.project(p) for p in P.title_corners()]
    kick = (rnd.uniform(-18, 18) * severity, rnd.uniform(-8, 8) * severity)
    skew = rnd.uniform(-0.05, 0.05) * severity
    cx = sum(p[0] for p in quad) / 4
    quad = [(x + kick[0] + (y - quad[0][1]) * skew, y + kick[1]) for x, y in quad]
    out = Image.new('RGB', (W, H))
    lum = torn.convert('L')
    for i, c in enumerate(PRISM):   # each colour lands at its own size and offset, like light through a prism
        s = 1 + (i - 1.5) * 0.05 * severity
        q = [(cx + (x - cx) * s + (i - 1.5) * 9 * severity, y + (i - 1.5) * 3 * severity) for x, y in quad]
        out = ImageChops.add(out, S.tint(P.warp(Image.merge('RGB', [lum] * 3), q).split()[0], c).point(lambda v: int(v * 0.62)))
    out = ImageChops.screen(out, out.filter(ImageFilter.GaussianBlur(12)).point(lambda v: int(v * 0.7)))
    arr = np.asarray(out, float) * bright
    arr[::3] *= 0.75                                   # scanline roll
    return Image.fromarray(np.clip(arr, 0, 255).astype('uint8'))


def tv(play=True, lit=True, tilt=0.0, bob=0.0, screen_fx='', antenna=22.0):
    lay = S.svg_layer(f'<g transform="translate({OX:.2f},{OY:.2f}) scale({KX:.4f},{KY:.4f})">'
                      f'{mark(play, lit, tilt, bob, True, screen_fx, antenna)}</g>')
    rect = (OX + (P.SX + P.SW / 2) * KX, OY + (P.SY + P.SH / 2 - bob) * KY, P.SW * KX, P.SH * KY, tilt)
    return lay, rect


def scene(bright, colour=ON, reveal=1.0, title=1.0, ca=0.04, play=True, lit=True, tilt=0.0, bob=0.0,
          screen_fx='', antenna=22.0, seed=0, broken=0.0, stutter=1.0):
    lay, rect = tv(play, lit and bright > 0, tilt, bob, screen_fx, antenna)
    out = T3.lit_scene(lay, rect, bright, colour)
    if bright > 0 and title > 0:
        out = ImageChops.add(out, frustum(bright * title, colour, reveal, seed, stutter))
        t = broken_title(bright * title, broken, seed) if broken else P.projected_title(bright * title, reveal, ca, (0, 0), colour, seed)
        out = ImageChops.add(out, t)
    return out


def burst(img, seed=3):
    p = S.svg_layer(K.prism_play(W / 2 - 60, W / 2 + 360, H / 2 - 230, H / 2 + 170, n=9, gap=0.24, fringe=5,
                                 shifts=[0, 10, 0, -6, 12, 0, 0, 8, 0], prefix='l5'))
    img = ImageChops.screen(img, S.glow(V.flat(p), 40, 0.5, S.MAG))
    return V.rgb_split(ImageChops.screen(img, V.shards(seed, 320)), 6)


def frames():
    roll = '<rect x="0" y="0" width="100" height="100" fill="#C9D6FF" opacity="0.5"/><rect x="0" y="30" width="100" height="5" fill="#FFFFFF"/>'
    return [
        (0, 'Off', 'The monitor in the dark, antenna up. Nothing is lit.', scene(0, lit=False, play=False)),
        (120, 'Bulb flicker', 'The light stutters on like an old bulb; the room lights only while the glass does. The antenna quivers.',
         S.chroma(scene(0.5, FLICK, play=False, screen_fx=roll, title=0, antenna=24).convert('RGBA'), d=4)),
        (480, 'Title projecting', 'The beam leaves the WHOLE glass, edge to edge, as a hard-edged frustum, and EASYFLIX scans onto the floor.',
         scene(0.8, ON, reveal=0.6, ca=0.09, play=False, seed=4)),
        (700, 'Title on', 'The title rests on the floor; the prism lines draw in on the glass. Everything is lit by one brightness.',
         scene(0.95, ON, ca=0.04, seed=5)),
        (880, 'Breakout', 'The play explodes out of the glass. The housing kicks back, the antenna whips, and the title tears like a jammed projector.',
         burst(scene(1.2, BREAK, play=False, tilt=-4, bob=1.4, antenna=36, broken=0.7, seed=7, stutter=0.8))),
        (940, 'Broken projector', 'The title slips, doubles and splits into prism colours as the beam stutters, then dies; the antenna is still swinging back.',
         V.rgb_split(scene(0.9, BREAK, play=False, tilt=2, bob=0.4, antenna=12, broken=1.6, seed=13, stutter=0.5), 9)),
    ]


def build(version):
    global VERSION
    VERSION = version
    name = {'A': 'A-legs', 'B': 'B-stand'}[version]
    out = os.path.join(L.OUT, 'r6', name)
    os.makedirs(out, exist_ok=True)
    open(os.path.join(out, 'mark.svg'), 'w').write(L.svg(100, 100, mark()))
    L.render(L.svg(100, 100, L.tile(lambda: mark(shadow=False), scale=0.9)), 256, 256).save(os.path.join(out, 'icon-256.png'))
    scene(1.0, seed=2).save(os.path.join(out, 'hero.jpg'), quality=90)
    V.OUT = os.path.join(HERE, '..', 'storyboard-v6')
    V.write(version, frames())


def main():
    build('A')
    build('B')
    corners = P.title_corners()
    geo = {'units': 'mark units, world y up, glass plane z = 0, floor y = 0 (mark y 91)',
           'camera': P.CAM, 'glass_world_corners_BL_BR_TR_TL': glass_corners(),
           'title_floor_corners_far_left_far_right_near_right_near_left': corners,
           'beam': 'a frustum: glass bottom edge -> far edge of the title, glass top edge -> near edge, side edges likewise',
           'glass_screen_px': [[round(v, 1) for v in P.project(p)] for p in glass_corners()],
           'title_screen_px': [[round(v, 1) for v in P.project(p)] for p in corners]}
    json.dump(geo, open(os.path.join(L.OUT, 'r6', 'projection-r6.json'), 'w'), indent=1)
    print('ok r6')


if __name__ == '__main__':
    main()
