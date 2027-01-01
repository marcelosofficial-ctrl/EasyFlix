"""Full asset set for the Pass 1b pick: T2 Broadcast (retro TV + glitch play rays). Writes ../logo/final-tv/."""
import os
from PIL import Image
import make_logos as L
import make_tv as T

OUT = os.path.join(L.OUT, 'final-tv')
os.makedirs(OUT, exist_ok=True)
fn = T.mark_broadcast


def small_mark(W=T.C['white']):
    """16-24 px drawing: no antennas, bigger screen, five thick rays, smaller split."""
    body, scr = T.tv(4, 14, 92, 72, 7, antennas=False)
    sx, sy, sw, sh, sr = scr
    rays = T.ray_play(sx + sw * 0.24, sx + sw * 0.82, sy + sh * 0.1, sy + sh * 0.9, n=5, gap=0.28, split=2.2,
                      shifts=[0, 2.5, 0, -2, 0], W=W)
    return body + rays


def save(name, s):
    open(os.path.join(OUT, name), 'w').write(s)


save('mark.svg', L.svg(100, 100, fn()))
save('mark-small.svg', L.svg(100, 100, small_mark()))
save('mark-breakout.svg', L.svg(100, 100, T.mark_beam()))
wm, wmw, cap = L.wordmark(size=100, tittle='cyan-dot')
save('wordmark.svg', L.svg(round(wmw + 4), 130, f'<g transform="translate(2,100)">{wm}</g>'))
k = 2.3 * cap / 58
mw = 100 * k
save('lockup-horizontal.svg', L.svg(round(mw + 30 + wmw), round(mw),
     f'<g transform="scale({k:.4f})">{fn()}</g><g transform="translate({mw + 24:.1f},{mw * 0.59 + cap / 2:.1f})">{wm}</g>'))
s_w, s_mk = round(wmw + 40), 180
save('lockup-stacked.svg', L.svg(s_w, round(s_mk + 56 + cap),
     f'<g transform="translate({(s_w - s_mk) / 2:.1f},0) scale({s_mk / 100})">{fn()}</g>'
     f'<g transform="translate({(s_w - wmw) / 2:.1f},{s_mk + 40 + cap:.1f})">{wm}</g>'))
tile = L.svg(100, 100, L.tile(fn, scale=0.86))
tile_small = L.svg(100, 100, L.tile(small_mark, scale=1.0, r=9, line=False))
save('icon-tile.svg', tile)
save('icon-tile-small.svg', tile_small)
pngs = {}
for s in [16, 20, 24, 32, 40, 48, 64, 128, 256, 512, 1024]:
    pngs[s] = L.render(tile_small if s <= 24 else tile, s, s)
    pngs[s].save(os.path.join(OUT, f'icon-{s}.png'))
sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
pngs[256].save(os.path.join(OUT, 'EasyFlix-TV.ico'), format='ICO', sizes=[(s, s) for s in sizes],
               append_images=[pngs[s] for s in sizes if s != 256])
L.hero(fn, 'cyan-dot', vis=(0.09, 0.91), gap=56, mark_px=270).save(os.path.join(OUT, 'hero-dark.png'))
# size sheet using the real per-size art
sheet = L.size_sheet(fn, 'tv')
x = 24
for s in [16, 20, 24, 32, 48, 64, 128, 256]:
    for y0 in (0, sheet.size[1] // 2):
        bg = (32, 32, 32) if y0 == 0 else (243, 243, 243)
        sheet.paste(Image.new('RGB', (s, s), bg), (x, y0 + 24 + 256 - s))
        sheet.paste(pngs[s], (x, y0 + 24 + 256 - s), pngs[s])
    x += s + 24
sheet.save(os.path.join(OUT, 'size-sheet.png'))
for n in ['lockup-horizontal', 'lockup-stacked', 'mark-breakout']:
    src = open(os.path.join(OUT, n + '.svg')).read()
    im = L.render(src)
    sc = 1200 / im.size[0]
    im = L.render(src, round(im.size[0] * sc), round(im.size[1] * sc))
    Image.alpha_composite(Image.new('RGBA', im.size, L.C['bg']), im).convert('RGB').save(os.path.join(OUT, n + '.png'))
print(sorted(os.listdir(OUT)))
