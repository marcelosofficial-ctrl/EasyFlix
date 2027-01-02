"""Round 2 logo: 'Broadcast' kept, redrawn as a CRT monitor with a prism play button.

The play button is made of spectrum lines: each line starts white on the left (the light) and turns into one
colour of a cyberpunk spectrum on the right, so the logo 'turns light into many colours' from within, the way
the Netflix N is made of coloured lines. Writes ../logo/final-crt/.
"""
import os
from PIL import Image
import make_logos as L
import make_tv as T

OUT = os.path.join(L.OUT, 'final-crt')
# cyberpunk spectrum, top line to bottom line (prism order, cold to hot; no green)
SPECTRUM = ['#35D3FF', '#3D7BFF', '#7B6CFF', '#B14DFF', '#FF4FD8', '#FF2E88', '#FFB23E']
C = dict(T.C, spectrum=SPECTRUM)


def defs_spectrum(prefix='sp'):
    g = []
    for i, col in enumerate(SPECTRUM):
        g.append(f'<linearGradient id="{prefix}{i}" x1="0" x2="1"><stop offset="0" stop-color="#FFFFFF"/>'
                 f'<stop offset="0.2" stop-color="{col}"/><stop offset="1" stop-color="{col}"/></linearGradient>')
    return '<defs>' + ''.join(g) + '</defs>'


def prism_play(x0, x1, yt, yb, n=7, gap=0.3, shifts=None, fringe=1.2, prefix='sp'):
    """Play triangle cut into n lines; line i fades from white into SPECTRUM[i]. A thin cyan/magenta fringe
    on each line keeps the chromatic-aberration signature."""
    shifts = shifts or [0] * n
    tri = [(x0, yt), (x0, yb), (x1, (yt + yb) / 2)]
    pitch = (yb - yt) / n
    fr, body = [], []
    for i in range(n):
        top, bot = yt + pitch * i + pitch * gap / 2, yt + pitch * (i + 1) - pitch * gap / 2
        band = L.clip(L.clip(tri, 0, -1, top), 0, 1, -bot)
        if len(band) < 3:
            continue
        s = shifts[i]
        mv = lambda d: [(x + s + d, y) for x, y in band]
        if fringe:
            fr.append(L.poly(mv(-fringe), C['cyan'], 'opacity="0.9"'))
            fr.append(L.poly(mv(fringe), C['magenta'], 'opacity="0.9"'))
        body.append(L.poly(mv(0), f'url(#{prefix}{i % len(SPECTRUM)})'))
    return defs_spectrum(prefix) + ''.join(fr + body)


def crt(x=10, y=12, w=80, h=64, chin=11, led=True, stand=True, glow=True):
    """Front-view CRT monitor: steel housing, deep-set curved glass, a chin with a cyan power LED, a short neck
    and a base. Returns (svg, screen_rect)."""
    r = 5.5
    pad = 6.5
    sx, sy, sw, sh = x + pad, y + pad, w - 2 * pad, h - pad - chin
    sr = 7.0
    parts = [T.steel_defs(),
             '<defs><linearGradient id="bezelIn" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#5D6678"/>'
             '<stop offset="1" stop-color="#9AA3B4"/></linearGradient></defs>']
    if stand:
        nx = x + w / 2
        parts.append(f'<polygon points="{nx - 9:.2f},{y + h:.2f} {nx + 9:.2f},{y + h:.2f} {nx + 13:.2f},{y + h + 7:.2f} {nx - 13:.2f},{y + h + 7:.2f}" fill="#8C95A8"/>')
        parts.append(f'<rect x="{nx - 24:.2f}" y="{y + h + 7:.2f}" width="48" height="4.2" rx="1.2" fill="url(#steel)"/>')
    parts.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="url(#steel)"/>')
    # a recessed inner bezel gives the glass depth
    parts.append(f'<rect x="{sx - 2.2:.2f}" y="{sy - 2.2:.2f}" width="{sw + 4.4:.2f}" height="{sh + 4.4:.2f}" rx="{sr + 1.8:.2f}" fill="url(#bezelIn)"/>')
    parts.append(f'<rect x="{sx:.2f}" y="{sy:.2f}" width="{sw:.2f}" height="{sh:.2f}" rx="{sr:.2f}" fill="{C["glass"]}"/>')
    if glow:   # the glass glows only while the display is on
        parts.append(f'<rect x="{sx:.2f}" y="{sy:.2f}" width="{sw:.2f}" height="{sh:.2f}" rx="{sr:.2f}" fill="url(#glow)"/>')
    cy = y + h - chin / 2 + 0.6
    parts.append(f'<rect x="{x + 9:.2f}" y="{cy - 0.7:.2f}" width="14" height="1.4" rx="0.7" fill="#7A8396"/>')
    if led:
        parts.append(f'<circle cx="{x + w - 11:.2f}" cy="{cy:.2f}" r="1.9" fill="{C["cyan"]}"/>')
    return ''.join(parts), (sx, sy, sw, sh, sr)


def screen_clip(scr, cid='crtscr'):
    sx, sy, sw, sh, sr = scr
    return f'<defs><clipPath id="{cid}"><rect x="{sx:.2f}" y="{sy:.2f}" width="{sw:.2f}" height="{sh:.2f}" rx="{sr:.2f}"/></clipPath></defs>'


def mark_crt(n=7, play=True):
    body, scr = crt()
    sx, sy, sw, sh, _ = scr
    inner = prism_play(sx + sw * 0.24, sx + sw * 0.82, sy + sh * 0.1, sy + sh * 0.9, n=n, gap=0.24,
                       shifts=[0, 1.5, 0, -1.2, 2.2, 0, 0.6][:n] + [0] * max(0, n - 7)) if play else ''
    return body + screen_clip(scr) + f'<g clip-path="url(#crtscr)">{inner}</g>' + T.sheen(scr)


def mark_crt_small():
    """16-24 px: no stand, bigger screen, five thick lines, no fringes."""
    body, scr = crt(x=4, y=10, w=92, h=80, chin=9, led=True, stand=False)
    sx, sy, sw, sh, _ = scr
    inner = prism_play(sx + sw * 0.24, sx + sw * 0.82, sy + sh * 0.1, sy + sh * 0.9, n=5, gap=0.26, fringe=0,
                       prefix='sps')
    return body + screen_clip(scr, 'crts') + f'<g clip-path="url(#crts)">{inner}</g>'


def mark_breakout():
    """Key frame: the prism play bursts out through the glass."""
    body, scr = crt()
    sx, sy, sw, sh, _ = scr
    play = prism_play(sx + sw * 0.36, 99, 12, 80, n=9, gap=0.24, fringe=1.8, shifts=[0, 2, 0, -1, 3, 0, 0, 2, 0], prefix='spb')
    # glass shards around the exit point
    shards = ''.join(f'<polygon points="{p}" fill="#DCE7FF" opacity="0.55"/>' for p in [
        '86,14 92,9 90,18', '90,62 97,66 91,70', '14,22 9,16 17,17', '80,70 84,78 76,74', '94,34 99,30 98,40'])
    return body + T.sheen(scr) + play + shards


def save(name, s):
    open(os.path.join(OUT, name), 'w').write(s)


def main():
    os.makedirs(OUT, exist_ok=True)
    save('mark.svg', L.svg(100, 100, mark_crt()))
    save('mark-small.svg', L.svg(100, 100, mark_crt_small()))
    save('mark-off.svg', L.svg(100, 100, mark_crt(play=False)))
    save('mark-breakout.svg', L.svg(100, 100, mark_breakout()))
    wm, wmw, cap = L.wordmark(size=100, tittle='cyan-dot')
    save('wordmark.svg', L.svg(round(wmw + 4), 130, f'<g transform="translate(2,100)">{wm}</g>'))
    k = 2.3 * cap / 64
    mw = 100 * k
    save('lockup-horizontal.svg', L.svg(round(mw + 24 + wmw), round(mw),
         f'<g transform="scale({k:.4f})">{mark_crt()}</g><g transform="translate({mw + 18:.1f},{mw * 0.5 + cap / 2:.1f})">{wm}</g>'))
    s_w, s_mk = round(wmw + 40), 190
    save('lockup-stacked.svg', L.svg(s_w, round(s_mk + 50 + cap),
         f'<g transform="translate({(s_w - s_mk) / 2:.1f},0) scale({s_mk / 100})">{mark_crt()}</g>'
         f'<g transform="translate({(s_w - wmw) / 2:.1f},{s_mk + 34 + cap:.1f})">{wm}</g>'))
    tile = L.svg(100, 100, L.tile(mark_crt, scale=0.9))
    tile_small = L.svg(100, 100, L.tile(mark_crt_small, scale=1.0, r=9, line=False))
    save('icon-tile.svg', tile)
    save('icon-tile-small.svg', tile_small)
    pngs = {}
    for s in [16, 20, 24, 32, 40, 48, 64, 128, 256, 512, 1024]:
        pngs[s] = L.render(tile_small if s <= 24 else tile, s, s)
        pngs[s].save(os.path.join(OUT, f'icon-{s}.png'))
    sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    pngs[256].save(os.path.join(OUT, 'EasyFlix-CRT.ico'), format='ICO', sizes=[(s, s) for s in sizes],
                   append_images=[pngs[s] for s in sizes if s != 256])
    L.hero(mark_crt, 'cyan-dot', vis=(0.1, 0.9), gap=56, mark_px=280).save(os.path.join(OUT, 'hero-dark.png'))
    sheet = L.size_sheet(mark_crt, 'crt')
    x = 24
    for s in [16, 20, 24, 32, 48, 64, 128, 256]:
        for y0 in (0, sheet.size[1] // 2):
            bg = (32, 32, 32) if y0 == 0 else (243, 243, 243)
            sheet.paste(Image.new('RGB', (s, s), bg), (x, y0 + 24 + 256 - s))
            sheet.paste(pngs[s], (x, y0 + 24 + 256 - s), pngs[s])
        x += s + 24
    sheet.save(os.path.join(OUT, 'size-sheet.png'))
    for n in ['lockup-horizontal', 'lockup-stacked', 'mark-breakout', 'mark-off']:
        src = open(os.path.join(OUT, n + '.svg')).read()
        im = L.render(src)
        sc = 1200 / im.size[0]
        im = L.render(src, round(im.size[0] * sc), round(im.size[1] * sc))
        Image.alpha_composite(Image.new('RGBA', im.size, L.C['bg']), im).convert('RGB').save(os.path.join(OUT, n + '.png'))
    assert len(SPECTRUM) == 7 and os.path.getsize(os.path.join(OUT, 'EasyFlix-CRT.ico')) > 10000
    print('ok', sorted(os.listdir(OUT)))


if __name__ == '__main__':
    main()
