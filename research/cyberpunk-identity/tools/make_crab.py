"""Round 4: the owner found the round-3 legs too cartoony and sloppy. The CRT now stands on two short, pointed
crab legs, one at each bottom corner: an armoured arm rises out from the corner to a high knee with a barb, then a
blade drops to a sharp tip. Same two-bone IK and the same pose names as round 3, so the builds only swap numbers.
Writes ../logo/final-crt-crab/ (marks, poses, icon set, pose sheet, rig.json, light textures).
Exposes BODY, FLOOR, pose_points and legs_svg with the same meaning as make_legs, so make_storyboard4 reuses v3.
"""
import json, math, os, shutil
from PIL import Image, ImageDraw, ImageFont
import make_logos as L
import make_crt as K

OUT = os.path.join(L.OUT, 'final-crt-crab')

BODY = dict(x=14, y=16, w=72, h=58)       # housing; underside at y=74
HIPS = [(19.0, 72.0), (81.0, 72.0)]      # at the two bottom corners
THIGH, SHIN = 12.0, 20.0
FEET = [(4.0, 90.0), (96.0, 90.0)]       # the two tips, wide of the body
FLOOR = 90.5
DROP = 8.0                               # crouch 1 lowers the body this much
LIT = dict(joint='#35D3FF', edge='#FF4FD8', joint_off='#1C2A34', edge_off='#2A2230')


def ik(hip, foot, side):
    """Two-bone IK. side -1 = left leg, +1 = right leg. The knee always folds outward and up, crab style."""
    dx, dy = foot[0] - hip[0], foot[1] - hip[1]
    d = min(math.hypot(dx, dy), THIGH + SHIN - 1e-3)
    c = (THIGH ** 2 + d * d - SHIN ** 2) / (2 * THIGH * d)
    ang = math.atan2(dy, dx) - side * math.acos(max(-1.0, min(1.0, c)))
    return hip[0] + THIGH * math.cos(ang), hip[1] + THIGH * math.sin(ang)


def pose_points(crouch=0.0, lift=0.0, tilt=0.0, squash=0.0, feet_lift=0.0, spread=0.0):
    cx, cy = BODY['x'] + BODY['w'] / 2, BODY['y'] + BODY['h'] / 2
    dy = crouch * DROP - lift
    th = math.radians(tilt)

    def body_pt(p):
        x, y = (p[0] - cx) * (1 + 0.06 * squash), (p[1] - cy) * (1 - 0.12 * squash)
        return cx + x * math.cos(th) - y * math.sin(th), cy + x * math.sin(th) + y * math.cos(th) + dy
    hips = [body_pt(h) for h in HIPS]
    up = lift * 0.75 + feet_lift
    feet = [(FEET[0][0] - spread, FEET[0][1] - up), (FEET[1][0] + spread, FEET[1][1] - up)]
    knees = [ik(hips[0], feet[0], -1), ik(hips[1], feet[1], 1)]
    return dict(cx=cx, cy=cy, dy=dy, tilt=tilt, squash=squash, hips=hips, knees=knees, feet=feet)


def taper(a, b, w0, w1, fill, extra=''):
    ang = math.atan2(b[1] - a[1], b[0] - a[0])
    nx, ny = -math.sin(ang), math.cos(ang)
    return L.poly([(a[0] + nx * w0, a[1] + ny * w0), (b[0] + nx * w1, b[1] + ny * w1),
                   (b[0] - nx * w1, b[1] - ny * w1), (a[0] - nx * w0, a[1] - ny * w0)], fill, extra)


def hexagon(c, r, fill, extra=''):
    return L.poly([(c[0] + r * math.cos(math.radians(30 + 60 * i)), c[1] + r * math.sin(math.radians(30 + 60 * i)))
                   for i in range(6)], fill, extra)


def legs_svg(P, lit=True):
    out = []
    for hip, knee, foot, side in zip(P['hips'], P['knees'], P['feet'], (-1, 1)):
        u = ((knee[0] - hip[0]) / THIGH, (knee[1] - hip[1]) / THIGH)
        barb = (knee[0] + u[0] * 4.2, knee[1] + u[1] * 4.2 - 1.6)          # spur past the knee, tilted up
        out.append(L.poly([knee, (knee[0] + u[0] * 1.5, knee[1] + u[1] * 1.5 - 1.8), barb], '#8C95A8'))
        out.append(taper(hip, knee, 3.2, 2.2, '#2A2F3B'))                   # arm: armoured, tapers to the knee
        out.append(taper(hip, knee, 1.5, 0.6, 'url(#steel)'))               # steel spine along the arm
        out.append(taper(knee, foot, 2.6, 0.0, 'url(#steel)'))              # blade to a sharp tip
        out.append(taper((knee[0] * 0.8 + foot[0] * 0.2, knee[1] * 0.8 + foot[1] * 0.2), foot, 0.45, 0.0,
                         LIT['edge'] if lit else LIT['edge_off']))          # light edge down the blade
        # mount plate on the housing corner, then the two joints
        mx = hip[0] - side * 0.5
        out.append(L.poly([(mx - 4, hip[1] - 3), (mx + 4, hip[1] - 3), (mx + 3, hip[1] + 2.6), (mx - 3, hip[1] + 2.6)], '#20242E'))
        for j, r in ((hip, 2.3), (knee, 1.9)):
            out.append(hexagon(j, r, '#20242E', 'stroke="#9AA3B4" stroke-width="0.45"'))
            out.append(hexagon(j, r * 0.42, LIT['joint'] if lit else LIT['joint_off']))
    return ''.join(out)


def mark(crouch=0.0, lift=0.0, tilt=0.0, squash=0.0, feet_lift=0.0, spread=0.0, play=True, lit=True, shadow=True):
    P = pose_points(crouch, lift, tilt, squash, feet_lift, spread)
    body, scr = K.crt(stand=False, led=lit, glow=lit, **BODY)
    sx, sy, sw, sh, _ = scr
    inner = K.prism_play(sx + sw * 0.24, sx + sw * 0.82, sy + sh * 0.1, sy + sh * 0.9, n=7, gap=0.24,
                         shifts=[0, 1.5, 0, -1.2, 2.2, 0, 0.6]) if play else ''
    screen = body + K.screen_clip(scr) + f'<g clip-path="url(#crtscr)">{inner}</g>' + K.T.sheen(scr)
    sq = P['squash']
    tr = (f'translate({P["cx"]:.2f},{P["cy"] + P["dy"]:.2f}) rotate({P["tilt"]:.2f}) '
          f'scale({1 + 0.06 * sq:.3f},{1 - 0.12 * sq:.3f}) translate({-P["cx"]:.2f},{-P["cy"]:.2f})')
    sh_ = ''
    if shadow:
        k = max(0.35, 1 - lift / 30)
        sh_ = f'<ellipse cx="50" cy="{FLOOR}" rx="{40 * k:.2f}" ry="{1.8 * k:.2f}" fill="#000" opacity="{0.5 * k:.2f}"/>'
    return sh_ + f'<g transform="{tr}">{screen}</g>' + legs_svg(P, lit)   # legs in front of the housing corners


POSES = {
    'rest':       (dict(crouch=0.7), 'Off: squats low, knees folded high.'),
    'stand':      (dict(crouch=0.0), 'Screen on: rises on its two blades.'),
    'nod':        (dict(crouch=0.15, tilt=-6), 'Light draws in: a quick tilt.'),
    'anticipate': (dict(crouch=1.0, squash=0.4, spread=1.5), 'Charged: drops flat, knees up.'),
    'jump':       (dict(lift=8, feet_lift=3, tilt=4), 'Breakout: springs up as the play fires.'),
    'land':       (dict(crouch=0.85, squash=0.7, spread=2), 'Close: lands, squashes, settles.'),
}


def save(name, s):
    open(os.path.join(OUT, name), 'w').write(s)


def check():
    for n, (kw, _) in POSES.items():
        P = pose_points(**kw)
        for h, k, f, side in zip(P['hips'], P['knees'], P['feet'], (-1, 1)):
            assert abs(math.dist(h, k) - THIGH) < 1e-6, n
            if math.dist(h, f) < THIGH + SHIN - 0.01:     # not stretched straight
                assert abs(math.dist(k, f) - SHIN) < 1e-6, n
            assert (k[0] - h[0]) * side > 0, f'{n}: knee must fold outward'
            assert k[1] < f[1], f'{n}: knee above the tip'
        if kw.get('lift', 0) == 0:
            for h, k in zip(P['hips'], P['knees']):
                assert k[1] <= h[1] + 2.5, f'{n}: crab knee stays high'


def main():
    check()
    os.makedirs(OUT, exist_ok=True)
    for n, (kw, _) in POSES.items():
        save(f'pose-{n}.svg', L.svg(100, 100, mark(**kw)))
    save('mark.svg', L.svg(100, 100, mark()))
    save('mark-off.svg', L.svg(100, 100, mark(crouch=0.7, play=False, lit=False)))
    wm, wmw, cap = L.wordmark(size=100, tittle='cyan-dot')
    save('wordmark.svg', L.svg(round(wmw), round(cap * 1.5), f'<g transform="translate(0,{cap * 1.2:.1f})">{wm}</g>'))
    s_w, s_mk = round(wmw + 40), 210
    save('lockup-stacked.svg', L.svg(s_w, round(s_mk + 40 + cap),
         f'<g transform="translate({(s_w - s_mk) / 2:.1f},0) scale({s_mk / 100})">{mark()}</g>'
         f'<g transform="translate({(s_w - wmw) / 2:.1f},{s_mk + 24 + cap:.1f})">{wm}</g>'))
    tile = L.svg(100, 100, L.tile(lambda: mark(shadow=False), scale=0.9))
    tile_small = open(os.path.join(L.OUT, 'final-crt', 'icon-tile-small.svg')).read()
    save('icon-tile.svg', tile)
    pngs = {}
    for s in [16, 20, 24, 32, 40, 48, 64, 128, 256, 512, 1024]:
        pngs[s] = L.render(tile_small if s <= 24 else tile, s, s)
        pngs[s].save(os.path.join(OUT, f'icon-{s}.png'))
    sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    pngs[256].save(os.path.join(OUT, 'EasyFlix-CRT-Crab.ico'), format='ICO', sizes=[(s, s) for s in sizes],
                   append_images=[pngs[s] for s in sizes if s != 256])
    L.hero(mark, 'cyan-dot', vis=(0.1, 0.9), gap=48, mark_px=300).save(os.path.join(OUT, 'hero-dark.png'))
    fnt = '/usr/share/fonts/opentype/inter/Inter-Regular.otf'
    ft, fs = ImageFont.truetype(fnt, 18), ImageFont.truetype(fnt, 14)
    cell = 300
    sheet = Image.new('RGB', (cell * 3, (cell + 60) * 2), (5, 6, 10))
    d = ImageDraw.Draw(sheet)
    for i, (n, (kw, note)) in enumerate(POSES.items()):
        im = L.render(L.svg(100, 100, mark(**kw)), cell, cell)
        x, y = (i % 3) * cell, (i // 3) * (cell + 60)
        sheet.paste(im, (x, y), im)
        d.text((x + 12, y + cell + 4), n.upper(), font=ft, fill=(248, 250, 255))
        d.text((x + 12, y + cell + 28), note, font=fs, fill=(142, 154, 173))
    sheet.save(os.path.join(OUT, 'pose-sheet.png'))
    src = os.path.join(L.OUT, 'final-crt-legs', 'light')     # light textures do not depend on the legs
    shutil.copytree(src, os.path.join(OUT, 'light'), dirs_exist_ok=True)
    rig = {'space': '100x100 mark box, y down', 'body': BODY, 'hips_at_rest': HIPS, 'thigh': THIGH, 'shin': SHIN,
           'tips_planted': FEET, 'floor_y': FLOOR,
           'ik': 'knee = hip + thigh * dir(atan2(tip-hip) - side * acos((thigh^2 + d^2 - shin^2) / (2*thigh*d))), side -1 left, +1 right: knees fold outward and up',
           'pose_params': {'crouch': f'body down {DROP}*crouch', 'lift': 'body up (jump); tips rise 0.75*lift + feet_lift',
                           'tilt': 'degrees about body centre', 'squash': 'body scaleY 1-0.12*s, scaleX 1+0.06*s',
                           'feet_lift': 'tips up in the air', 'spread': 'tips apart'},
           'poses': {n: kw for n, (kw, _) in POSES.items()},
           'points': {n: {k: v for k, v in pose_points(**kw).items() if k in ('hips', 'knees', 'feet')} for n, (kw, _) in POSES.items()},
           'draw': 'arm = graphite plate tapering 6.4 to 4.4 with a steel spine; blade = steel, 5.2 wide at the knee to a point; barb past the knee; hex joints',
           'lights': {'joint_core': LIT['joint'], 'blade_edge': LIT['edge'], 'rule': 'on only while the screen is lit'},
           'small_icon': '16-24 px use logo/final-crt/icon-tile-small.svg (no legs)'}
    json.dump(rig, open(os.path.join(OUT, 'rig.json'), 'w'), indent=1)
    print('ok', sorted(os.listdir(OUT)))


if __name__ == '__main__':
    main()
