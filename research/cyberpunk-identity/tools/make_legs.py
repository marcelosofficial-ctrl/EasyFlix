"""Round 3: the CRT 'Broadcast' monitor gets skeletal cyberpunk robot legs instead of a stand, so it can crouch,
stand, hop, land and nod (Pixar-lamp character). Legs are a two-bone rig solved with analytic IK, so the same
numbers drive the WPF build. Writes ../logo/final-crt-legs/ (marks, poses, icon set, pose sheet, rig.json).
"""
import json, math, os
from PIL import Image, ImageDraw, ImageFont
import make_logos as L
import make_crt as K

OUT = os.path.join(L.OUT, 'final-crt-legs')

# rig, in the 100x100 mark box (y down). Body is the CRT housing drawn by K.crt(x=10, y=4, w=80, h=60).
BODY = dict(x=10, y=4, w=80, h=60)
HIPS = [(30.0, 64.0), (70.0, 64.0)]      # hip sockets on the housing's underside, at rest
THIGH, SHIN = 14.0, 15.0                 # bone lengths
FEET = [(27.0, 93.0), (73.0, 93.0)]      # feet planted on the floor line y=93
FLOOR = 95.5


def ik(hip, foot, l1=THIGH, l2=SHIN, knee_out=1):
    """Two-bone IK. knee_out=-1 bends the knee to the left, +1 to the right. Returns the knee point."""
    dx, dy = foot[0] - hip[0], foot[1] - hip[1]
    d = min(math.hypot(dx, dy), l1 + l2 - 1e-3)
    a = math.atan2(dy, dx)
    # law of cosines: angle at the hip between hip->foot and hip->knee
    c = (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d)
    t = math.acos(max(-1, min(1, c)))
    ang = a - knee_out * t
    return hip[0] + l1 * math.cos(ang), hip[1] + l1 * math.sin(ang)


def pose_points(crouch=0.0, lift=0.0, tilt=0.0, squash=0.0, feet_lift=0.0, spread=0.0):
    """crouch 0..1 lowers the body toward the feet; lift raises the whole body (a jump); tilt in degrees (nod/lean,
    positive = clockwise); squash 0..1 flattens the body on landing; feet_lift raises the feet (tucked in the air)."""
    cx, cy = BODY['x'] + BODY['w'] / 2, BODY['y'] + BODY['h'] / 2
    dy = crouch * 9.0 - lift
    th = math.radians(tilt)
    def body_pt(p):
        x, y = p[0] - cx, p[1] - cy
        y *= (1 - 0.12 * squash)
        x *= (1 + 0.06 * squash)
        xr, yr = x * math.cos(th) - y * math.sin(th), x * math.sin(th) + y * math.cos(th)
        return cx + xr, cy + yr + dy
    hips = [body_pt(h) for h in HIPS]
    up = lift * 0.75 + feet_lift                  # in the air the feet travel with the body, tucked a little
    feet = [(FEET[0][0] - spread, FEET[0][1] - up), (FEET[1][0] + spread, FEET[1][1] - up)]
    knees = [ik(hips[0], feet[0], knee_out=1), ik(hips[1], feet[1], knee_out=-1)]   # knees bow outward
    return dict(cx=cx, cy=cy, dy=dy, tilt=tilt, squash=squash, hips=hips, knees=knees, feet=feet)


def bone(a, b, w, fill):
    """A machined bone: a straight bar with square ends (hard geometry, not rounded)."""
    ang = math.atan2(b[1] - a[1], b[0] - a[0])
    nx, ny = -math.sin(ang) * w / 2, math.cos(ang) * w / 2
    pts = [(a[0] + nx, a[1] + ny), (b[0] + nx, b[1] + ny), (b[0] - nx, b[1] - ny), (a[0] - nx, a[1] - ny)]
    return L.poly(pts, fill)


def legs_svg(P, lit=True):
    out = []
    for hip, knee, foot in zip(P['hips'], P['knees'], P['feet']):
        # thigh: steel bar + a thin hydraulic piston alongside it; shin: darker graphite bar
        out.append(bone(hip, knee, 5.2, 'url(#steel)'))
        mid = ((hip[0] + knee[0]) / 2, (hip[1] + knee[1]) / 2)
        out.append(bone((hip[0] * 0.75 + knee[0] * 0.25, hip[1] * 0.75 + knee[1] * 0.25), mid, 1.2, '#6F788B'))
        out.append(bone(knee, foot, 4.4, '#3A4050'))
        out.append(bone((knee[0] * 0.7 + foot[0] * 0.3, knee[1] * 0.7 + foot[1] * 0.3), foot, 1.1, '#B9C1D0'))
        # joints: graphite discs with a cyan core light (they glow only when the screen is on)
        for j, r in ((hip, 3.2), (knee, 2.7)):
            out.append(f'<circle cx="{j[0]:.2f}" cy="{j[1]:.2f}" r="{r}" fill="#20242E" stroke="#9AA3B4" stroke-width="0.6"/>')
            out.append(f'<circle cx="{j[0]:.2f}" cy="{j[1]:.2f}" r="{r * 0.36:.2f}" fill="{"#35D3FF" if lit else "#2A3A48"}"/>')
        # foot: chamfered pad, a small toe light
        fx, fy = foot
        out.append(L.poly([(fx - 6.5, fy + 2.4), (fx - 4.2, fy - 1.6), (fx + 4.2, fy - 1.6), (fx + 6.5, fy + 2.4)], '#2A2F3B'))
        out.append(f'<rect x="{fx - 6.5:.2f}" y="{fy + 2.4:.2f}" width="13" height="0.9" fill="{"#FF4FD8" if lit else "#3A2A38"}"/>')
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
    if shadow:   # contact shadow shrinks as the body rises
        k = max(0.35, 1 - lift / 30)
        sh_ = f'<ellipse cx="50" cy="{FLOOR}" rx="{34 * k:.2f}" ry="{2.2 * k:.2f}" fill="#000" opacity="{0.5 * k:.2f}"/>'
    return sh_ + legs_svg(P, lit) + f'<g transform="{tr}">{screen}</g>'


POSES = {   # name: (kwargs, when it is used)
    'rest':      (dict(crouch=0.55), 'Off: sitting low, knees bowed.'),
    'stand':     (dict(crouch=0.0), 'Screen on: stands up tall.'),
    'nod':       (dict(crouch=0.1, tilt=-7), 'Light draws in: a curious nod.'),
    'anticipate': (dict(crouch=0.95, squash=0.5, spread=2), 'Charged: deep crouch (anticipation).'),
    'jump':      (dict(crouch=0.0, lift=10, feet_lift=4, tilt=4), 'Breakout: hops as the play fires.'),
    'land':      (dict(crouch=0.8, squash=0.8, spread=3), 'Close: lands, squashes, settles.'),
}


def save(name, s):
    open(os.path.join(OUT, name), 'w').write(s)


def main():
    os.makedirs(OUT, exist_ok=True)
    for n, (kw, _) in POSES.items():
        save(f'pose-{n}.svg', L.svg(100, 100, mark(**kw)))
    save('mark.svg', L.svg(100, 100, mark(crouch=0.0)))
    save('mark-off.svg', L.svg(100, 100, mark(crouch=0.55, play=False, lit=False)))
    wm, wmw, cap = L.wordmark(size=100, tittle='cyan-dot')
    s_w, s_mk = round(wmw + 40), 210
    save('lockup-stacked.svg', L.svg(s_w, round(s_mk + 40 + cap),
         f'<g transform="translate({(s_w - s_mk) / 2:.1f},0) scale({s_mk / 100})">{mark()}</g>'
         f'<g transform="translate({(s_w - wmw) / 2:.1f},{s_mk + 24 + cap:.1f})">{wm}</g>'))
    tile = L.svg(100, 100, L.tile(lambda: mark(shadow=False), scale=0.9))
    tile_small = open(os.path.join(L.OUT, 'final-crt', 'icon-tile-small.svg')).read()   # 16-24 px: no legs
    save('icon-tile.svg', tile)
    pngs = {}
    for s in [16, 20, 24, 32, 40, 48, 64, 128, 256, 512, 1024]:
        pngs[s] = L.render(tile_small if s <= 24 else tile, s, s)
        pngs[s].save(os.path.join(OUT, f'icon-{s}.png'))
    sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    pngs[256].save(os.path.join(OUT, 'EasyFlix-CRT-Legs.ico'), format='ICO', sizes=[(s, s) for s in sizes],
                   append_images=[pngs[s] for s in sizes if s != 256])
    L.hero(mark, 'cyan-dot', vis=(0.1, 0.9), gap=56, mark_px=300).save(os.path.join(OUT, 'hero-dark.png'))
    # pose sheet
    ft = ImageFont.truetype('/usr/share/fonts/opentype/inter/Inter-Regular.otf', 18)
    cell = 300
    sheet = Image.new('RGB', (cell * 3, (cell + 60) * 2), (5, 6, 10))
    d = ImageDraw.Draw(sheet)
    for i, (n, (kw, note)) in enumerate(POSES.items()):
        im = L.render(L.svg(100, 100, mark(**kw)), cell, cell)
        x, y = (i % 3) * cell, (i // 3) * (cell + 60)
        sheet.paste(im, (x, y), im)
        d.text((x + 12, y + cell + 4), n.upper(), font=ft, fill=(248, 250, 255))
        d.text((x + 12, y + cell + 28), note[:44], font=ImageFont.truetype('/usr/share/fonts/opentype/inter/Inter-Regular.otf', 14), fill=(142, 154, 173))
    sheet.save(os.path.join(OUT, 'pose-sheet.png'))
    # rig for the WPF build
    rig = {'space': '100x100 mark box, y down', 'body': BODY, 'hips_at_rest': HIPS, 'thigh': THIGH, 'shin': SHIN,
           'feet_planted': FEET, 'floor_y': FLOOR,
           'ik': 'two-bone: knee = hip + thigh * dir(atan2(foot-hip) -/+ acos((thigh^2 + d^2 - shin^2) / (2*thigh*d))); left knee bows left, right knee bows right',
           'pose_params': {'crouch': 'body down 9*crouch', 'lift': 'body up (jump)', 'tilt': 'degrees about body centre',
                           'squash': 'body scaleY 1-0.12*s, scaleX 1+0.06*s', 'feet_lift': 'feet up in the air', 'spread': 'feet apart'},
           'poses': {n: kw for n, (kw, _) in POSES.items()},
           'lights': {'joint_core': '#35D3FF', 'toe_strip': '#FF4FD8', 'rule': 'joint and toe lights are on only while the screen is lit'},
           'small_icon': '16-24 px use logo/final-crt/icon-tile-small.svg (no legs)'}
    json.dump(rig, open(os.path.join(OUT, 'rig.json'), 'w'), indent=1)
    # self-check: bones keep their length in every pose
    for n, (kw, _) in POSES.items():
        P = pose_points(**kw)
        for h, k in zip(P['hips'], P['knees']):
            assert abs(math.dist(h, k) - THIGH) < 1e-6, n
    print('ok', sorted(os.listdir(OUT)))


if __name__ == '__main__':
    main()
