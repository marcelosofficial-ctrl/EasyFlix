"""Pass 2 storyboard: key frames of the "Broadcast Punch" intro, rendered as stills (not the animation itself;
the owner's Claude Code chat builds that in WPF). Writes ../storyboard/frame-XX-<ms>ms.png and contact.png.

The look recipes here (additive cyan/magenta split, row displacement, ray-bar luma matte) are the same ones
the WPF handoff specifies, so the frames double as the visual target for acceptance.
"""
import os, random
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont
import make_logos as L
import make_tv as T

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'storyboard')
APP = os.environ.get('EF_APP_SHOT', os.path.join(HERE, '..', '..', '..', 'docs', 'screenshots', 'home.jpg'))
W, H = 1600, 900
BG = (5, 6, 10)
CYAN, MAG, VIOLET = (53, 211, 255), (255, 79, 216), (123, 108, 255)
rng = random.Random(7)


def svg_layer(body, w=W, h=H):
    return L.render(L.svg(w, h, body), w, h)


def shift(img, dx, dy=0):
    out = Image.new(img.mode, img.size, (0, 0, 0, 0) if img.mode == 'RGBA' else 0)
    out.paste(img, (int(dx), int(dy)))
    return out


def tint(alpha, color):
    im = Image.new('RGB', alpha.size, color)
    return ImageChops.multiply(im, Image.merge('RGB', [alpha] * 3))


def scale_about(img, s, cx, cy):
    w, h = img.size
    nw, nh = max(1, int(w * s)), max(1, int(h * s))
    big = img.resize((nw, nh), Image.BILINEAR)
    out = Image.new(img.mode, img.size, 0 if img.mode == 'L' else (0, 0, 0, 0))
    out.paste(big, (int(cx - cx * s), int(cy - cy * s)))
    return out


def chroma(layer, d=0, radial=0.0, cx=W / 2, cy=H / 2):
    """Brand chromatic split of a white-ish RGBA layer: cyan copy left/inward, magenta copy right/outward,
    all combined additively (screen). Returns RGB on black."""
    a = layer.split()[3]
    core = Image.merge('RGB', [ImageChops.multiply(c, a) for c in layer.convert('RGB').split()])
    ca = scale_about(a, 1 - radial, cx, cy) if radial else a
    ma = scale_about(a, 1 + radial, cx, cy) if radial else a
    # fringes only where a shifted copy leaves the original shape, so solid areas keep their own colour
    c = tint(ImageChops.subtract(shift(ca, -d), a), CYAN)
    m = tint(ImageChops.subtract(shift(ma, d), a), MAG)
    return ImageChops.screen(ImageChops.screen(c, m), core)


def glow(rgb, radius, amount, color=VIOLET):
    lum = rgb.convert('L').filter(ImageFilter.GaussianBlur(radius))
    return ImageChops.screen(rgb, tint(lum.point(lambda v: min(255, int(v * amount))), color))


def row_glitch(img, rows=14, amp=90, seed=0):
    r = random.Random(seed)
    out = img.copy()
    for _ in range(rows):
        y = r.randrange(0, H - 20)
        h = r.randrange(4, 26)
        dx = r.randrange(-amp, amp)
        band = img.crop((0, y, W, y + h))
        out.paste(shift(band, dx), (0, y))
    return out


def vhs_band(img, y, h=70, strength=60):
    out = img.copy()
    noise = Image.effect_noise((W, h), 90).point(lambda v: max(0, v - 120) * 2)
    band = Image.merge('RGB', [noise] * 3)
    region = out.crop((0, y, W, y + h))
    region = ImageChops.screen(shift(region, 14), band.point(lambda v: v * strength // 100))
    out.paste(region, (0, y))
    return out


def tv_layer(scale=1.0, cx=W / 2, cy=H / 2 - 40, rays_inside=True, screen_line=None, sheen=0.0):
    size = 300 * scale
    x, y = cx - size / 2, cy - size / 2
    body, scr = T.tv(9, 30, 82, 58, 6.5)
    sx, sy, sw, sh, sr = scr
    inner = ''
    if rays_inside:
        inner = T.ray_play(sx + sw * 0.26, sx + sw * 0.8, sy + sh * 0.12, sy + sh * 0.88, n=7, split=0,
                           shifts=[0, 2, 0, -1.5, 3, 0, 0.5])
    if screen_line is not None:   # CRT power-on: a bright horizontal line that opens vertically
        lh = max(0.6, sh * screen_line)
        inner += f'<rect x="{sx:.1f}" y="{sy + sh / 2 - lh / 2:.1f}" width="{sw:.1f}" height="{lh:.1f}" fill="#F8FAFF"/>'
    sweep = ''
    if sheen:   # molten-metal specular sweep across the steel body
        sp = -30 + 160 * sheen
        sweep = (f'<defs><linearGradient id="sw" x1="0" y1="0" x2="1" y2="0.35">'
                 f'<stop offset="{max(0, sp / 100 - 0.08):.2f}" stop-color="#fff" stop-opacity="0"/>'
                 f'<stop offset="{min(1, max(0, sp / 100)):.2f}" stop-color="#fff" stop-opacity="0.85"/>'
                 f'<stop offset="{min(1, sp / 100 + 0.08):.2f}" stop-color="#fff" stop-opacity="0"/></linearGradient></defs>'
                 f'<rect x="9" y="30" width="82" height="58" rx="5.2" fill="url(#sw)"/>')
    clip = f'<defs><clipPath id="scr"><rect x="{sx}" y="{sy}" width="{sw}" height="{sh}" rx="{sr}"/></clipPath></defs>'
    mark = body + clip + f'<g clip-path="url(#scr)">{inner}</g>' + T.sheen(scr) + sweep
    return svg_layer(f'<g transform="translate({x:.1f},{y:.1f}) scale({size / 100:.4f})">{mark}</g>')


def play_layer(scale, cx, cy, n=7, shifts=None, fill=0.66):
    """The play button's rays as a free layer: triangle of n bars, centred at (cx, cy), height 120*scale px."""
    h = 120 * scale
    w = h * 0.87
    body = T.ray_play(cx - w / 2, cx + w / 2, cy - h / 2, cy + h / 2, n=n, gap=1 - fill, split=0,
                      shifts=[s * scale for s in (shifts or [0, 2, 0, -1.5, 3, 0, 0.5])])
    return svg_layer(body)


def ray_field(fill, n=9, seed=3, offset_amp=0):
    """Full-frame horizontal ray bars (the play's rays after the camera has flown into them), as an L matte."""
    r = random.Random(seed)
    m = Image.new('L', (W, H), 0)
    d = ImageDraw.Draw(m)
    pitch = H / n
    for i in range(n):
        yc = pitch * (i + 0.5)
        hh = pitch * fill
        x0 = r.randrange(-offset_amp, offset_amp + 1) if offset_amp else 0
        d.rectangle([x0 - 50, yc - hh / 2, W + 50 + x0, yc + hh / 2], fill=255)
    return m


def speed_lines(count=48, seed=5, length=420, cx=W / 2, cy=H / 2):
    r = random.Random(seed)
    m = Image.new('L', (W, H), 0)
    d = ImageDraw.Draw(m)
    import math
    for _ in range(count):
        a = r.random() * 2 * math.pi
        r0 = r.randrange(260, 700)
        x0, y0 = cx + math.cos(a) * r0, cy + math.sin(a) * r0
        x1, y1 = cx + math.cos(a) * (r0 + length), cy + math.sin(a) * (r0 + length)
        d.line([x0, y0, x1, y1], fill=r.randrange(60, 160), width=r.choice([1, 2, 2, 3]))
    return m.filter(ImageFilter.GaussianBlur(1.2))


def hedges(m, grow):
    """Top and bottom edges of the ray bars only (no frame-border artefacts)."""
    e = ImageChops.difference(m, shift(m, 0, 2))
    return e.filter(ImageFilter.MaxFilter(grow))


def wordmark_layer(alpha=1.0, y=H / 2 + 150):
    wm, wmw, cap = L.wordmark(size=64, tittle='cyan-dot')
    lay = svg_layer(f'<g transform="translate({(W - wmw) / 2:.1f},{y:.1f})" opacity="{alpha}">{wm}</g>')
    return lay


def on_bg(rgb):
    return ImageChops.add(Image.new('RGB', (W, H), BG), rgb)


def rgba_to_rgb(layer):
    bg = Image.new('RGBA', (W, H), BG + (255,))
    return Image.alpha_composite(bg, layer).convert('RGB')


def app_image(scale=1.0):
    im = Image.open(APP).convert('RGB').resize((W, H), Image.LANCZOS)
    if scale != 1.0:
        im = scale_about(im.convert('RGBA'), scale, W / 2, H / 2).convert('RGB')
    return im


FRAMES = []


def frame(ms, title, note):
    def deco(f):
        FRAMES.append((ms, title, note, f))
        return f
    return deco


@frame(0, 'Cold open', 'Frame one already shows the brand: the TV mark and wordmark, the screen dim. The app is loading behind it.')
def f0():
    tv = tv_layer(rays_inside=False)
    img = rgba_to_rgb(Image.alpha_composite(tv, wordmark_layer()))
    return glow(img, 50, 0.25)


@frame(120, 'Power on', 'CRT switch-on: a bright line opens across the glass. First colour spike, 6 px, 3 frames.')
def f1():
    tv = tv_layer(rays_inside=False, screen_line=0.06)
    img = chroma(Image.alpha_composite(tv, wordmark_layer()), d=6)
    return on_bg(glow(img, 30, 0.5, CYAN))


@frame(420, 'Charge', 'The play rays light up inside the screen; a molten-metal highlight sweeps the steel. Split builds 4 to 10 px, a few rows slip.')
def f2():
    tv = tv_layer(rays_inside=True, sheen=0.55)
    img = chroma(Image.alpha_composite(tv, wordmark_layer(0.8)), d=9)
    img = row_glitch(img, rows=6, amp=24, seed=2)
    return on_bg(glow(img, 40, 0.6))


@frame(580, 'Launch (hit 1)', 'The play button leaves the screen toward the camera (scale 1 to 3.5, speeding up). Ghost copies trail it; split spikes to 32 px with a block glitch.')
def f3():
    tv = tv_layer(scale=0.86, rays_inside=False)
    base = chroma(tv, d=4)
    p = play_layer(3.1, W / 2 + 40, H / 2 - 10, fill=0.66)
    ghosts = ImageChops.screen(tint(shift(p.split()[3], -120).point(lambda v: v * 0.35), VIOLET),
                               tint(shift(p.split()[3], -60).point(lambda v: v * 0.5), CYAN))
    img = ImageChops.screen(base, ghosts)
    img = ImageChops.screen(img, chroma(p, d=32))
    img = row_glitch(img, rows=10, amp=70, seed=4)
    return on_bg(glow(img, 50, 0.5))


@frame(760, 'Pass-through', 'The play button passes the camera; its rays now fill the frame. Strong radial split (3% per channel) and row tears.')
def f4():
    p = play_layer(11, W / 2 - 300, H / 2, fill=0.66)
    img = chroma(p, d=10, radial=0.03, cx=W / 2, cy=H / 2)
    img = row_glitch(img, rows=16, amp=110, seed=9)
    return on_bg(glow(img, 60, 0.35))


@frame(1050, 'Zoom into rays', 'The camera flies down the rays. Radial speed lines, one VHS tracking band rolling down, split 2 to 4% radial.')
def f5():
    m = ray_field(0.28, offset_amp=60)
    lay = Image.merge('RGBA', [m, m, m, m])
    img = chroma(lay, d=14, radial=0.025)
    img = ImageChops.screen(img, tint(speed_lines(), CYAN))
    img = vhs_band(img, 520)
    return on_bg(glow(img, 50, 0.4))


@frame(1330, 'Punch-through (hit 2)', 'The rays become a window: the app shows inside each ray (a luma matte), with the split living on the ray edges. The one bright frame.')
def f6():
    m = ray_field(0.5, offset_amp=30, seed=3)
    app = app_image(1.06)
    inside = ImageChops.multiply(app, Image.merge('RGB', [m] * 3))
    edges = hedges(m, 5)
    e = Image.merge('RGBA', [edges] * 4)
    img = ImageChops.screen(inside, chroma(e, d=12))
    img = ImageChops.screen(img, tint(m.filter(ImageFilter.GaussianBlur(40)).point(lambda v: v // 3), VIOLET))
    return on_bg(img)


@frame(1650, 'Spread', 'The rays widen past the frame edge until they are the whole window; the app settles from 104% to 100%. Split decays to 3 px, no more spikes.')
def f7():
    m = ray_field(0.86, seed=3)
    app = app_image(1.02)
    inside = ImageChops.multiply(app, Image.merge('RGB', [m] * 3))
    edges = hedges(m, 3)
    img = ImageChops.screen(inside, chroma(Image.merge('RGBA', [edges] * 4), d=3))
    return on_bg(img)


@frame(2200, 'Handoff', 'Clean app, pixel-sharp, input live. The overlay, shaders and clock are gone.')
def f8():
    return app_image()


def main():
    os.makedirs(OUT, exist_ok=True)
    thumbs = []
    ft = ImageFont.truetype('/usr/share/fonts/opentype/inter/Inter-Regular.otf', 22)
    for i, (ms, title, note, f) in enumerate(FRAMES):
        im = f()
        name = f'frame-{i:02d}-{ms:04d}ms.png'
        im.save(os.path.join(OUT, name))
        t = im.resize((480, 270), Image.LANCZOS)
        card = Image.new('RGB', (480, 310), (11, 14, 20))
        card.paste(t, (0, 0))
        ImageDraw.Draw(card).text((10, 280), f'{ms} ms  ·  {title}', font=ft, fill=(199, 208, 221))
        thumbs.append(card)
        print('ok', name)
    cols = 3
    rows = (len(thumbs) + cols - 1) // cols
    sheet = Image.new('RGB', (cols * 490 + 10, rows * 320 + 10), (5, 6, 10))
    for i, t in enumerate(thumbs):
        sheet.paste(t, (10 + (i % cols) * 490, 10 + (i // cols) * 320))
    sheet.save(os.path.join(OUT, 'contact.png'))
    with open(os.path.join(OUT, 'FRAMES.md'), 'w') as fh:
        fh.write('# Storyboard frames ("Broadcast Punch")\n\nStills rendered by `tools/make_storyboard.py`. '
                 'They are the visual target, not the animation.\n\n| File | Time | Beat | What happens |\n|---|---|---|---|\n')
        for i, (ms, title, note, _) in enumerate(FRAMES):
            fh.write(f'| frame-{i:02d}-{ms:04d}ms.png | {ms} ms | {title} | {note} |\n')


if __name__ == '__main__':
    main()
