"""Round 8: version A rebuilt on an explicit construction, plus the fixes the owner listed.

Construction (phi = 1.618..., all in the 100-unit mark box, y down). One number starts the chain, the glass height
HG = 26, and everything else follows from it. See ../round-8/CONSTRUCTION.md for the table and the reasons.
- Glass: a golden rectangle, HG x HG*phi (between a 4:3 CRT and 16:9 film, fitting a movie app).
- Bezel B = HG/phi^3; chin = B*phi. Then the housing height equals the glass width exactly (HG + B*phi^2 = HG*phi).
- Corners: glass radius B/phi^2, housing radius = glass radius * phi. Hard, not bubbly.
- Unit stroke U = B/phi^3: every line weight is U*phi^k.
- Play: an equilateral triangle (60 degree angles) of height HG/phi, with its centroid (= circumcentre, the optical
  centre of an equilateral triangle) on the glass centre. 7 bars; gap = bar/phi^2.
- Legs: drop = housing height/phi^2; front feet under the housing edges; tops at W/2*phi/2 -> a 17.9 degree splay.
- Antenna: length W/phi, at 180 - 137.5 = 42.5 degrees (the golden angle), segments phi^2 : phi : 1.
- Title on the floor: width W*phi, depth width/phi. Wordmark spaced optically (equal light between letters).
The body is bilaterally symmetric; the antenna is the one deliberate asymmetric accent.
Fixes: no circle on the TV side (the knuckle is gone); everything but the antenna light is dark whenever the glass
is off (tested in ../prototype/test-dark.mjs); two clear flickers; the play bursts out of the glass and its lines
are a transparent window onto the app.
"""
import json, math, os, random
import numpy as np
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
from fontTools.ttLib import TTFont
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont
import make_logos as L
import make_crt as K
import make_tv as T
import make_projection as P
import make_storyboard as S
import make_storyboard2 as V
import make_storyboard3 as T3

HERE = os.path.dirname(os.path.abspath(__file__))
PHI = (1 + 5 ** 0.5) / 2
W, H = S.W, S.H

# ---------------- the construction ----------------
HG = 26.0
WG = HG * PHI
B = HG / PHI ** 3
CHIN = B * PHI
WB, HB = WG + 2 * B, HG + B + CHIN            # housing; HB == WG
U = B / PHI ** 3
RG, RB = B / PHI ** 2, B / PHI ** 2 * PHI
LEG = HB / PHI ** 2
ANT_LEN, ANT_ANG = WB / PHI, 180 - 360 / PHI ** 2     # 42.49 degrees
ANT_RISE = ANT_LEN * math.sin(math.radians(ANT_ANG))
Y0 = 50 - (HB + LEG - (ANT_RISE - B)) / 2     # centre the whole figure, antenna tip to feet, in the box
X0 = 50 - WB / 2
GX, GY = X0 + B, Y0 + B                       # glass top-left
CX, CY = X0 + WB / 2, GY + HG / 2             # glass centre
FLOOR = Y0 + HB + LEG
HP = HG / PHI                                 # play height
DP = HP * math.sqrt(3) / 2                    # play depth (equilateral)
BAR_PITCH = HP / 7
BAR = BAR_PITCH * PHI ** 2 / (PHI ** 2 + 1)
TITLE_W = WB * PHI
TITLE_D = TITLE_W / PHI
RED = '#FF3B5C'
SPEC = K.SPECTRUM


def poly(p, fill, extra=''):
    return L.poly(p, fill, extra)


def taper(a, b, w0, w1, fill):
    ang = math.atan2(b[1] - a[1], b[0] - a[0]); nx, ny = -math.sin(ang), math.cos(ang)
    return poly([(a[0] + nx * w0, a[1] + ny * w0), (b[0] + nx * w1, b[1] + ny * w1),
                 (b[0] - nx * w1, b[1] - ny * w1), (a[0] - nx * w0, a[1] - ny * w0)], fill)


def rrect(x, y, w, h, r, fill, extra=''):
    return f'<rect x="{x:.3f}" y="{y:.3f}" width="{w:.3f}" height="{h:.3f}" rx="{r:.3f}" fill="{fill}" {extra}/>'


def glass_rect():
    return GX, GY, WG, HG, RG


def play_points():
    x0, x1 = CX - DP / 3, CX + DP * 2 / 3
    return [(x0, CY - HP / 2), (x0, CY + HP / 2), (x1, CY)]


def play_bars():
    """The 7 bars of the play, as polygons (clipped from the equilateral triangle)."""
    tri, yt = play_points(), CY - HP / 2
    out = []
    for i in range(7):
        top = yt + BAR_PITCH * i + (BAR_PITCH - BAR) / 2
        band = L.clip(L.clip(tri, 0, -1, top), 0, 1, -(top + BAR))
        out.append(band)
    return out


def play_svg(fringe=True, prefix='p8'):
    bars, fr, body = play_bars(), [], []
    f = U / PHI
    for i, b in enumerate(bars):
        if fringe:
            fr.append(poly([(x - f, y) for x, y in b], K.C['cyan'], 'opacity="0.9"'))
            fr.append(poly([(x + f, y) for x, y in b], K.C['magenta'], 'opacity="0.9"'))
        body.append(poly(b, f'url(#{prefix}{i})'))
    return K.defs_spectrum(prefix) + ''.join(fr + body)


def housing_svg(lit=True, play=True, screen_fx=''):
    p = [T.steel_defs(),
         '<defs><linearGradient id="bezel8" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#5D6678"/>'
         '<stop offset="1" stop-color="#9AA3B4"/></linearGradient></defs>',
         rrect(X0, Y0, WB, HB, RB, 'url(#steel)'),
         rrect(GX - U / PHI, GY - U / PHI, WG + 2 * U / PHI, HG + 2 * U / PHI, RG + U / PHI, 'url(#bezel8)'),
         rrect(GX, GY, WG, HG, RG, '#07080E')]
    if lit:
        p.append(rrect(GX, GY, WG, HG, RG, 'url(#glow)'))
    cl = f'<defs><clipPath id="g8"><rect x="{GX:.3f}" y="{GY:.3f}" width="{WG:.3f}" height="{HG:.3f}" rx="{RG:.3f}"/></clipPath></defs>'
    p.append(cl + f'<g clip-path="url(#g8)">{play_svg() if play else ""}{screen_fx}</g>')
    p.append(T.sheen(glass_rect()))
    cy = Y0 + HB - CHIN / 2
    p.append(rrect(X0 + B, cy - U / PHI / 2, WG / PHI ** 3, U / PHI, U / PHI / 2, '#7A8396'))    # vent slot
    if lit:
        p.append(f'<circle cx="{X0 + WB - B:.3f}" cy="{cy:.3f}" r="{U / PHI:.3f}" fill="{K.C["cyan"]}"/>')  # power LED
    return ''.join(p)


def leg_geometry():
    cx, top = CX, Y0 + HB
    fa, ff = WB / 2 * PHI / 2, WB / 2
    ba = WB / 2 / PHI
    splay = ff - fa
    front = [((cx - fa, top), (cx - ff, FLOOR)), ((cx + fa, top), (cx + ff, FLOOR))]
    back = [((cx - ba, top), (cx - ba - splay / PHI, FLOOR - LEG / PHI ** 4)), ((cx + ba, top), (cx + ba + splay / PHI, FLOOR - LEG / PHI ** 4))]
    return front, back


def legs_svg(lit=True):
    front, back = leg_geometry()
    o = []
    for (a, b), fill, w in [(l, '#2A2F3B', U / PHI) for l in back] + [(l, 'url(#steel)', U) for l in front]:
        lit_leg = fill != '#2A2F3B'
        o.append(taper(a, b, w * PHI / 2, w / PHI / 2, fill))
        at = lambda k: (a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k)
        k0 = 1 / PHI ** 2
        o.append(taper(at(k0), at(k0 + U / PHI / LEG), w * 0.62, w * 0.6, ('#35D3FF' if lit else '#1C2A34') if lit_leg else '#3A4050'))
        o.append(taper(at(1 - 1 / PHI ** 3 / PHI), b, w * 0.33, w * 0.12, ('#FF4FD8' if lit else '#6F788B') if lit_leg else '#6F788B'))
    o.append(rrect(CX - WB / PHI / 2, Y0 + HB - U / 2, WB / PHI, U, U / 2, '#20242E'))   # mounting bar
    return ''.join(o)


def antenna_base():
    return X0 + WB - U, Y0 + B


def antenna_tip(extra_deg=0.0):
    bx, by = antenna_base()
    a = math.radians(180 - ANT_ANG - extra_deg)
    return bx + math.cos(a) * ANT_LEN, by - math.sin(a) * ANT_LEN


def antenna_svg(extra_deg=0.0):
    """Telescopic rod from inside the right side (no knuckle, no circle), segments phi^2 : phi : 1, red light on top.
    The red light is always on."""
    bx, by = antenna_base()
    a = math.radians(180 - ANT_ANG - extra_deg)
    d = (math.cos(a), -math.sin(a))
    segs = [PHI ** 2, PHI, 1.0]
    tot = sum(segs)
    o, p = [], (bx, by)
    for k, s in enumerate(segs):
        q = (p[0] + d[0] * ANT_LEN * s / tot, p[1] + d[1] * ANT_LEN * s / tot)
        w = U / PHI ** k / 2
        o.append(taper(p, q, w, w * 0.94, 'url(#steel)'))
        p = q
    r = U
    o.append(f'<circle cx="{p[0]:.3f}" cy="{p[1]:.3f}" r="{r:.3f}" fill="{RED}"/>')
    o.append(f'<circle cx="{p[0] - r / PHI ** 2:.3f}" cy="{p[1] - r / PHI ** 2:.3f}" r="{r / PHI ** 2:.3f}" fill="#FFD0D8"/>')
    return ''.join(o)


def mark(lit=True, play=True, screen_fx='', antenna=True, shadow=True, extra_deg=0.0):
    sh = f'<ellipse cx="{CX:.3f}" cy="{FLOOR:.3f}" rx="{WB / 2:.3f}" ry="{U:.3f}" fill="#000" opacity="0.5"/>' if shadow else ''
    # the antenna is drawn first so the housing hides its base: it enters the side with no visible joint
    return sh + legs_svg(lit) + (antenna_svg(extra_deg) if antenna else '') + housing_svg(lit, play, screen_fx)


# ---------------- optical spacing of the wordmark ----------------
TANKER = P.TANKER


def glyph_profiles(f, gs, g, scale=0.5):
    pen = SVGPathPen(gs)
    gs[g].draw(TransformPen(pen, (scale, 0, 0, -scale, 0, 760 * scale)))
    adv = f['hmtx'][g][0] * scale
    w, h = int(adv + 4), int(780 * scale)
    m = np.asarray(L.render(L.svg(w, h, f'<path d="{pen.getCommands()}" fill="#fff"/>'), w, h).split()[3]) > 127
    left = np.where(m.any(1), m.argmax(1), np.nan)
    right = np.where(m.any(1), w - 1 - m[:, ::-1].argmax(1), np.nan)
    return left, right, adv


def optical_advances(text='EASYFLIX', scale=0.5):
    """Set each pair so the mean light between the letters (gap capped at one stem) is the same: stem / phi^2."""
    f = TTFont(TANKER); gs, cm = f.getGlyphSet(), f.getBestCmap()
    prof = [glyph_profiles(f, gs, cm[ord(c)], scale) for c in text]
    stem = (181 - 43) * scale                              # Tanker I stem, measured
    target, cap = 86 * scale, stem                      # the light of the font's own I-I pair (43 + 43 units)
    xs, x = [0.0], 0.0
    for (lL, rL, advL), (lR, rR, advR) in zip(prof, prof[1:]):
        def mean_gap(dx):
            g = (dx + lR) - rL
            g = np.where(np.isnan(g), cap, np.minimum(g, cap))
            return float(np.mean(g))
        lo, hi = 0.0, advL * 2
        for _ in range(40):                                # solve mean_gap(dx) = target
            mid = (lo + hi) / 2
            lo, hi = (mid, hi) if mean_gap(mid) < target else (lo, mid)
        both = ~np.isnan(rL) & ~np.isnan(lR)
        dx_min = float(np.max(rL[both] - lR[both])) + target / PHI   # never closer than target/phi anywhere
        x += max((lo + hi) / 2, dx_min)
        xs.append(x)
    default = [0.0]
    for (_, _, a) in prof[:-1]:
        default.append(default[-1] + a)
    return [v / scale for v in xs], [v / scale for v in default]


def tanker_paths_optical(size=400.0, tracking=None):
    f = TTFont(TANKER); gs, cm = f.getGlyphSet(), f.getBestCmap()
    sc = size / f['head'].unitsPerEm
    xs, _ = optical_advances()
    parts = []
    for ch, x in zip('EASYFLIX', xs):
        pen = SVGPathPen(gs)
        gs[cm[ord(ch)]].draw(TransformPen(pen, (sc, 0, 0, -sc, x * sc, 0)))
        parts.append(pen.getCommands())
    last = cm[ord('X')]
    width = xs[-1] * sc + f['hmtx'][last][0] * sc
    return parts, width, 760 * sc, -10 * sc


# ---------------- hook the scene code to this geometry ----------------
import sys
me = sys.modules[__name__]
P.M = me
P.CAM = dict(P.CAM, f=1060.0, cy=H / 2 - 20)
P.SX, P.SY, P.SW, P.SH, P.SR = glass_rect()
P.GLASS = dict(x0=GX - 50, x1=GX + WG - 50, y0=FLOOR - (GY + HG), y1=FLOOR - GY)
P.TITLE = dict(x0=-TITLE_W / 2, x1=TITLE_W / 2, z_far=-LEG, z_near=-LEG - TITLE_D)
P.tanker_paths = tanker_paths_optical
P._TEX = None
OX, OY, KX, KY = P.tv_affine()
T3.G, T3.OX, T3.OY, T3.SIZE = me, OX, OY, KX * 100
ON = (150, 112, 255)


def screen_rect():
    return glass_rect()


def to_px(x, y):
    return OX + x * KX, OY + y * KY


def layer(body):
    return S.svg_layer(f'<g transform="translate({OX:.2f},{OY:.2f}) scale({KX:.4f},{KY:.4f})">{body}</g>')


def glass_corners_world():
    g = P.GLASS
    return [(g['x0'], g['y0'], 0.0), (g['x1'], g['y0'], 0.0), (g['x1'], g['y1'], 0.0), (g['x0'], g['y1'], 0.0)]


def beam(bright, colour=ON):
    if bright <= 0:
        return Image.new('RGB', (W, H))
    fl, fr, nr, nl = P.title_corners()
    bl, br, tr, tl = [P.project(p) for p in glass_corners_world()]
    FL, FR, NR, NL = [P.project(p) for p in (fl, fr, nr, nl)]
    m = Image.new('L', (W, H), 0)
    d = ImageDraw.Draw(m)
    for pts, a in (([bl, br, FR, FL], 120), ([tl, tr, NR, NL], 60), ([bl, tl, NL, FL], 80), ([br, tr, NR, FR], 80)):
        d.polygon(pts, fill=a)
    y0, y1 = min(p[1] for p in (bl, tl)), max(p[1] for p in (NL, NR))
    fall = np.clip(1 - (np.arange(H) - y0) / max(1, y1 - y0) * 0.55, 0.35, 1)[:, None]
    a = np.asarray(m.filter(ImageFilter.GaussianBlur(26)), float) * fall * 0.75 + np.asarray(m.filter(ImageFilter.GaussianBlur(90)), float) * 0.45
    return S.tint(Image.fromarray(np.clip(a * bright, 0, 255).astype('uint8')), colour)


def red_glow():
    """Analytic falloff (no blur box edges): a hot core and a wide halo around the antenna light."""
    x, y = to_px(*antenna_tip())
    yy, xx = np.mgrid[0:H, 0:W]
    d2 = (xx - x) ** 2 + (yy - y) ** 2
    a = 255 * (np.exp(-d2 / (2 * 6 ** 2)) + 0.55 * np.exp(-d2 / (2 * 38 ** 2)))
    return S.tint(Image.fromarray(np.clip(a, 0, 255).astype('uint8')), (255, 59, 92))


# ---------------- construction overlay ----------------
def overlay(px=1000):
    k = px / 100
    base = L.render(L.svg(100, 100, mark()), px, px)
    im = Image.new('RGBA', (px, px), (5, 6, 10, 255))
    im.alpha_composite(base)
    d = ImageDraw.Draw(im)
    gcol, ccol, tcol = (60, 66, 84, 255), (53, 211, 255, 200), (255, 178, 62, 230)
    step = B                                         # the base grid: one bezel
    x = X0 % step
    while x < 100:
        d.line([(x * k, 0), (x * k, px)], fill=gcol, width=1); x += step
    y = Y0 % step
    while y < 100:
        d.line([(0, y * k), (px, y * k)], fill=gcol, width=1); y += step
    R = lambda x0, y0, w, h, c, wd=2: d.rectangle([x0 * k, y0 * k, (x0 + w) * k, (y0 + h) * k], outline=c, width=wd)
    R(GX, GY, WG, HG, ccol)                          # golden rectangle: the glass
    R(GX, GY, HG, HG, (123, 108, 255, 200))          # its square; the rest is a smaller golden rectangle
    R(X0, Y0, WB, HB, tcol)                          # housing
    tri = play_points()
    cr = HP / math.sqrt(3)
    d.polygon([(x * k, y * k) for x, y in tri], outline=(255, 79, 216, 230), width=2)
    d.ellipse([(CX - cr) * k, (CY - cr) * k, (CX + cr) * k, (CY + cr) * k], outline=(255, 79, 216, 160), width=1)
    d.line([(CX - 1.5) * k, CY * k, (CX + 1.5) * k, CY * k], fill=(255, 255, 255, 255), width=2)
    d.line([CX * k, (CY - 1.5) * k, CX * k, (CY + 1.5) * k], fill=(255, 255, 255, 255), width=2)
    for r, c in ((RB, tcol), (RG, ccol)):            # the two corner radii, ratio phi
        d.ellipse([(X0 + WB - 2 * RB if r == RB else GX + WG - 2 * RG) * k, (Y0 if r == RB else GY) * k,
                   (X0 + WB if r == RB else GX + WG) * k, ((Y0 if r == RB else GY) + 2 * r) * k], outline=c, width=1)
    bx, by = antenna_base(); tx, ty = antenna_tip()
    d.line([bx * k, by * k, (bx - 14) * k, by * k], fill=(255, 59, 92, 160), width=1)
    d.arc([(bx - 8) * k, (by - 8) * k, (bx + 8) * k, (by + 8) * k], 180, 180 + ANT_ANG, fill=(255, 59, 92, 230), width=2)
    front, _ = leg_geometry()
    for a, b in front:
        d.line([a[0] * k, a[1] * k, a[0] * k, b[1] * k], fill=(142, 154, 173, 160), width=1)
    d.line([0, FLOOR * k, px, FLOOR * k], fill=(142, 154, 173, 160), width=1)
    ft = ImageFont.truetype('/usr/share/fonts/opentype/inter/Inter-Regular.otf', 15)
    labels = [((GX + 0.5) * k, (GY + HG + 0.6) * k, f'glass {WG:.1f} x {HG:.1f} = phi : 1', ccol),
              ((X0 + 0.5) * k, (Y0 - 3.2) * k, f'housing {WB:.1f} x {HB:.1f}; height = glass width', tcol),
              ((CX + cr + 0.6) * k, (CY - 1) * k, 'equilateral play, centroid on centre', (255, 79, 216, 255)),
              ((tx + 2) * k, (ty - 1) * k, f'antenna {ANT_ANG:.1f} deg (golden angle)', (255, 59, 92, 255)),
              ((CX + WB / 2 + 1) * k, (FLOOR - LEG / 2) * k, f'legs = housing / phi^2', (142, 154, 173, 255))]
    for x, y, t, c in labels:
        d.text((x, y), t, font=ft, fill=c)
    return im.convert('RGB')


def ratios_table():
    rows = [
        ('Glass height HG', f'{HG:.2f}', 'the one starting number'),
        ('Glass width', f'{WG:.2f}', 'HG x phi: a golden rectangle'),
        ('Bezel B', f'{B:.2f}', 'HG / phi^3'),
        ('Chin', f'{CHIN:.2f}', 'B x phi'),
        ('Housing', f'{WB:.2f} x {HB:.2f}', 'height = glass width exactly (HG + B phi^2 = HG phi); aspect 1.29'),
        ('Corner radii', f'{RG:.2f} / {RB:.2f}', 'glass B/phi^2, housing x phi'),
        ('Unit stroke U', f'{U:.3f}', 'B / phi^3; line weights U x phi^k'),
        ('Play height', f'{HP:.2f}', 'HG / phi; equilateral, 60 degree angles'),
        ('Play depth', f'{DP:.2f}', 'height x sqrt(3)/2'),
        ('Bars', f'7 x {BAR:.2f}, gap {BAR_PITCH - BAR:.2f}', 'gap = bar / phi^2'),
        ('Leg drop', f'{LEG:.2f}', 'housing / phi^2'),
        ('Leg splay', f'{math.degrees(math.atan((WB / 2 - WB / 2 * PHI / 2) / LEG)):.1f} deg', 'tops at W/2 x phi/2, feet under the housing edges'),
        ('Antenna', f'{ANT_LEN:.2f} at {ANT_ANG:.1f} deg', 'W / phi; 180 - golden angle 137.5; segments phi^2 : phi : 1'),
        ('Red light radius', f'{U:.2f}', 'U'),
        ('Title on the floor', f'{TITLE_W:.1f} x {TITLE_D:.1f}', 'W x phi by that / phi'),
    ]
    return '\n'.join(f'| {a} | {b} | {c} |' for a, b, c in rows)


def main():
    out = os.path.join(L.OUT, 'r8')
    os.makedirs(out, exist_ok=True)
    open(os.path.join(out, 'mark.svg'), 'w').write(L.svg(100, 100, mark()))
    open(os.path.join(out, 'mark-off.svg'), 'w').write(L.svg(100, 100, mark(lit=False, play=False)))
    L.render(L.svg(100, 100, L.tile(lambda: mark(shadow=False), scale=0.9)), 256, 256).save(os.path.join(out, 'icon-256.png'))
    overlay().save(os.path.join(out, 'construction.png'))
    xs, default = optical_advances()
    json.dump({'phi': PHI, 'glass': glass_rect(), 'housing': [X0, Y0, WB, HB, RB], 'unit': U, 'play': play_points(),
               'bars': play_bars(), 'legs_front_back': leg_geometry(), 'antenna': [antenna_base(), antenna_tip(), ANT_ANG],
               'floor_y': FLOOR, 'title_floor': P.TITLE,
               'wordmark_x_units_optical': [round(v, 1) for v in xs], 'wordmark_x_units_font_default': [round(v, 1) for v in default]},
              open(os.path.join(out, 'construction.json'), 'w'), indent=1)
    # self-checks: the identities the construction claims
    assert abs(HB - WG) < 1e-9
    assert abs(WG / HG - PHI) < 1e-9 and abs(RB / RG - PHI) < 1e-9
    tri = play_points()
    cx = sum(p[0] for p in tri) / 3
    cy = sum(p[1] for p in tri) / 3
    assert abs(cx - CX) < 1e-9 and abs(cy - CY) < 1e-9
    sides = [math.dist(tri[i], tri[(i + 1) % 3]) for i in range(3)]
    assert max(sides) - min(sides) < 1e-9, sides
    print('ok r8', round(WB, 2), round(HB, 2), round(LEG, 2), round(ANT_ANG, 2), [round(a - b, 1) for a, b in zip(xs, default)])
    return xs, default


if __name__ == '__main__':
    main()
