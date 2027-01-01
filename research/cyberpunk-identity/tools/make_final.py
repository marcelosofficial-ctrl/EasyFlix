"""Full asset set for the chosen Pass 1 logo (G, E Monogram). Writes ../logo/final/."""
import os, math
from PIL import Image
import make_logos as L

OUT = os.path.join(L.OUT, 'final')
os.makedirs(OUT, exist_ok=True)
C = L.C
fn = L.mark_emono


def save(name, s):
    open(os.path.join(OUT, name), 'w').write(s)


# marks
save('mark.svg', L.svg(100, 100, fn()))
save('mark-white.svg', L.svg(100, 100, fn(W=C['white'], tri=C['white'])))
save('mark-black.svg', L.svg(100, 100, fn(W='#05060A', tri='#05060A')))
save('mark-on-light.svg', L.svg(100, 100, fn(W='#05060A', tri=C['violet_deep'])))
# wordmark + lockups (wordmark outlined from Geist 620, OFL)
wm, wmw, cap = L.wordmark(size=100, tittle='cyan-dot')
save('wordmark.svg', L.svg(round(wmw + 4), 130, f'<g transform="translate(2,100)">{wm}</g>'))
# horizontal lockup: mark box 100 tall -> scale so E height (60) = 1.45 x cap height
k = 1.45 * cap / 60
mw = 100 * k
h_w = round(mw * 0.78 + 34 + wmw + 8)
h_h = round(mw)
lock_h = (f'<g transform="translate({-mw * 0.22 + 4:.1f},0) scale({k:.4f})">{fn()}</g>'
          f'<g transform="translate({mw * 0.78 + 34 - mw * 0.22 + 4:.1f},{h_h / 2 + cap / 2:.1f})">{wm}</g>')
save('lockup-horizontal.svg', L.svg(h_w, h_h, lock_h))
# stacked lockup (splash): mark above wordmark
s_w = round(wmw + 40)
s_mk = 150
lock_s = (f'<g transform="translate({(s_w - s_mk) / 2:.1f},0) scale({s_mk / 100})">{fn()}</g>'
          f'<g transform="translate({(s_w - wmw) / 2:.1f},{s_mk + 10 + cap:.1f})">{wm}</g>')
save('lockup-stacked.svg', L.svg(s_w, round(s_mk + 30 + cap), lock_s))
# app icon tile
tile = L.svg(100, 100, L.tile(fn))
save('icon-tile.svg', tile)
# small sizes get their own drawing (Windows allows per-size art): bigger, bolder, no chamfers or edge line
small = L.svg(100, 100, L.tile(lambda: fn(arm=17.0, spine=19.0, c=0, h=13.5), scale=1.0, r=9, line=False))
mid = L.svg(100, 100, L.tile(lambda: fn(arm=15.0, spine=17.0, c=0), scale=0.9, r=8, line=False))
save('icon-tile-small.svg', small)
save('icon-tile-medium.svg', mid)
pngs = {}
for s in [16, 20, 24, 32, 40, 48, 64, 128, 256, 512, 1024]:
    im = L.render(small if s <= 24 else mid if s <= 40 else tile, s, s)
    im.save(os.path.join(OUT, f'icon-{s}.png'))
    pngs[s] = im
# multi-size ICO, each size rendered from vector (not downscaled)
ico_sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
pngs[256].save(os.path.join(OUT, 'EasyFlix-E.ico'), format='ICO', sizes=[(s, s) for s in ico_sizes],
               append_images=[pngs[s] for s in ico_sizes if s != 256])
L.hero(fn, 'cyan-dot').save(os.path.join(OUT, 'hero-dark.png'))
L.size_sheet(fn, 'final').save(os.path.join(OUT, 'size-sheet.png'))
for n in ['lockup-horizontal', 'lockup-stacked', 'wordmark', 'mark-on-light']:
    bg = '#F3F3F3' if n == 'mark-on-light' else C['bg']
    src = open(os.path.join(OUT, n + '.svg')).read()
    im = L.render(src.replace('viewBox', f'style="background:{bg}" viewBox', 1), None, None)
    w, h = im.size
    sc = 1200 / w if w < 1200 else 1
    im = L.render(src, round(w * sc), round(h * sc))
    base = Image.new('RGBA', im.size, bg)
    Image.alpha_composite(base, im).convert('RGB').save(os.path.join(OUT, n + '.png'))

# construction sheet: 30-degree system
t30 = math.tan(math.radians(30))
g = ('<g stroke="#35D3FF" stroke-width="0.25" stroke-dasharray="1 1" fill="none" opacity="0.9">'
     f'<line x1="30" y1="{50 - 12.5}" x2="{30 + 12.5 / t30 + 20}" y2="{50 - 12.5 + (12.5 / t30 + 20) * t30}"/>'
     f'<line x1="30" y1="{50 + 12.5}" x2="{30 + 12.5 / t30 + 20}" y2="{50 + 12.5 - (12.5 / t30 + 20) * t30}"/>'
     f'<line x1="78" y1="20" x2="{78 - 30 * t30}" y2="50"/><line x1="78" y1="80" x2="{78 - 30 * t30}" y2="50"/>'
     '<line x1="10" y1="20" x2="90" y2="20"/><line x1="10" y1="80" x2="90" y2="80"/>'
     '<line x1="10" y1="33" x2="90" y2="33"/><line x1="10" y1="67" x2="90" y2="67"/>'
     '<line x1="37" y1="10" x2="37" y2="90"/><line x1="22" y1="10" x2="22" y2="90"/></g>'
     '<g font-family="Inter" font-size="2.6" fill="#8E9AAD">'
     '<text x="80" y="18">arm 13</text><text x="23" y="93">spine 15</text>'
     '<text x="60" y="44">60° arrow</text><text x="70" y="30">cut at 90° to arrow edge</text><text x="3" y="51">grid 100</text></g>')
cs = L.svg(1000, 1000, f'<g transform="scale(10)">{fn(W="#F8FAFF22", tri="#35D3FF44")}<g>{fn(W="none", tri="none")}</g>{g}</g>', bg=C['bg'])
save('construction.svg', cs)
L.render(cs, 1000, 1000).convert('RGB').save(os.path.join(OUT, 'construction.png'))
print(sorted(os.listdir(OUT)))
