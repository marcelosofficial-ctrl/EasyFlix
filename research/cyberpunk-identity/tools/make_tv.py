"""Pass 1b: retro-TV + chromatic play-ray logo directions (owner's brief, 2027-01-01 23:13 UTC).

T1 Glitch Trail  : Pass 1's Light Trail with heavy RGB split and glitch lines (the owner liked it).
T2 Broadcast     : a retro CRT TV whose screen shows a play button made of glitched scan-line rays.
T3 Beam          : a small CRT TV firing a play button made of parallel chromatic rays out of its screen.
Writes ../logo/T*/ with the same file set as make_logos.py.
"""
import os
import make_logos as L

C = dict(L.C, magenta='#FF4FD8', steel_hi='#F2F5FB', steel_mid='#B9C1D0', steel_lo='#6F788B', glass='#07080E')
X0, X1, YT, YB = L.X0, L.X1, L.YT, L.YB


def tri_extent(y, x0, x1, yt, yb):
    """Right edge of a play triangle (x0..x1, yt..yb) at height y."""
    mid, half = (yt + yb) / 2, (yb - yt) / 2
    return x0 + (x1 - x0) * (1 - abs(y - mid) / half)


def ray_play(x0, x1, yt, yb, n=9, gap=0.34, split=1.6, shifts=None, trail=0.0, W=None):
    """A play triangle cut into n horizontal scan-line rays. Each ray keeps the triangle's slanted end,
    so the silhouette still reads as play; each gets a cyan (left) and magenta (right) fringe.
    shifts: per-ray horizontal glitch offsets. trail: length of the fading trail lines to the left."""
    W = W or C['white']
    shifts = shifts or [0] * n
    tri = [(x0, yt), (x0, yb), (x1, (yt + yb) / 2)]
    pitch = (yb - yt) / n
    cs, ms, ws, tr = [], [], [], []
    for i in range(n):
        top, bot = yt + pitch * i + pitch * gap / 2, yt + pitch * (i + 1) - pitch * gap / 2
        band = L.clip(L.clip(tri, 0, -1, top), 0, 1, -bot)
        if len(band) < 3:
            continue
        sh = shifts[i]
        mv = lambda d: [(x + sh + d, y) for x, y in band]
        cs.append(L.poly(mv(-split), C['cyan']))
        ms.append(L.poly(mv(split), C['magenta']))
        ws.append(L.poly(mv(0), W))
        if trail:
            ln = trail * (0.45 + 0.55 * ((i * 5) % 9) / 8)       # ragged, deterministic lengths
            th = (bot - top) * 0.42
            tr.append(f'<rect x="{x0 + sh - ln:.2f}" y="{(top + bot) / 2 - th / 2:.2f}" width="{ln:.2f}" height="{th:.2f}" fill="url(#trail)"/>')
    d = (f'<defs><linearGradient id="trail" x1="0" x2="1"><stop offset="0" stop-color="{C["violet"]}" stop-opacity="0"/>'
         f'<stop offset="1" stop-color="{C["cyan"]}" stop-opacity="0.9"/></linearGradient></defs>') if trail else ''
    return d + ''.join(tr + cs + ms + ws)


def steel_defs():
    return (f'<defs><linearGradient id="steel" x1="0" y1="0" x2="0.35" y2="1">'
            f'<stop offset="0" stop-color="{C["steel_hi"]}"/><stop offset="0.55" stop-color="{C["steel_mid"]}"/>'
            f'<stop offset="1" stop-color="{C["steel_lo"]}"/></linearGradient>'
            f'<linearGradient id="glassHi" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFFFFF" stop-opacity="0.16"/>'
            f'<stop offset="0.45" stop-color="#FFFFFF" stop-opacity="0"/></linearGradient>'
            f'<radialGradient id="glow" cx="0.5" cy="0.5" r="0.6"><stop offset="0" stop-color="{C["violet"]}" stop-opacity="0.45"/>'
            f'<stop offset="1" stop-color="{C["violet"]}" stop-opacity="0"/></radialGradient></defs>')


def tv(x, y, w, h, pad, antennas=True, dark=False):
    """Minimal front-view CRT: one body, one glass screen, thin antennas with a single cyan tip.
    Light = molten steel; dark = graphite with a lit rim. Returns (svg, screen_rect)."""
    r = h * 0.09
    sx, sy, sw, sh = x + pad, y + pad, w - pad * 2, h - pad * 2
    sr = sh * 0.13
    fill = 'url(#graph)' if dark else 'url(#steel)'
    parts = [steel_defs(), f'<defs><linearGradient id="graph" x1="0" y1="0" x2="0.3" y2="1"><stop offset="0" stop-color="#3A4050"/>'
             f'<stop offset="1" stop-color="#171A22"/></linearGradient></defs>']
    if antennas:
        ax = x + w * 0.5
        sw_ = max(1.4, h * 0.045)
        col = '#C9D0DC' if not dark else '#8E9AAD'
        parts.append(f'<g stroke="{col}" stroke-width="{sw_:.2f}">'
                     f'<line x1="{ax:.2f}" y1="{y:.2f}" x2="{ax - w * 0.17:.2f}" y2="{y - h * 0.34:.2f}"/>'
                     f'<line x1="{ax:.2f}" y1="{y:.2f}" x2="{ax + w * 0.13:.2f}" y2="{y - h * 0.26:.2f}"/></g>'
                     f'<circle cx="{ax - w * 0.17:.2f}" cy="{y - h * 0.34:.2f}" r="{h * 0.055:.2f}" fill="{C["cyan"]}"/>')
    parts.append(f'<rect x="{x:.2f}" y="{y:.2f}" width="{w:.2f}" height="{h:.2f}" rx="{r:.2f}" fill="{fill}"/>')
    if dark:
        parts.append(f'<rect x="{x + 0.5:.2f}" y="{y + 0.5:.2f}" width="{w - 1:.2f}" height="{h - 1:.2f}" rx="{r:.2f}" fill="none" stroke="#C9D0DC" stroke-opacity="0.55" stroke-width="1"/>')
    parts.append(f'<rect x="{sx:.2f}" y="{sy:.2f}" width="{sw:.2f}" height="{sh:.2f}" rx="{sr:.2f}" fill="{C["glass"]}"/>')
    parts.append(f'<rect x="{sx:.2f}" y="{sy:.2f}" width="{sw:.2f}" height="{sh:.2f}" rx="{sr:.2f}" fill="url(#glow)"/>')
    return ''.join(parts), (sx, sy, sw, sh, sr)


def sheen(rect):
    sx, sy, sw, sh, sr = rect
    return f'<rect x="{sx:.2f}" y="{sy:.2f}" width="{sw:.2f}" height="{sh:.2f}" rx="{sr:.2f}" fill="url(#glassHi)"/>'


# ---------- the three directions (100x100 box) ----------
def mark_glitch_trail(W=C['white']):
    return ray_play(X0 + 14, X1 + 10, 20, 80, n=9, split=2.4, shifts=[0, 0, 3, 0, -2, 5, 0, 1, 0], trail=30, W=W)


def mark_broadcast(W=C['white']):
    body, scr = tv(9, 30, 82, 58, 6.5)
    sx, sy, sw, sh, sr = scr
    rays = ray_play(sx + sw * 0.26, sx + sw * 0.8, sy + sh * 0.12, sy + sh * 0.88, n=7, split=1.4,
                    shifts=[0, 2, 0, -1.5, 3, 0, 0.5], W=W)
    clip = f'<clipPath id="scr"><rect x="{sx:.2f}" y="{sy:.2f}" width="{sw:.2f}" height="{sh:.2f}" rx="{sr:.2f}"/></clipPath>'
    return body + f'<defs>{clip}</defs><g clip-path="url(#scr)">{rays}</g>' + sheen(scr)


def mark_beam(W=C['white']):
    """Breakout: the play button is bigger than the screen and bursts through the bezel toward the viewer."""
    body, scr = tv(6, 34, 70, 52, 5.5)
    sx, sy, sw, sh, sr = scr
    rays = ray_play(sx + sw * 0.22, 98, 26, 94, n=9, split=2.0, shifts=[0, 2, 0, -1, 3, 0, 0, 2, 0], W=W)
    # a dark keyline under the rays so white reads where they cross the steel bezel
    key = ray_play(sx + sw * 0.22, 98, 26, 94, n=9, split=0, shifts=[0, 2, 0, -1, 3, 0, 0, 2, 0], W=C['glass'])
    key = key.replace('<polygon', '<polygon stroke="#05060A" stroke-width="3.2" stroke-linejoin="miter"')
    return body + sheen(scr) + key + rays


CONCEPTS = [
    ('T1-glitch-trail', 'Glitch Trail', mark_glitch_trail,
     'Pass 1\'s Light Trail pushed hard: a play button made of seven scan-line rays, each with a cyan and magenta split, some knocked sideways like a bad signal.'),
    ('T2-broadcast', 'Broadcast', mark_broadcast,
     'A retro TV in molten steel. Its glass screen shows the play button as glitched chromatic scan lines.'),
    ('T3-breakout', 'Breakout', mark_beam,
     'The same TV, but the play button is too big for the screen: its chromatic rays burst through the glass and over the steel bezel toward you. This is the intro\'s first frame, frozen.'),
]


def main():
    tt = 'cyan-dot'
    for slug, title, fn, _ in CONCEPTS:
        d = os.path.join(L.OUT, slug)
        os.makedirs(d, exist_ok=True)
        open(os.path.join(d, 'mark.svg'), 'w').write(L.svg(100, 100, fn()))
        open(os.path.join(d, 'icon-tile.svg'), 'w').write(L.svg(100, 100, L.tile(fn, scale=0.86)))
        L.render(L.svg(100, 100, L.tile(fn, scale=0.86)), 256, 256).save(os.path.join(d, 'icon-256.png'))
        L.render(L.svg(100, 100, L.tile(fn, scale=0.86)), 1024, 1024).save(os.path.join(d, 'icon-1024.png'))
        L.hero(fn, tt, vis=(0.08, 0.97) if slug != 'T1-glitch-trail' else (0.15, 0.93), gap=52).save(os.path.join(d, 'hero.png'))
        L.size_sheet(lambda f=fn: f(), slug).save(os.path.join(d, 'size-sheet.png'))
        print('ok', slug)


if __name__ == '__main__':
    main()
