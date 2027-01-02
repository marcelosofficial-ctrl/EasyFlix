"""Grey-scale light textures for the WPF build (white on transparent). Tint them in XAML with a coloured Rectangle
whose OpacityMask is the texture; scale them up with the screen. Writes ../logo/final-crt-legs/light/."""
import math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import make_logos as L

OUT = os.path.join(L.OUT, 'final-crt-legs', 'light')
os.makedirs(OUT, exist_ok=True)
S = 1024


def save(a, name):
    im = Image.new('RGBA', a.size, (255, 255, 255, 0))
    im.putalpha(a)
    im.save(os.path.join(OUT, name))


# bloom: screen-shaped (4:3, rounded) core blurred at three radii and summed
m = Image.new('L', (S, S), 0)
ImageDraw.Draw(m).rounded_rectangle([S * 0.36, S * 0.40, S * 0.64, S * 0.60], radius=30, fill=255)
a = Image.new('L', (S, S), 0)
for r, k in ((20, 0.9), (80, 0.75), (220, 0.6)):
    b = m.filter(ImageFilter.GaussianBlur(r)).point(lambda v, k=k: int(min(255, v * k * 1.6)))
    a = Image.fromarray(np.clip(np.asarray(a, 'int32') + np.asarray(b, 'int32'), 0, 255).astype('uint8'))
save(a, 'bloom.png')
# shafts: a soft fan of wedges from the centre
sh = Image.new('L', (S, S), 0)
d = ImageDraw.Draw(sh)
r = random.Random(3)
c = S / 2
for _ in range(16):
    t = r.uniform(-math.pi, math.pi)
    w = r.uniform(0.04, 0.09)
    d.polygon([(c, c), (c + math.cos(t - w) * S, c + math.sin(t - w) * S), (c + math.cos(t + w) * S, c + math.sin(t + w) * S)],
              fill=r.randrange(60, 140))
fade = Image.new('L', (S, S), 0)
ImageDraw.Draw(fade).ellipse([0, 0, S, S], fill=255)
sh = Image.composite(sh.filter(ImageFilter.GaussianBlur(18)), Image.new('L', (S, S), 0), fade.filter(ImageFilter.GaussianBlur(180)))
save(sh, 'shafts.png')
# floor pool: flat soft ellipse
f = Image.new('L', (S, S // 4), 0)
ImageDraw.Draw(f).ellipse([S * 0.1, S * 0.06, S * 0.9, S * 0.2], fill=200)
save(f.filter(ImageFilter.GaussianBlur(40)), 'floor-pool.png')
assert all(os.path.getsize(os.path.join(OUT, n)) > 1000 for n in ('bloom.png', 'shafts.png', 'floor-pool.png'))
print('ok', os.listdir(OUT))
