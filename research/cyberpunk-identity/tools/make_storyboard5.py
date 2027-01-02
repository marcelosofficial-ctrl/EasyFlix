"""Round 5 storyboards: the CRT on its stand, the bulb-like flicker, the title projected onto the floor, then the
breakout and the colour storm as decided. The glass, the room light, the beam and the title share one brightness.
Writes ../storyboard-v5/{open,close,browser}/ and the hero image."""
import math, os
from PIL import Image, ImageChops, ImageDraw, ImageFont, ImageFilter
import make_logos as L
import make_crt as K
import make_stand as M
import make_projection as P
import make_storyboard as S
import make_storyboard2 as V
import make_storyboard3 as T3

W, H = S.W, S.H
OX, OY, KX, KY = P.tv_affine()
T3.G, T3.OX, T3.OY, T3.SIZE = M, OX, OY, KX * 100     # v3's room light reads these
ON, FLICK, CHARGED, BREAK = (150, 112, 255), (170, 200, 255), (175, 95, 255), (200, 90, 240)


def tv(play=True, lit=True, tilt=0.0, bob=0.0, screen_fx=''):
    lay = S.svg_layer(f'<g transform="translate({OX:.2f},{OY:.2f}) scale({KX:.4f},{KY:.4f})">'
                      f'{M.mark(play=play, lit=lit, tilt=tilt, bob=bob, screen_fx=screen_fx)}</g>')
    rect = (OX + (P.SX + P.SW / 2) * KX, OY + (P.SY + P.SH / 2 - bob) * KY, P.SW * KX, P.SH * KY, tilt)
    return lay, rect


def scene(bright, colour=ON, reveal=1.0, title=1.0, ca=0.04, play=True, lit=True, tilt=0.0, bob=0.0,
          screen_fx='', weave=(0, 0), seed=0, light=None):
    """bright drives everything that the screen lights; title scales only the projection (for its fade-out)."""
    lay, rect = tv(play, lit and bright > 0, tilt, bob, screen_fx)
    out = T3.lit_scene(lay, rect, bright if light is None else light, colour)
    if bright > 0 and title > 0:
        out = ImageChops.add(out, P.cone(bright * title, colour, reveal, seed))
        out = ImageChops.add(out, P.projected_title(bright * title, reveal, ca, weave, colour, seed))
    return out


def hero():
    im = scene(1.0)
    d = ImageDraw.Draw(im)
    ft = ImageFont.truetype('/usr/share/fonts/opentype/inter/Inter-Regular.otf', 26)
    tag = 'Your library, local first.'
    d.text(((W - d.textlength(tag, font=ft)) / 2, H - 92), tag, font=ft, fill=(142, 154, 173))
    return im



def burst(img, seed=3):
    p = S.svg_layer(K.prism_play(W / 2 - 60, W / 2 + 360, H / 2 - 230, H / 2 + 170, n=9, gap=0.24, fringe=5,
                                 shifts=[0, 10, 0, -6, 12, 0, 0, 8, 0], prefix='l5'))
    img = ImageChops.screen(img, S.glow(V.flat(p), 40, 0.5, S.MAG))
    return V.rgb_split(ImageChops.screen(img, V.shards(seed, 320)), 6)


def open_frames():
    roll = '<rect x="0" y="0" width="100" height="100" fill="#C9D6FF" opacity="0.5"/><rect x="0" y="30" width="100" height="5" fill="#FFFFFF"/>'
    hum = '<rect x="0" y="0" width="100" height="100" fill="#9C8CFF" opacity="0.22"/><rect x="0" y="58" width="100" height="3" fill="#FFFFFF" opacity="0.5"/>'
    F = [(0, 'Off', 'The monitor sits on its stand in a black room. Nothing is lit: not the glass, not the stand lights, not the floor.',
          scene(0, lit=False, play=False)),
         (120, 'Bulb flicker ON', 'Like an old bulb struggling to catch: the glass flashes dim blue-white and the room lights with it. The housing shudders 1.5 degrees on its pivot.',
          S.chroma(scene(0.5, FLICK, play=False, tilt=1.5, screen_fx=roll, title=0).convert('RGBA'), d=4)),
         (170, 'OFF', 'It drops out. The room, the stand lights and the floor go black with it.', scene(0, lit=False, play=False)),
         (330, 'Struggling', 'It flutters at low power (small changes, not flashes) while a hum bar rolls down the glass, then steadies.',
          scene(0.5, FLICK, play=False, screen_fx=hum, title=0, tilt=-0.8)),
         (480, 'Title projecting', 'The glass throws a cone of light down onto the floor in front of it. EASYFLIX scans in from the far edge toward the viewer, in the spectrum, heavily split into colours. The monitor holds still from here until the breakout.',
          scene(0.8, ON, reveal=0.55, ca=0.09, play=False, weave=(2, 1), seed=4)),
         (640, 'Title on, light draws in', 'The title is fully on the floor, in scanlines and grain like an old projector; the split settles. The prism play lines draw in on the glass. Title, beam, glass and room light pulse together.',
          scene(0.9, ON, ca=0.04, seed=5)),
         (800, 'Charged', 'Everything swells: the glass, the beam and the title brighten and push toward violet; the colour split builds.',
          S.chroma(scene(1.15, CHARGED, ca=0.06, seed=6).convert('RGBA'), d=5)),
         (880, 'Breakout', 'The play button explodes out through the glass. The beam cuts with the broken glass and the title tears apart in colour and fades. The monitor recoils on its pivot. Then the camera follows the play.',
          burst(scene(1.2, BREAK, title=0.45, ca=0.16, weave=(14, 4), tilt=-3, bob=1.2, play=False, seed=7)))]
    remap = {800: 1000, 1000: 1150, 1200: 1300, 1450: 1550, 1650: 1700}
    for ms, t, note, im in V.open_frames()[5:]:
        note = note.replace('Input works from here.', 'Input works from here (1,550 ms).')
        F.append((remap.get(ms, ms), t, note, im))
    return F


def close_frames():
    F = V.close_frames()[:3]
    F.append((400, 'Home', 'The play flies back into the glass. For a beat the title is projected on the floor again.', scene(0.9, ON, ca=0.05, seed=8)))
    line = '<rect x="0" y="47" width="100" height="1.6" fill="#FFFFFF"/>'
    F.append((520, 'Switch-off', 'The CRT switch-off: the picture collapses to a line, and the beam, the title and the room light collapse with it.',
              scene(0.6, FLICK, play=False, screen_fx=line, title=0.25, ca=0.12, weave=(0, 3), seed=9, light=0.4)))
    dot = '<circle cx="50" cy="47.8" r="1.3" fill="#FFFFFF"/>'
    F.append((600, 'Dot, then dark', 'The line shrinks to a dot; the stand lights go out; the room is black. The window closes at 650 ms.',
              T3.lit_scene(tv(play=False, lit=False, screen_fx=dot)[0], tv()[1], 0)))
    return F


def browser(img, url='easyflix · room link'):
    """Put a frame inside a plain browser window (dark chrome, address bar), for the browser storyboard."""
    out = Image.new('RGB', (W, H), (22, 24, 30))
    d = ImageDraw.Draw(out)
    d.rectangle([0, 0, W, 54], fill=(32, 35, 43))
    for i, c in enumerate(((255, 95, 86), (255, 189, 46), (39, 201, 63))):
        d.ellipse([20 + i * 22, 20, 34 + i * 22, 34], fill=c)
    d.rounded_rectangle([110, 13, W - 110, 41], radius=6, fill=(18, 20, 26))
    ft = ImageFont.truetype('/usr/share/fonts/opentype/inter/Inter-Regular.otf', 16)
    d.text((126, 18), url, font=ft, fill=(142, 154, 173))
    out.paste(img.convert('RGB').resize((W, H - 54)), (0, 54))
    return out


def waiting_screen():
    lay, rect = tv()
    im = T3.lit_scene(lay, rect, 0.55, ON)
    d = ImageDraw.Draw(im)
    ft = ImageFont.truetype('/usr/share/fonts/opentype/inter/Inter-Regular.otf', 30)
    msg = 'Waiting for the host to let you in'
    d.text(((W - d.textlength(msg, font=ft)) / 2, H - 230), msg, font=ft, fill=(199, 208, 221))
    d.rectangle([W / 2 - 120, H - 170, W / 2 + 120, H - 168], fill=(123, 108, 255))
    return im


def browser_frames():
    o = {ms: im for ms, _, _, im in open_frames()}
    return [(0, 'Link opened', 'A friend opens the host\'s room link. The page paints the dark set at once; the room\'s script loads behind it.', browser(o[0])),
            (480, 'Title projecting', 'The same bulb flicker and projected title as on Windows, while the page joins the room and checks its clock.', browser(o[480])),
            (880, 'Breakout', 'The same breakout. No sound.', browser(o[880])),
            (1150, 'Hold', 'If the room is not ready yet (the picture is still connecting), the storm keeps drifting here with no flashes.', browser(o[1150])),
            (1700, 'In the room', 'When the room is ready the storm reveals it (the app picture stands in for the web player here).', browser(o[1700])),
            (3650, 'Waiting room instead', 'If the host has to let the friend in, the storm gives way after 2.5 s to this calm screen: the monitor, lit and still, and one line.', browser(waiting_screen()))]


if __name__ == '__main__':
    V.OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'storyboard-v5')
    V.write('open', open_frames())
    V.write('close', close_frames())
    V.write('browser', browser_frames())
    hero().save(os.path.join(M.OUT, 'hero-dark.png'))
