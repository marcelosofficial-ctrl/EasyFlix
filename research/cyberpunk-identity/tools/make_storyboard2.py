"""Round 2 storyboards for the CRT + prism logo: OPEN (cold launch), CLOSE (app exit) and PLAYER (quick stinger
when playback starts). Stills only; the owner's Claude Code chat animates them in WPF.
Writes ../storyboard-v2/{open,close,player}/frame-XX-<ms>ms.png, contact.png and FRAMES.md.
"""
import math, os, random
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont
import make_logos as L
import make_crt as K
import make_storyboard as S   # reuses chroma(), shift(), tint(), row_glitch(), app_image(), svg_layer()

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'storyboard-v2')
W, H = S.W, S.H
SPEC = [tuple(int(c[i:i + 2], 16) for i in (1, 3, 5)) for c in K.SPECTRUM]
MON = 320                      # monitor box size in px at 1080p-ish (1600x900 frame)
MX, MY = W / 2, H / 2 - 50     # monitor centre


def monitor(play=True, scale=1.0, draw=1.0, screen_fx=None):
    """CRT mark as a layer. draw: 0..1 how far the prism lines have drawn in from the left (Netflix-style)."""
    body, scr = K.crt()
    sx, sy, sw, sh, sr = scr
    inner = ''
    if play:
        p = K.prism_play(sx + sw * 0.24, sx + sw * 0.82, sy + sh * 0.1, sy + sh * 0.9, n=7, gap=0.24)
        if draw < 1:
            cut = sx + sw * (0.24 + 0.58 * draw)
            inner = f'<defs><clipPath id="drw"><rect x="0" y="0" width="{cut:.2f}" height="100"/></clipPath></defs><g clip-path="url(#drw)">{p}</g>'
        else:
            inner = p
    inner += screen_fx or ''
    mark = body + K.screen_clip(scr) + f'<g clip-path="url(#crtscr)">{inner}</g>' + K.T.sheen(scr)
    size = MON * scale
    return S.svg_layer(f'<g transform="translate({MX - size / 2:.1f},{MY - size / 2:.1f}) scale({size / 100:.4f})">{mark}</g>'), scr


def wordmark(alpha=1.0):
    wm, wmw, cap = L.wordmark(size=60, tittle='cyan-dot')
    return S.svg_layer(f'<g transform="translate({(W - wmw) / 2:.1f},{MY + MON / 2 + 70:.1f})" opacity="{alpha}">{wm}</g>')


def on_bg(rgb):
    return ImageChops.add(Image.new('RGB', (W, H), S.BG), rgb)


def flat(layer):
    return Image.alpha_composite(Image.new('RGBA', (W, H), S.BG + (255,)), layer).convert('RGB')


def glow(rgb, r, amt, col=S.VIOLET):
    return S.glow(rgb, r, amt, col)


def spectrum_lines(count, seed, thick=(2, 9), x_span=(-200, W + 200), y_span=(0, H), length=(300, 1400),
                   alpha=(150, 255), vertical_bias=0.0):
    """Many thin horizontal lines, each one colour of the spectrum, white-hot at the leading (right) end."""
    r = random.Random(seed)
    im = Image.new('RGB', (W, H), (0, 0, 0))
    d = ImageDraw.Draw(im)
    for _ in range(count):
        col = r.choice(SPEC)
        y = r.uniform(*y_span)
        t = r.uniform(*thick)
        ln = r.uniform(*length)
        x1 = r.uniform(*x_span)
        a = r.uniform(*alpha) / 255
        c = tuple(int(v * a) for v in col)
        d.rectangle([x1 - ln, y - t / 2, x1, y + t / 2], fill=c)
        hot = tuple(min(255, int(v * a + 160 * a)) for v in col)
        d.rectangle([x1 - min(ln, 40), y - t / 2, x1, y + t / 2], fill=hot)
    return im


def rgb_split(rgb, d):
    """Chromatic aberration on an RGB image: R channel right, B channel left (used on the colour storm)."""
    r, g, b = rgb.split()
    return Image.merge('RGB', [S.shift(r, d), g, S.shift(b, -d)])


def radial_ca(rgb, k):
    r, g, b = rgb.split()
    return Image.merge('RGB', [S.scale_about(r, 1 + k, W / 2, H / 2), g, S.scale_about(b, 1 - k, W / 2, H / 2)])


def zoom(rgb, s, cx=W / 2, cy=H / 2):
    return S.scale_about(rgb.convert('RGBA'), s, cx, cy).convert('RGB')


def shards(seed, spread, count=26):
    """Glass shards flying out of the screen: light triangles with spectrum edges."""
    r = random.Random(seed)
    im = Image.new('RGB', (W, H), (0, 0, 0))
    d = ImageDraw.Draw(im)
    for _ in range(count):
        a = r.uniform(0, 2 * math.pi)
        dist = r.uniform(0.2, 1.0) * spread
        cx, cy = MX + math.cos(a) * dist, MY - 10 + math.sin(a) * dist * 0.7
        sz = r.uniform(8, 38) * (0.6 + spread / 500)
        rot = r.uniform(0, 2 * math.pi)
        pts = [(cx + math.cos(rot + k * 2.2) * sz, cy + math.sin(rot + k * 2.2) * sz * 0.6) for k in range(3)]
        d.polygon(pts, fill=(150, 170, 210))
        d.line(pts + [pts[0]], fill=r.choice(SPEC), width=2)
    return im


def app_through(mask, app_scale=1.0):
    app = S.app_image(app_scale)
    return ImageChops.multiply(app, Image.merge('RGB', [mask] * 3))


# ---------------- OPEN ----------------
def open_frames():
    F = []
    lay, _ = monitor(play=False)
    F.append((0, 'Off', 'Frame one: the CRT monitor, switched off, and the wordmark. The app is already loading behind it.',
              glow(flat(Image.alpha_composite(lay, wordmark(0.9))), 40, 0.2)))
    fx = '<rect x="0" y="0" width="100" height="100" fill="#C9D6FF" opacity="0.5"/><rect x="0" y="38" width="100" height="6" fill="#FFFFFF"/>'
    lay, _ = monitor(play=False, screen_fx=fx)
    img = S.chroma(Image.alpha_composite(lay, wordmark(0.9)), d=5)
    img = S.row_glitch(img, rows=5, amp=18, seed=11)
    F.append((140, 'Flicker on', 'The screen stutters on: two short flickers and a rolling bright bar, kept inside the small screen so it is not a full-screen flash.',
              on_bg(glow(img, 30, 0.45, S.CYAN))))
    lay, _ = monitor(play=True, draw=0.55)
    F.append((360, 'Light draws in', 'The prism play draws in line by line from the left, white light turning into colour, like the Netflix N drawing in.',
              glow(flat(Image.alpha_composite(lay, wordmark(0.9))), 40, 0.5)))
    lay, _ = monitor(play=True)
    img = S.chroma(Image.alpha_composite(lay, wordmark(0.7)), d=8)
    F.append((520, 'Charged', 'Full prism play glowing in the glass. Colour split 8 px; the power LED is lit.', on_bg(glow(img, 50, 0.7))))
    # broken glass inside the screen: dark cracks radiating from the exit point
    cracks = ''.join(f'<line x1="50" y1="42" x2="{50 + 40 * math.cos(k):.1f}" y2="{42 + 30 * math.sin(k):.1f}" stroke="#DCE7FF" stroke-width="0.6" opacity="0.8"/>'
                     for k in [0.3, 1.1, 1.9, 2.6, 3.4, 4.2, 5.0, 5.7])
    lay, _ = monitor(play=False, scale=0.96, screen_fx=cracks)
    base = glow(flat(lay), 30, 0.4)
    p = S.svg_layer(K.prism_play(MX - 70, MX + 330, MY - 190, MY + 150, n=9, gap=0.24, fringe=5,
                                 shifts=[0, 10, 0, -6, 12, 0, 0, 8, 0], prefix='o5'))
    img = ImageChops.screen(base, glow(flat(p), 40, 0.5, S.MAG))
    img = ImageChops.screen(img, shards(3, 300))
    img = rgb_split(img, 6)
    F.append((640, 'Breakout', 'The play button shoots out at the camera and breaks the glass. Shards fly, the monitor recoils 4% (the one cute beat), split spikes to 14 px.',
              img))
    p = S.svg_layer(K.prism_play(MX - 900, MX + 1700, MY - 1100, MY + 1000, n=9, gap=0.24, fringe=10, prefix='o6'))
    img = flat(p)
    img = ImageChops.screen(img, spectrum_lines(120, 2, thick=(2, 6), alpha=(90, 200)))
    img = radial_ca(img, 0.025)
    F.append((800, 'Into the colour', 'The camera dives into the play. Up close, each line is made of many thinner lines of neighbouring colours, the way the Netflix N opens into strands.',
              glow(img, 40, 0.3)))
    img = spectrum_lines(420, 7, thick=(2, 10), alpha=(120, 255))
    img = glow(radial_ca(S.row_glitch(img, rows=12, amp=120, seed=8), 0.03), 30, 0.6, S.MAG)
    F.append((1000, 'Ray storm', 'Hundreds of spectrum lines rush past with heavy colour split and row tears. It fills the screen. If the app is still loading, this keeps drifting here (still lines, no flashing) until it is ready.',
              img))
    m = Image.new('L', (W, H), 0)
    dm = ImageDraw.Draw(m)
    r = random.Random(4)
    for _ in range(34):
        y = r.uniform(0, H)
        dm.rectangle([0, y, W, y + r.uniform(4, 14)], fill=255)
    storm = spectrum_lines(300, 9, thick=(3, 12), alpha=(140, 255))
    img = ImageChops.screen(app_through(m, 1.05), ImageChops.multiply(storm, Image.merge('RGB', [m.point(lambda v: 255 - v)] * 3)))
    F.append((1200, 'Overwhelm', 'Peak: colour everywhere, and the app starts to show inside the gaps between lines. The one bright frame.', rgb_split(img, 10)))
    m2 = Image.new('L', (W, H), 255)
    dm = ImageDraw.Draw(m2)
    r = random.Random(6)
    for _ in range(26):
        y = r.uniform(0, H)
        dm.rectangle([0, y, W, y + r.uniform(2, 6)], fill=0)
    lines = spectrum_lines(60, 12, thick=(2, 5), alpha=(120, 220))
    img = ImageChops.screen(app_through(m2, 1.02), ImageChops.multiply(lines, Image.merge('RGB', [m2.point(lambda v: 255 - v)] * 3)))
    F.append((1450, 'Reveal', 'The last lines streak off to the right; the app settles from 102% to 100%. Split 3 px and falling. Input works from here.', rgb_split(img, 3)))
    F.append((1650, 'Clean', 'The app, pixel-sharp. Intro removed.', S.app_image()))
    return F


# ---------------- CLOSE ----------------
def close_frames():
    F = [(0, 'App', 'The user closes EasyFlix.', S.app_image())]
    m = Image.new('L', (W, H), 255)
    dm = ImageDraw.Draw(m)
    r = random.Random(21)
    for _ in range(40):
        y = r.uniform(0, H)
        dm.rectangle([0, y, W, y + r.uniform(4, 14)], fill=0)
    lines = spectrum_lines(160, 22, thick=(2, 8), alpha=(140, 255), x_span=(W * 0.2, W + 300))
    img = ImageChops.screen(app_through(m, 0.98), ImageChops.multiply(lines, Image.merge('RGB', [m.point(lambda v: 255 - v)] * 3)))
    F.append((120, 'Lines sweep in', 'Spectrum lines sweep across the app from the right and take it over; the app shrinks to 98%.', rgb_split(img, 6)))
    p = S.svg_layer(K.prism_play(MX - 260, MX + 300, MY - 300, MY + 240, n=9, gap=0.24, fringe=6, prefix='c2'))
    img = ImageChops.screen(flat(p), spectrum_lines(80, 23, thick=(2, 5), alpha=(60, 140)))
    F.append((260, 'Gather', 'The lines gather into the prism play button, as if the Netflix zoom ran backwards.', glow(rgb_split(img, 8), 40, 0.4)))
    lay, _ = monitor(play=True)
    F.append((400, 'Home', 'The play button flies back into the monitor, which reappears whole.', glow(flat(lay), 40, 0.5)))
    fx = '<rect x="0" y="48" width="100" height="1.6" fill="#FFFFFF"/>'
    lay, _ = monitor(play=False, screen_fx=fx)
    F.append((520, 'Switch off', 'CRT switch-off: the picture collapses to one bright horizontal line...', glow(flat(lay), 30, 0.6, S.CYAN)))
    fx = '<circle cx="50" cy="48.5" r="1.4" fill="#FFFFFF"/>'
    lay, _ = monitor(play=False, screen_fx=fx)
    F.append((600, 'Dot', '...then to a dot that fades. The window closes at 650 ms.', glow(flat(lay), 20, 0.5, S.CYAN)))
    return F


# ---------------- PLAYER ----------------
def player_frames():
    F = [(0, 'Play pressed', 'The user presses Play on a title. mpv starts in the background.', S.app_image())]
    lines = spectrum_lines(140, 31, thick=(3, 10), alpha=(160, 255), x_span=(0, W * 0.55))
    app = S.app_image()
    m = Image.new('L', (W, H), 0)
    ImageDraw.Draw(m).rectangle([0, 0, int(W * 0.55), H], fill=255)
    img = ImageChops.composite(ImageChops.screen(lines, Image.new('RGB', (W, H), (5, 6, 10))), app, m)
    F.append((120, 'Sweep', 'A burst of spectrum lines sweeps from left to right over the library, with a colour split.', rgb_split(img, 8)))
    lines = spectrum_lines(260, 32, thick=(3, 12), alpha=(160, 255))
    F.append((220, 'Cover', 'The lines cover the window; a small prism play flashes in the centre for 2 frames.',
              ImageChops.screen(rgb_split(lines, 6), flat(S.svg_layer(K.prism_play(W / 2 - 50, W / 2 + 60, H / 2 - 60, H / 2 + 60, n=7, gap=0.24, prefix='p3'))))))
    F.append((380, 'Hand to player', 'The lines streak off; a black frame hands over to the mpv window (or the window underneath if mpv is still starting).',
              on_bg(rgb_split(spectrum_lines(30, 33, thick=(1, 3), alpha=(60, 140), x_span=(W * 0.8, W + 400)), 3))))
    return F


def write(name, frames):
    d = os.path.join(OUT, name)
    os.makedirs(d, exist_ok=True)
    ft = ImageFont.truetype('/usr/share/fonts/opentype/inter/Inter-Regular.otf', 22)
    thumbs = []
    with open(os.path.join(d, 'FRAMES.md'), 'w') as fh:
        fh.write(f'# {name.upper()} storyboard\n\n| File | Time | Beat | What happens |\n|---|---|---|---|\n')
        for i, (ms, title, note, im) in enumerate(frames):
            fn = f'frame-{i:02d}-{ms:04d}ms.jpg'
            im.convert('RGB').save(os.path.join(d, fn), quality=90)
            fh.write(f'| {fn} | {ms} ms | {title} | {note} |\n')
            t = im.convert('RGB').resize((480, 270), Image.LANCZOS)
            card = Image.new('RGB', (480, 310), (11, 14, 20))
            card.paste(t, (0, 0))
            ImageDraw.Draw(card).text((10, 280), f'{ms} ms  ·  {title}', font=ft, fill=(199, 208, 221))
            thumbs.append(card)
    cols = 3
    rows = (len(thumbs) + cols - 1) // cols
    sheet = Image.new('RGB', (cols * 490 + 10, rows * 320 + 10), (5, 6, 10))
    for i, t in enumerate(thumbs):
        sheet.paste(t, (10 + (i % cols) * 490, 10 + (i // cols) * 320))
    sheet.save(os.path.join(d, 'contact.jpg'), quality=88)
    print('ok', name, len(frames))


if __name__ == '__main__':
    write('open', open_frames())
    write('close', close_frames())
    write('player', player_frames())
