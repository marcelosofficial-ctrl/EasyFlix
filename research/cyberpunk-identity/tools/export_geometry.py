"""Exports the TV mark and play-ray geometry as JSON (100x100 mark space) for the WPF build."""
import json, os
import make_logos as L
import make_tv as T


def bars(x0, x1, yt, yb, n, gap, shifts):
    tri = [(x0, yt), (x0, yb), (x1, (yt + yb) / 2)]
    pitch = (yb - yt) / n
    out = []
    for i in range(n):
        top, bot = yt + pitch * i + pitch * gap / 2, yt + pitch * (i + 1) - pitch * gap / 2
        band = L.clip(L.clip(tri, 0, -1, top), 0, 1, -bot)
        out.append({'index': i, 'glitchShiftX': shifts[i], 'points': [[round(x, 3), round(y, 3)] for x, y in band]})
    return out


_, (sx, sy, sw, sh, sr) = T.tv(9, 30, 82, 58, 6.5)
doc = {
    'space': 'All numbers are in the 100x100 mark box (y down). Scale uniformly.',
    'colors': {k: v for k, v in T.C.items()},
    'tv': {
        'body': {'x': 9, 'y': 30, 'w': 82, 'h': 58, 'radius': round(58 * 0.09, 3),
                 'fill': 'linear steel_hi -> steel_mid (0.55) -> steel_lo, direction (0,0)->(0.35,1)'},
        'screen': {'x': sx, 'y': sy, 'w': sw, 'h': sh, 'radius': round(sr, 3), 'fill': 'glass',
                   'glow': 'radial violet 45% -> 0 at r=0.6', 'sheen': 'linear white 16% -> 0 at 45%, (0,0)->(1,1)'},
        'antennas': {'from': [50, 30], 'left_tip': [50 - 82 * 0.17, 30 - 58 * 0.34], 'right_tip': [50 + 82 * 0.13, 30 - 58 * 0.26],
                     'stroke': max(1.4, 58 * 0.045), 'color': '#C9D0DC', 'tip_dot': {'r': 58 * 0.055, 'color': 'cyan', 'on': 'left_tip'}},
    },
    'play_rays_in_screen': {
        'fringe': {'cyan_offset_x': -1.4, 'magenta_offset_x': 1.4, 'order': 'cyan, then magenta, then white on top'},
        'bars': bars(sx + sw * 0.26, sx + sw * 0.8, sy + sh * 0.12, sy + sh * 0.88, 7, 0.34, [0, 2, 0, -1.5, 3, 0, 0.5]),
    },
    'small_icon_16_24px': 'Use logo/final-tv/mark-small.svg (no antennas, five thick rays).',
}
out = os.path.join(L.OUT, 'final-tv', 'brand-geometry.json')
json.dump(doc, open(out, 'w'), indent=1)
assert len(doc['play_rays_in_screen']['bars']) == 7 and all(len(b['points']) >= 3 for b in doc['play_rays_in_screen']['bars'])
print('ok', out)
