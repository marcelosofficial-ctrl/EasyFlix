"""Round 5: the owner scrapped the legs. The CRT sits on a cyberpunk stand: a hex pivot and a yoke under the
housing, a faceted spine with a cyan light slot, two tension struts and a chamfered plinth with a magenta underglow.
All hard polygons. The housing can tilt a few degrees on the pivot (the only movement); the stand never moves.
Writes ../logo/final-crt-stand/ (marks, icon set, stand.json). The projected title is in make_projection.py.
"""
import json, math, os
import make_logos as L
import make_crt as K

OUT = os.path.join(L.OUT, 'final-crt-stand')
BODY = dict(x=14, y=6, w=72, h=56)        # housing; underside at y=62
PIVOT = (50.0, 63.2)
FLOOR = 83.0
LIT = dict(slot='#35D3FF', under='#FF4FD8', slot_off='#1C2A34', under_off='#2A2230')


def hexagon(c, r, fill, extra=''):
    return L.poly([(c[0] + r * math.cos(math.radians(60 * i)), c[1] + r * math.sin(math.radians(60 * i))) for i in range(6)], fill, extra)


def stand_svg(lit=True):
    p = []
    # tension struts: from the plinth ends up to the yoke ends (drawn first, behind the spine)
    for a, b in (((25, 79.2), (33.5, 64.6)), ((75, 79.2), (66.5, 64.6))):
        ang = math.atan2(b[1] - a[1], b[0] - a[0]); nx, ny = -math.sin(ang) * 1.1, math.cos(ang) * 1.1
        p.append(L.poly([(a[0] + nx, a[1] + ny), (b[0] + nx, b[1] + ny), (b[0] - nx, b[1] - ny), (a[0] - nx, a[1] - ny)], 'url(#steel)'))
    # yoke: a flat bar under the housing with chamfered ends
    p.append(L.poly([(31, 62.6), (69, 62.6), (71, 64.4), (69, 66.2), (31, 66.2), (29, 64.4)], '#20242E'))
    p.append(L.poly([(32, 62.6), (68, 62.6), (68.6, 63.3), (31.4, 63.3)], '#9AA3B4'))
    # spine: a faceted column, wider at the foot, with a light slot down its face
    p.append(L.poly([(46.2, 66.2), (53.8, 66.2), (55.6, 78.4), (44.4, 78.4)], '#2A2F3B'))
    p.append(L.poly([(47.4, 66.2), (49.0, 66.2), (48.2, 78.4), (45.8, 78.4)], '#3A4050'))   # lit facet
    p.append(L.poly([(49.45, 67.6), (50.55, 67.6), (50.7, 76.8), (49.3, 76.8)], LIT['slot'] if lit else LIT['slot_off']))
    # plinth: a wide chamfered slab, steel top edge, magenta underglow strip
    p.append(L.poly([(19, 78.4), (81, 78.4), (84.5, 80.8), (82.5, 82.4), (17.5, 82.4), (15.5, 80.8)], '#20242E'))
    p.append(L.poly([(19.6, 78.4), (80.4, 78.4), (81.6, 79.2), (18.4, 79.2)], 'url(#steel)'))
    p.append(f'<rect x="24" y="82.4" width="52" height="0.7" fill="{LIT["under"] if lit else LIT["under_off"]}"/>')
    # hex pivot the housing turns on
    p.append(hexagon(PIVOT, 2.6, '#20242E', 'stroke="#9AA3B4" stroke-width="0.5"'))
    p.append(hexagon(PIVOT, 1.0, LIT['slot'] if lit else LIT['slot_off']))
    return ''.join(p)


def monitor_svg(play=True, lit=True, screen_fx='', tilt=0.0, bob=0.0):
    body, scr = K.crt(stand=False, led=lit, glow=lit, **BODY)
    sx, sy, sw, sh, _ = scr
    inner = K.prism_play(sx + sw * 0.24, sx + sw * 0.82, sy + sh * 0.1, sy + sh * 0.9, n=7, gap=0.24,
                         shifts=[0, 1.5, 0, -1.2, 2.2, 0, 0.6]) if play else ''
    inner += screen_fx
    screen = body + K.screen_clip(scr) + f'<g clip-path="url(#crtscr)">{inner}</g>' + K.T.sheen(scr)
    return f'<g transform="translate(0,{-bob:.2f}) rotate({tilt:.2f} {PIVOT[0]} {PIVOT[1]})">{screen}</g>', scr


def mark(play=True, lit=True, tilt=0.0, bob=0.0, shadow=True, screen_fx=''):
    mon, _ = monitor_svg(play, lit, screen_fx, tilt, bob)
    sh = f'<ellipse cx="50" cy="{FLOOR}" rx="36" ry="1.6" fill="#000" opacity="0.5"/>' if shadow else ''
    return sh + stand_svg(lit) + mon


def screen_rect():
    return K.crt(stand=False, **BODY)[1]


def main():
    os.makedirs(OUT, exist_ok=True)
    w = lambda n, s: open(os.path.join(OUT, n), 'w').write(s)
    w('mark.svg', L.svg(100, 100, mark()))
    w('mark-off.svg', L.svg(100, 100, mark(play=False, lit=False)))
    tile = L.svg(100, 100, L.tile(lambda: mark(shadow=False), scale=0.9))
    tile_small = open(os.path.join(L.OUT, 'final-crt', 'icon-tile-small.svg')).read()   # 16-24 px: no stand
    w('icon-tile.svg', tile)
    pngs = {}
    for s in [16, 20, 24, 32, 40, 48, 64, 128, 256, 512, 1024]:
        pngs[s] = L.render(tile_small if s <= 24 else tile, s, s)
        pngs[s].save(os.path.join(OUT, f'icon-{s}.png'))
    sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    pngs[256].save(os.path.join(OUT, 'EasyFlix-CRT-Stand.ico'), format='ICO', sizes=[(s, s) for s in sizes],
                   append_images=[pngs[s] for s in sizes if s != 256])
    json.dump({'space': '100x100 mark box, y down', 'body': BODY, 'pivot': PIVOT, 'floor_y': FLOOR,
               'screen': dict(zip(('x', 'y', 'w', 'h', 'r'), screen_rect())),
               'movement': 'only the housing moves: tilt about the pivot (at most 4 degrees) and a bob of at most 1.5 units; the stand never moves, and nothing moves while the title is projected',
               'lights': {'slot_and_pivot': LIT['slot'], 'underglow': LIT['under'], 'rule': 'on only while the screen is lit'},
               'small_icon': '16-24 px use logo/final-crt/icon-tile-small.svg'},
              open(os.path.join(OUT, 'stand.json'), 'w'), indent=1)
    print('ok stand')


if __name__ == '__main__':
    main()
