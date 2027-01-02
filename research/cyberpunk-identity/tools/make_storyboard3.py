"""Round 3 storyboards: the legged CRT and the screen as the ONLY light source.
The glow (volumetric bloom, light shafts, floor pool, rim light on the housing and legs) exists only while the
glass is lit and vanishes in the flicker-off frames, like a real display. OPEN and CLOSE are redrawn; PLAYER is
unchanged from round 2. Writes ../storyboard-v3/{open,close}/ plus FRAMES.md and contact.jpg.
"""
import math, os, random
from PIL import Image, ImageChops, ImageDraw, ImageFilter
import make_logos as L
import make_crt as K
import make_legs as G
import make_storyboard as S
import make_storyboard2 as V

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'storyboard-v3')
W, H = S.W, S.H
SIZE = 360                       # mark box in px
OX, OY = W / 2 - SIZE / 2, H / 2 - SIZE / 2 - 30


def legged(pose, play=True, lit=True, screen_fx=''):
    """Render the legged monitor in a pose. Returns (RGBA layer, screen rect in frame px)."""
    P = G.pose_points(**pose)
    body, scr = K.crt(stand=False, led=lit, glow=lit, **G.BODY)
    sx, sy, sw, sh, sr = scr
    inner = K.prism_play(sx + sw * 0.24, sx + sw * 0.82, sy + sh * 0.1, sy + sh * 0.9, n=7, gap=0.24) if play else ''
    inner += screen_fx
    screen = body + K.screen_clip(scr) + f'<g clip-path="url(#crtscr)">{inner}</g>' + K.T.sheen(scr)
    sq = P['squash']
    tr = (f'translate({P["cx"]:.2f},{P["cy"] + P["dy"]:.2f}) rotate({P["tilt"]:.2f}) '
          f'scale({1 + 0.06 * sq:.3f},{1 - 0.12 * sq:.3f}) translate({-P["cx"]:.2f},{-P["cy"]:.2f})')
    k = SIZE / 100
    mark = G.legs_svg(P, lit) + f'<g transform="{tr}">{screen}</g>'
    lay = S.svg_layer(f'<g transform="translate({OX:.1f},{OY:.1f}) scale({k:.4f})">{mark}</g>')
    cx, cy = OX + (sx + sw / 2) * k, OY + (sy + sh / 2 + P['dy']) * k
    return lay, (cx, cy, sw * k, sh * k, P['tilt'])


def screen_light(rect, intensity, colour=(150, 110, 255), shafts=True, floor=True):
    """Light emitted by the glass: tight bloom, wide volumetric haze, soft shafts toward the viewer, a floor pool."""
    if intensity <= 0:
        return Image.new('RGB', (W, H), (0, 0, 0))
    cx, cy, sw, sh, tilt = rect
    m = Image.new('L', (W, H), 0)
    d = ImageDraw.Draw(m)
    d.rounded_rectangle([cx - sw / 2, cy - sh / 2, cx + sw / 2, cy + sh / 2], radius=int(sh * 0.15), fill=255)
    m = m.rotate(-tilt, center=(cx, cy))
    layers = [(m.filter(ImageFilter.GaussianBlur(30)), 0.9), (m.filter(ImageFilter.GaussianBlur(120)), 0.75),
              (m.filter(ImageFilter.GaussianBlur(320)), 0.6)]
    light = Image.new('RGB', (W, H), (0, 0, 0))
    for a, amt in layers:
        light = ImageChops.add(light, S.tint(a.point(lambda v: int(min(255, v * amt * intensity * 1.6))), colour))
    if shafts:   # volumetric shafts: soft wedges fanning out from the glass, as if through haze
        r = random.Random(3)
        sm = Image.new('L', (W, H), 0)
        ds = ImageDraw.Draw(sm)
        for _ in range(14):
            a = r.uniform(-math.pi, math.pi)
            sp = r.uniform(0.04, 0.09)
            far = 1400
            ds.polygon([(cx, cy), (cx + math.cos(a - sp) * far, cy + math.sin(a - sp) * far),
                        (cx + math.cos(a + sp) * far, cy + math.sin(a + sp) * far)], fill=r.randrange(18, 40))
        sm = ImageChops.multiply(sm.filter(ImageFilter.GaussianBlur(26)),
                                 m.filter(ImageFilter.GaussianBlur(500)).point(lambda v: min(255, v * 6)))
        light = ImageChops.add(light, S.tint(sm.point(lambda v: int(v * intensity * 2.2)), colour))
    if floor:   # light pool on the floor under the feet
        fm = Image.new('L', (W, H), 0)
        fy = OY + G.FLOOR * SIZE / 100
        ImageDraw.Draw(fm).ellipse([cx - 420, fy - 40, cx + 420, fy + 60], fill=int(110 * intensity))
        light = ImageChops.add(light, S.tint(fm.filter(ImageFilter.GaussianBlur(60)), colour))
    return light


def lit_scene(lay, rect, intensity, colour=(150, 110, 255)):
    """Background + emitted light, then the monitor on top, with a rim of the same light on its edges."""
    light = screen_light(rect, intensity, colour)
    base = ImageChops.add(Image.new('RGB', (W, H), S.BG), light)
    out = Image.alpha_composite(base.convert('RGBA'), lay).convert('RGB')
    if intensity > 0:   # the housing and legs catch the screen's light
        rim = ImageChops.multiply(light, Image.merge('RGB', [lay.split()[3]] * 3))
        out = ImageChops.add(out, rim.point(lambda v: v // 3))
    return out


def wordmark(alpha=1.0):
    wm, wmw, cap = L.wordmark(size=56, tittle='cyan-dot')
    return S.svg_layer(f'<g transform="translate({(W - wmw) / 2:.1f},{OY + SIZE + 42:.1f})" opacity="{alpha}">{wm}</g>')


def open_frames():
    F = []
    off = dict(crouch=0.55)
    lay, r = legged(off, play=False, lit=False)
    F.append((0, 'Off', 'The monitor sits, switched off. No light anywhere: the room is black, and so are the joint lights.',
              lit_scene(Image.alpha_composite(lay, wordmark(0.85)), r, 0)))
    fx = '<rect x="0" y="0" width="100" height="100" fill="#C9D6FF" opacity="0.55"/><rect x="0" y="40" width="100" height="6" fill="#FFFFFF"/>'
    lay, r = legged(dict(crouch=0.5), play=False, lit=True, screen_fx=fx)
    F.append((120, 'Flicker ON', 'First flicker: the glass flashes pale blue, and the whole room lights up from it. The legs twitch.',
              S.chroma(Image.alpha_composite(lit_scene(lay, r, 0.8, (170, 200, 255)).convert('RGBA'), wordmark(0.85)), d=4)))
    lay, r = legged(dict(crouch=0.5), play=False, lit=False)
    F.append((170, 'Flicker OFF', 'The screen drops out, and so does all the light: no glow, no shafts, no floor pool. The room is black again.',
              lit_scene(Image.alpha_composite(lay, wordmark(0.85)), r, 0)))
    lay, r = legged(dict(crouch=0.1, tilt=-6), play=True, lit=True)
    F.append((380, 'On: stand and nod', 'It catches, stands up and gives a curious nod as the prism light draws in. Violet light floods the room from the glass.',
              lit_scene(Image.alpha_composite(lay, wordmark(0.85)), r, 0.9)))
    lay, r = legged(dict(crouch=0.95, squash=0.5, spread=2), play=True, lit=True)
    F.append((540, 'Anticipate', 'A deep crouch (Pixar-lamp anticipation). The glow swells to full and the colour split builds.',
              S.chroma(lit_scene(lay, r, 1.2, (175, 95, 255)).convert('RGBA'), d=6)))
    lay, r = legged(dict(lift=10, feet_lift=4, tilt=5), play=False, lit=True)
    scene = lit_scene(lay, r, 1.3, (200, 90, 240))
    p = S.svg_layer(K.prism_play(W / 2 - 60, W / 2 + 360, H / 2 - 230, H / 2 + 170, n=9, gap=0.24, fringe=5,
                                 shifts=[0, 10, 0, -6, 12, 0, 0, 8, 0], prefix='l5'))
    img = ImageChops.screen(scene, S.glow(V.flat(p), 40, 0.5, S.MAG))
    img = ImageChops.screen(img, V.shards(3, 320))
    F.append((640, 'Jump + breakout', 'It hops as the play button bursts out through the glass. Shards fly, the light flares, then the camera follows the play.',
              V.rgb_split(img, 6)))
    return F + V.open_frames()[5:]   # 800 ms onward (into the colour, storm, overwhelm, reveal, clean) is unchanged


def close_frames():
    c2 = V.close_frames()
    F = c2[:3]                                      # app, lines sweep in, gather: unchanged
    lay, r = legged(dict(crouch=0.8, squash=0.8, spread=3), play=True, lit=True)
    F.append((400, 'Land', 'The play flies home and the monitor lands back in the frame with a squash, glowing.',
              lit_scene(lay, r, 1.0)))
    fx = '<rect x="0" y="48" width="100" height="1.6" fill="#FFFFFF"/>'
    lay, r = legged(dict(crouch=0.55, tilt=4), play=False, lit=True, screen_fx=fx)
    F.append((520, 'Nod and switch off', 'A small goodbye nod, then the CRT switch-off: the picture collapses to a line, and the room light collapses with it.',
              lit_scene(lay, (r[0], r[1], r[2], r[3] * 0.06, r[4]), 0.7, (190, 210, 255))))
    lay, r = legged(dict(crouch=0.55), play=False, lit=False, screen_fx='<circle cx="50" cy="48.5" r="1.3" fill="#FFFFFF"/>')
    F.append((600, 'Dot, then dark', 'The line shrinks to a dot; the joint lights go out; the room is black. The window closes at 650 ms.',
              lit_scene(lay, r, 0)))
    return F


if __name__ == '__main__':
    V.OUT = OUT
    V.write('open', open_frames())
    V.write('close', close_frames())
