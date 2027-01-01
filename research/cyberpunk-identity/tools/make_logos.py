"""Pass 1 logo explorations for EasyFlix.

Writes SVG masters and PNG renders for each concept into ../logo/.
Run: python3 make_logos.py   (needs cairosvg, fonttools, Pillow; Geist.ttf in ../fonts)
"""
import io, math, os
import cairosvg
from PIL import Image, ImageFilter, ImageDraw, ImageFont, ImageChops
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.boundsPen import BoundsPen

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'logo')
FONT = os.path.join(HERE, '..', 'fonts', 'Geist.ttf')

C = dict(bg='#05060A', tile_hi='#10111C', tile_lo='#07080D', violet='#7B6CFF',
         violet_deep='#4B3FD6', cyan='#35D3FF', white='#F8FAFF', muted='#8E9AAD')

# ---------- geometry helpers ----------
X0, X1, YT, YB = 31.0, 83.0, 20.0, 80.0   # play triangle in a 100x100 box
TRI = [(X0, YT), (X0, YB), (X1, 50.0)]


def clip(poly, a, b, c):
    """Keep the part of poly where a*x + b*y + c <= 0 (Sutherland-Hodgman)."""
    out = []
    n = len(poly)
    for i in range(n):
        p, q = poly[i], poly[(i + 1) % n]
        fp, fq = a * p[0] + b * p[1] + c, a * q[0] + b * q[1] + c
        if fp <= 0:
            out.append(p)
        if (fp <= 0) != (fq <= 0):
            t = fp / (fp - fq)
            out.append((p[0] + t * (q[0] - p[0]), p[1] + t * (q[1] - p[1])))
    return out


def pts(poly):
    return ' '.join(f'{x:.2f},{y:.2f}' for x, y in poly)


def poly(p, fill, extra=''):
    return f'<polygon points="{pts(p)}" fill="{fill}" {extra}/>' if len(p) >= 3 else ''


def band(poly_in, k, s_lo, s_hi):
    """Part of poly between two slanted lines s = x - k*(y-50) in [s_lo, s_hi]."""
    p = clip(poly_in, 1, -k, 50 * k - s_hi)          # s <= s_hi
    return clip(p, -1, k, -50 * k + s_lo)           # s >= s_lo


# ---------- the marks (100x100 box, white on dark) ----------
def mark_seam(W=C['white']):
    k, s0, w = math.tan(math.radians(14)), 57.0, 3.0
    return ''.join([
        poly(band(TRI, k, -999, s0), W),
        poly(band(TRI, k, s0, s0 + w), C['cyan']),
        poly(band(TRI, k, s0 + w, s0 + 2 * w), C['violet']),
        poly(band(TRI, k, s0 + 2 * w, 999), W)])


def mark_stack(W=C['white']):
    spine = X0 + 12
    parts = [clip(TRI, 0, 1, -36),                            # y <= 36
             clip(clip(TRI, 0, -1, 44), 0, 1, -56),           # 44..56
             clip(TRI, 0, -1, 64),                            # y >= 64
             clip(TRI, 1, 0, -spine)]                         # spine x <= X0+12
    return ''.join(poly(p, W) for p in parts)


def mark_blink(W=C['white']):
    return poly(TRI, W) + f'<circle cx="{X0 + 19:.1f}" cy="43.5" r="5.2" fill="{C["cyan"]}"/>'


def chamfered(cut=8.5, tip=0.0):
    p = clip(TRI, -1, -1, X0 + YT + cut)            # cut top-left corner: x + y >= X0+YT+cut
    p = clip(p, -1, 1, X0 - YB + cut)               # cut bottom-left: x - y >= X0-YB+cut
    if tip:
        p = clip(p, 1, 0, -(X1 - tip))              # optional blunt tip
    return p


def mark_chamfer(W=C['white']):
    p = chamfered()
    # the top-left chamfer face catches light: a thin cyan facet along that cut
    face = clip(clip(TRI, 1, 1, -(X0 + YT + 8.5 + 4.0)), -1, -1, X0 + YT + 8.5)
    return poly(p, W) + poly(face, C['cyan'])


def mark_trail(W=C['white']):
    t = [(X0 + 14, 30), (X0 + 14, 70), (X1 + 2, 50)]
    return (f'<defs><linearGradient id="tr" x1="0" x2="1"><stop offset="0" stop-color="{C["violet"]}" stop-opacity="0"/>'
            f'<stop offset="0.75" stop-color="{C["violet"]}"/><stop offset="1" stop-color="{W}"/></linearGradient></defs>'
            f'<rect x="6" y="47.6" width="{X0 + 15 - 6}" height="4.8" fill="url(#tr)"/>'
            f'<rect x="20" y="60" width="{X0 - 6}" height="2.2" fill="{C["cyan"]}" opacity="0.55"/>' + poly(t, W))


def mark_blade(W=C['white']):
    """Hybrid refinement: chamfered play (neomilitary) + one thin spectral seam (the prism)."""
    k, s0, w = math.tan(math.radians(14)), 57.0, 3.4
    p = chamfered()
    return ''.join([
        poly(band(p, k, -999, s0), W),
        poly(band(p, k, s0, s0 + w), C['cyan']),
        poly(band(p, k, s0 + w, s0 + 2 * w), C['violet']),
        poly(band(p, k, s0 + 2 * w, 999), W)])


def mark_emono(W=C['white'], tri=C['cyan'], arm=13.0, spine=15.0, c=3.5, h=12.5):
    """Machined E. Every cut uses the play arrow's own 30-degree angle."""
    t30 = math.tan(math.radians(30))
    L, R, T, B = 22.0, 78.0, 20.0, 80.0
    sp = L + spine                                 # inner edge of the spine
    cut = arm * t30                                # arm ends cut back at the play angle
    outer = [(L + c, T), (R, T), (R - cut, T + arm), (sp, T + arm), (sp, B - arm),
             (R - cut, B - arm), (R, B), (L + c, B), (L, B - c), (L, T + c)]
    tx0 = sp + (R - sp - h / t30) * 0.42           # play arrow, optically centred in the opening
    t = [(tx0, 50 - h), (tx0, 50 + h), (tx0 + h / t30, 50)]
    return poly(outer, W) + poly(t, tri)


def mark_emono_v(W=C['white']):
    """G variant: white arrow, violet body. For single-colour print and the intro's end frame."""
    return mark_emono(W=C['violet'], tri=W)


CONCEPTS = [
    ('A-prism-seam', 'Prism Seam', mark_seam,
     'A plain play triangle split by one slanted light seam: cyan then violet, like white light through a prism. The silhouette stays a clean triangle, so 16 px still reads.'),
    ('B-e-stack', 'E-Stack', mark_stack,
     'Three bars on one spine: an E, a stack of films on a shelf, and a play arrow in one silhouette. Most literal "library" idea.'),
    ('C-blink', 'Blink', mark_blink,
     'The play arrow gets one cyan eye, so it reads as a small creature facing forward. The cutest option; the eye can blink once in the intro.'),
    ('D-chamfer', 'Chamfer', mark_chamfer,
     'A play arrow with machined, cut corners (2077\'s sleek "neomilitarism", not its rounded "kitsch"). One cut face catches cyan light.'),
    ('E-trail', 'Light Trail', mark_trail,
     'A play arrow dragging a violet light trail, after Akira\'s tail lights and Tron\'s light line. Best for motion, weakest as a still icon.'),
    ('F-blade', 'Prism Blade (hybrid)', mark_blade,
     'The two strongest ideas joined: Chamfer\'s machined silhouette plus Prism Seam\'s thin spectral cut. Sleek, ownable, and the seam is where the intro\'s colour split lives.'),
    ('G-e-monogram', 'E Monogram', mark_emono,
     'A letter, not a triangle: a machined E whose middle arm is a cyan play arrow. Closest to how Netflix owns an N; the most "brand" and least "media player".'),
]

# ---------- wordmark from Geist outlines ----------
_font_cache = {}


def geist(weight):
    if weight not in _font_cache:
        f = TTFont(FONT)
        _font_cache[weight] = instantiateVariableFont(f, {'wght': weight})
    return _font_cache[weight]


def wordmark(text='EasyFlix', weight=620, size=100.0, tracking=-0.018, tittle='cyan-dot'):
    """Returns (svg_paths, width, cap_height) with baseline at y=0, y down."""
    f = geist(weight)
    gs, cmap, hmtx = f.getGlyphSet(), f.getBestCmap(), f['hmtx']
    upm = f['head'].unitsPerEm
    sc = size / upm
    cap = f['OS/2'].sCapHeight * sc
    x, parts = 0.0, []
    for ch in text:
        gname = cmap[ord(ch)]
        if ch == 'i' and tittle and 0x131 in cmap:
            gname = cmap[0x131]                               # dotless i; we draw our own tittle
        pen = SVGPathPen(gs)
        gs[gname].draw(TransformPen(pen, (sc, 0, 0, -sc, x, 0)))
        parts.append(f'<path d="{pen.getCommands()}" fill="{C["white"]}"/>')
        if ch == 'i' and tittle:
            bp = BoundsPen(gs)
            gs[gname].draw(bp)
            xmin, _, xmax, ymax = bp.bounds
            cx = x + (xmin + xmax) / 2 * sc
            stem = (xmax - xmin) * sc
            ty = -(ymax * sc) - stem * 0.55 - stem / 2
            if tittle == 'cyan-dot':
                parts.append(f'<circle cx="{cx:.2f}" cy="{ty:.2f}" r="{stem * 0.62:.2f}" fill="{C["cyan"]}"/>')
            elif tittle == 'cyan-square':
                s = stem * 1.05
                parts.append(f'<rect x="{cx - s / 2:.2f}" y="{ty - s / 2:.2f}" width="{s:.2f}" height="{s:.2f}" fill="{C["cyan"]}"/>')
        x += hmtx[gname][0] * sc + tracking * size
    return ''.join(parts), x - tracking * size, cap


# ---------- compositions ----------
def tile(mark_fn, scale=0.8, r=7.5, line=True):
    inner = mark_fn()
    off = 50 * (1 - scale)
    return (f'<defs><linearGradient id="tg" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{C["tile_hi"]}"/>'
            f'<stop offset="1" stop-color="{C["tile_lo"]}"/></linearGradient></defs>'
            f'<rect x="0" y="0" width="100" height="100" rx="{r}" fill="url(#tg)"/>'
            f'<linearGradient id="tl" x1="0" x2="1"><stop offset="0" stop-color="{C["violet"]}" stop-opacity="0"/><stop offset="0.5" stop-color="{C["violet"]}"/><stop offset="1" stop-color="{C["violet"]}" stop-opacity="0"/></linearGradient>'
            + (f'<rect x="{r}" y="0" width="{100 - 2 * r}" height="1.4" fill="url(#tl)"/>' if line else '') +
            f'<g transform="translate({off:.2f},{off:.2f}) scale({scale})">{inner}</g>')


def svg(w, h, body, bg=None, vb=None):
    vb = vb or f'0 0 {w} {h}'
    b = f'<rect width="100%" height="100%" fill="{bg}"/>' if bg else ''
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="{vb}">{b}{body}</svg>'


def render(s, w=None, h=None):
    png = cairosvg.svg2png(bytestring=s.encode(), output_width=w, output_height=h)
    return Image.open(io.BytesIO(png)).convert('RGBA')


def glow(img, color, radius, strength):
    a = img.split()[3].filter(ImageFilter.GaussianBlur(radius))
    layer = Image.new('RGBA', img.size, color)
    layer.putalpha(a.point(lambda v: int(min(255, v * strength))))
    return layer


def hero(mark_fn, tittle, vis=None, gap=36, mark_px=250):
    W, H = 1600, 900
    wm, wmw, cap = wordmark(size=112, tittle=tittle)
    v0, v1 = vis or (0.29, 0.84)                 # mark's visible left/right as a share of its box
    total = mark_px * (v1 - v0) + gap + wmw
    mx = (W - total) / 2 - mark_px * v0
    my = H / 2 - mark_px / 2 - 40
    tx = mx + mark_px * v1 + gap
    ty = H / 2 - 40 + cap / 2
    tag_y = H / 2 + 150
    body = (f'<g transform="translate({mx:.1f},{my:.1f}) scale({mark_px / 100})">{mark_fn()}</g>'
            f'<g transform="translate({tx:.1f},{ty:.1f})">{wm}</g>')
    fg = render(svg(W, H, body))
    base = Image.new('RGBA', (W, H), C['bg'])
    # soft violet room light behind the mark, as if the mark is the only light source
    base = Image.alpha_composite(base, glow(fg, C['violet'], 60, 0.55))
    base = Image.alpha_composite(base, glow(fg, C['violet'], 16, 0.35))
    base = Image.alpha_composite(base, fg)
    d = ImageDraw.Draw(base)
    try:
        ft = ImageFont.truetype('/usr/share/fonts/opentype/inter/Inter-Regular.otf', 30)
        tag = 'Your library, local first.'
        tw = d.textlength(tag, font=ft)
        d.text(((W - tw) / 2, tag_y), tag, font=ft, fill=C['muted'])
    except OSError:
        pass
    return base.convert('RGB')


def size_sheet(mark_fn, name):
    sizes = [16, 20, 24, 32, 48, 64, 128, 256]
    pad, lab = 24, 26
    W = sum(sizes) + pad * (len(sizes) + 1)
    H = (256 + pad * 2 + lab) * 2
    sheet = Image.new('RGB', (W, H), '#202020')
    d = ImageDraw.Draw(sheet)
    d.rectangle([0, H // 2, W, H], fill='#F3F3F3')
    ft = ImageFont.truetype('/usr/share/fonts/opentype/inter/Inter-Regular.otf', 15)
    ts = svg(100, 100, tile(mark_fn))
    for row, (y0, col) in enumerate([(0, '#BBBBBB'), (H // 2, '#555555')]):
        x = pad
        for s in sizes:
            im = render(ts, s, s)
            sheet.paste(im, (x, y0 + pad + (256 - s)), im)
            d.text((x, y0 + pad + 256 + 6), f'{s}', font=ft, fill=col)
            x += s + pad
    d.text((pad, H // 2 - 22), 'Windows dark  (#202020)', font=ft, fill='#777777')
    d.text((pad, H - 22), 'Windows light  (#F3F3F3)', font=ft, fill='#888888')
    return sheet


def main():
    os.makedirs(OUT, exist_ok=True)
    tittles = {'C-blink': 'cyan-dot', 'D-chamfer': 'cyan-square', 'F-blade': 'cyan-square'}
    for slug, title, fn, _ in CONCEPTS:
        d = os.path.join(OUT, slug)
        os.makedirs(d, exist_ok=True)
        tt = tittles.get(slug, 'cyan-dot')
        open(os.path.join(d, 'mark.svg'), 'w').write(svg(100, 100, fn()))
        open(os.path.join(d, 'mark-mono.svg'), 'w').write(svg(100, 100, fn().replace(C['cyan'], C['white']).replace(C['violet'], C['white'])))
        open(os.path.join(d, 'icon-tile.svg'), 'w').write(svg(100, 100, tile(fn)))
        wm, wmw, cap = wordmark(size=100, tittle=tt)
        open(os.path.join(d, 'wordmark.svg'), 'w').write(svg(round(wmw + 4), 130, f'<g transform="translate(2,{100})">{wm}</g>'))
        render(svg(100, 100, tile(fn)), 256, 256).save(os.path.join(d, 'icon-256.png'))
        render(svg(100, 100, tile(fn)), 1024, 1024).save(os.path.join(d, 'icon-1024.png'))
        hero(fn, tt).save(os.path.join(d, 'hero.png'))
        size_sheet(fn, slug).save(os.path.join(d, 'size-sheet.png'))
        print('ok', slug)


if __name__ == '__main__':
    main()
