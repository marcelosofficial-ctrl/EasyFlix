"""Round 5: the EasyFlix title is projected out of the CRT onto an invisible floor in front of it.

Geometry (world units = mark units, y up, z toward the back of the set; the glass is the plane z = 0):
- The floor is y = 0 (the plinth's underside). The title is a rectangle on the floor in front of the TV, upright for
  the viewer: caps toward the TV, baseline toward the camera.
- The light comes from an apex inside the tube (APEX, behind the glass). Each ray from the apex to a corner of the
  title rectangle crosses the glass; those four crossings are the exit window on the glass. The cone is the solid
  between the exit window and the title rectangle.
- A pinhole camera (CAM, pitched down) looks at the set. The floor maps to the frame by a homography, which is how
  the flat title texture is laid on the floor (PIL perspective warp here, matrix3d on the web, Viewport3D in WPF).
Look: the cyberpunk spectrum across the letters, CRT scanlines in the projected light, lateral chromatic aberration
(R, G and B land at slightly different sizes), gate weave, soft focus and grain: an old projector fed by a CRT.
The title, the cone, the glass and the room light are all driven by one screen brightness, so they stay in sync.

Tanker (ITF Free Font License) is used only to draw the logo. The font file is NOT in the repo: set TANKER_OTF to a
local copy to rebuild. Outputs are outlines and images, which that licence allows for logos and wordmarks.
Writes ../logo/final-crt-stand/title/ (wordmark outlines, texture, projection.json) and the hero image.
"""
import json, math, os, random
import numpy as np
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.boundsPen import BoundsPen
from fontTools.ttLib import TTFont
from PIL import Image, ImageChops, ImageDraw, ImageFilter
import make_logos as L
import make_stand as M
import make_storyboard as S

W, H = S.W, S.H
OUT = os.path.join(M.OUT, 'title')
TANKER = os.environ.get('TANKER_OTF', '/tmp/tanker.Z1Vq/Tanker_Complete/Fonts/OTF/Tanker-Regular.otf')
SPEC = [(0x35, 0xD3, 0xFF), (0x3D, 0x7B, 0xFF), (0x7B, 0x6C, 0xFF), (0xB1, 0x4D, 0xFF), (0xFF, 0x4F, 0xD8), (0xFF, 0x2E, 0x88), (0xFF, 0xB2, 0x3E)]

# ---- the scene (world units = mark units) ----
CAM = dict(pos=(0.0, 92.0, -235.0), pitch=13.0, f=760.0, cx=W / 2, cy=H / 2 - 40)
TITLE = dict(x0=-58.0, x1=58.0, z_far=-22.0, z_near=-96.0)      # the title rectangle on the floor
SX, SY, SW, SH, SR = M.screen_rect()
GLASS = dict(x0=SX - 50, x1=SX + SW - 50, y0=M.FLOOR - (SY + SH), y1=M.FLOOR - SY)   # world rect of the glass
APEX = (0.0, GLASS['y1'] - 4.0, 16.0)                             # inside the tube, behind the upper glass


def to_world(mx, my):
    return mx - 50.0, M.FLOOR - my, 0.0


def project(p):
    (cx_, cy_, cz), th = CAM['pos'], math.radians(CAM['pitch'])
    dx, dy, dz = p[0] - cx_, p[1] - cy_, p[2] - cz
    y2 = dy * math.cos(th) + dz * math.sin(th)
    z2 = -dy * math.sin(th) + dz * math.cos(th)
    return CAM['cx'] + CAM['f'] * dx / z2, CAM['cy'] - CAM['f'] * y2 / z2


def title_corners():
    """Floor corners in texture order: top-left, top-right, bottom-right, bottom-left (caps far, baseline near)."""
    t = TITLE
    return [(t['x0'], 0.0, t['z_far']), (t['x1'], 0.0, t['z_far']), (t['x1'], 0.0, t['z_near']), (t['x0'], 0.0, t['z_near'])]


def exit_point(p):
    """Where the ray from the apex to p crosses the glass plane z = 0."""
    t = APEX[2] / (APEX[2] - p[2])
    return APEX[0] + t * (p[0] - APEX[0]), APEX[1] + t * (p[1] - APEX[1]), 0.0


def tv_affine():
    """2D placement of the 100x100 mark box (the TV stands at z = 0, nearly facing the camera)."""
    a, b = project(to_world(0, 0)), project(to_world(100, 100))
    return a[0], a[1], (b[0] - a[0]) / 100, (b[1] - a[1]) / 100


def homography(src, dst):
    """3x3 H with dst ~ H @ src for 4 point pairs."""
    A, B = [], []
    for (x, y), (u, v) in zip(src, dst):
        A += [[x, y, 1, 0, 0, 0, -u * x, -u * y], [0, 0, 0, x, y, 1, -v * x, -v * y]]
        B += [u, v]
    h = np.linalg.solve(np.array(A, float), np.array(B, float))
    return np.append(h, 1).reshape(3, 3)


# ---- the title texture ----
def tanker_paths(size=400.0, tracking=0.02):
    f = TTFont(TANKER)
    gs, cmap, hmtx = f.getGlyphSet(), f.getBestCmap(), f['hmtx']
    sc = size / f['head'].unitsPerEm
    x, parts, ymin, ymax = 0.0, [], 1e9, -1e9
    for ch in 'EASYFLIX':
        g = cmap[ord(ch)]
        pen = SVGPathPen(gs)
        gs[g].draw(TransformPen(pen, (sc, 0, 0, -sc, x, 0)))
        parts.append(pen.getCommands())
        bp = BoundsPen(gs); gs[g].draw(bp)
        ymin, ymax = min(ymin, bp.bounds[1] * sc), max(ymax, bp.bounds[3] * sc)
        x += hmtx[g][0] * sc + tracking * size
    return parts, x - tracking * size, ymax, ymin


def wordmark_svg(fill='#F8FAFF'):
    parts, w, top, bot = tanker_paths()
    return L.svg(round(w), round(top - bot), f'<g transform="translate(0,{top:.1f})">' + ''.join(
        f'<path d="{d}" fill="{fill}"/>' for d in parts) + '</g>')


TEX_W = 2048


def title_texture():
    """Flat, upright title as an RGB image: spectrum across the letters, a white-hot core, CRT scanlines."""
    parts, w, top, bot = tanker_paths()
    pad = 0.06
    k = TEX_W * (1 - 2 * pad) / w
    tw, th = TEX_W, int((top - bot) * k * 1.3)
    body = f'<g transform="translate({TEX_W * pad:.1f},{(th - (top - bot) * k) / 2 + top * k:.1f}) scale({k:.4f})">' + ''.join(
        f'<path d="{d}" fill="#fff"/>' for d in parts) + '</g>'
    mask = L.render(L.svg(tw, th, body), tw, th).split()[3]
    x = np.linspace(0, len(SPEC) - 1, tw)
    i0 = np.clip(x.astype(int), 0, len(SPEC) - 2); fr = (x - i0)[:, None]
    grad = (np.array(SPEC)[i0] * (1 - fr) + np.array(SPEC)[i0 + 1] * fr)
    grad = grad * 0.86 + 255 * 0.14                                   # a hot white core in every letter
    rgb = np.repeat(grad[None, :, :], th, 0)
    rows = np.ones(th); rows[np.arange(th) % 14 >= 10] = 0.42          # CRT raster lines carried by the light
    a = np.asarray(mask.filter(ImageFilter.GaussianBlur(1.6)), float) / 255 * rows[:, None]
    return Image.fromarray(np.clip(rgb * a[:, :, None], 0, 255).astype('uint8')), mask


def warp(img, dst):
    """Lay a flat image on the floor quad dst (screen points, texture order)."""
    w, h = img.size
    Hm = homography(dst, [(0, 0), (w, 0), (w, h), (0, h)])            # PIL wants output -> input
    c = (Hm / Hm[2, 2]).flatten()[:8]
    return img.transform((W, H), Image.PERSPECTIVE, tuple(c), Image.BICUBIC)


def scaled(quad, s):
    cx, cy = sum(p[0] for p in quad) / 4, sum(p[1] for p in quad) / 4
    return [(cx + (p[0] - cx) * s, cy + (p[1] - cy) * s) for p in quad]


_TEX = None


def projected_title(bright, reveal=1.0, ca=0.04, weave=(0, 0), colour=(150, 110, 255), seed=0):
    """The title on the floor with lateral chromatic aberration, a light frame around it, bloom and grain.
    reveal 0..1 scans the light in from the far edge (caps) to the near edge, like a raster reaching the floor."""
    global _TEX
    if _TEX is None:
        _TEX = title_texture()
    tex, _ = _TEX
    if bright <= 0 or reveal <= 0:
        return Image.new('RGB', (W, H))
    tw, th = tex.size
    if reveal < 1:
        m = Image.new('L', (tw, th), 0)
        ImageDraw.Draw(m).rectangle([0, 0, tw, int(th * reveal)], fill=255)
        tex = ImageChops.multiply(tex, Image.merge('RGB', [m.filter(ImageFilter.GaussianBlur(18))] * 3))
    quad = [project(p) for p in title_corners()]
    quad = [(x + weave[0], y + weave[1]) for x, y in quad]
    r, g, b = tex.split()
    # lateral chromatic aberration: each colour lands at a slightly different size, as through a cheap lens
    chans = [warp(Image.merge('RGB', [c, c, c]), scaled(quad, s)).split()[0] for c, s in ((r, 1 + ca), (g, 1.0), (b, 1 - ca))]
    title = Image.merge('RGB', chans)
    # the lit frame of the projector on the floor, faint, with a hot spot in the middle (vignette)
    fr = Image.new('L', (tw, th), 0)
    ImageDraw.Draw(fr).rectangle([-tw * 0.02, -th * 0.15, tw * 1.02, th * 1.15], fill=24)
    vig = Image.new('L', (tw, th), 0)
    ImageDraw.Draw(vig).ellipse([-tw * 0.2, -th * 0.9, tw * 1.2, th * 1.9], fill=255)
    fr = ImageChops.multiply(fr, vig.filter(ImageFilter.GaussianBlur(160)))
    frame = S.tint(warp(fr.convert('RGB'), scaled(quad, 1.04)).convert('L').filter(ImageFilter.GaussianBlur(6)), colour)
    out = ImageChops.add(title, frame)
    out = ImageChops.screen(out, out.filter(ImageFilter.GaussianBlur(14)).point(lambda v: int(v * 0.8)))   # bloom
    rnd = np.random.default_rng(seed).normal(0, 9, (H, W, 1))                                           # grain
    arr = np.asarray(out, float)
    arr = np.clip((arr + rnd * (arr.max(axis=2, keepdims=True) > 40)) * bright, 0, 255)
    return Image.fromarray(arr.astype('uint8'))


def cone(bright, colour=(150, 110, 255), reveal=1.0, seed=1):
    """The beam: the solid between the exit window on the glass and the title rectangle, brightest at the glass,
    with dust in it. Returns RGB light to add."""
    if bright <= 0 or reveal <= 0:
        return Image.new('RGB', (W, H))
    corners = title_corners()
    if reveal < 1:   # while the raster reaches the floor, the beam only reaches part of the way
        corners = [(x, y, z if i < 2 else corners[0][2] + (z - corners[0][2]) * reveal) for i, (x, y, z) in enumerate(corners)]
    floor = [project(p) for p in corners]
    exitw = [project(exit_point(p)) for p in corners]
    m = Image.new('L', (W, H), 0)
    d = ImageDraw.Draw(m)
    d.polygon([exitw[0], exitw[1], exitw[2], exitw[3]], fill=255)
    d.polygon([exitw[3], exitw[2], floor[2], floor[3]], fill=170)
    d.polygon([exitw[0], exitw[1], floor[1], floor[0]], fill=120)
    d.polygon([exitw[0], exitw[3], floor[3], floor[0]], fill=120)
    d.polygon([exitw[1], exitw[2], floor[2], floor[1]], fill=120)
    ys = np.linspace(0, 1, H)[:, None]
    y0, y1 = min(p[1] for p in exitw), max(p[1] for p in floor)
    fall = np.clip(1 - (np.arange(H) - y0) / max(1, y1 - y0) * 0.7, 0.25, 1)[:, None]
    a = np.asarray(m.filter(ImageFilter.GaussianBlur(10)), float) * fall
    rnd = random.Random(seed)
    dust = Image.new('L', (W, H), 0)
    dd = ImageDraw.Draw(dust)
    for _ in range(170):
        t, s = rnd.random(), rnd.random()
        top = (exitw[0][0] + (exitw[1][0] - exitw[0][0]) * s, exitw[0][1] + (exitw[1][1] - exitw[0][1]) * s)
        bot = (floor[3][0] + (floor[2][0] - floor[3][0]) * s, floor[3][1] + (floor[2][1] - floor[3][1]) * s)
        x, y = top[0] + (bot[0] - top[0]) * t, top[1] + (bot[1] - top[1]) * t
        rr = rnd.choice((0.8, 1.0, 1.4))
        dd.ellipse([x - rr, y - rr, x + rr, y + rr], fill=rnd.randrange(90, 220))
    rays = Image.new('L', (W, H), 0)
    dr = ImageDraw.Draw(rays)
    for e, f in zip(exitw, floor):   # the four edge rays of the cone
        dr.line([e, f], fill=70, width=2)
    dust = ImageChops.add(dust, rays.filter(ImageFilter.GaussianBlur(2)))
    a = np.clip(a * 0.62 + np.asarray(dust.filter(ImageFilter.GaussianBlur(0.6)), float) * 0.6, 0, 255) * bright
    return S.tint(Image.fromarray(a.astype('uint8')), colour)


def geometry():
    corners = title_corners()
    floor = [project(p) for p in corners]
    exitw = [exit_point(p) for p in corners]
    tex_w, tex_h = title_texture()[0].size
    Hm = homography([(0, 0), (tex_w, 0), (tex_w, tex_h), (0, tex_h)], floor)
    Hn = Hm / Hm[2, 2]
    css = [Hn[0, 0], Hn[1, 0], 0, Hn[2, 0], Hn[0, 1], Hn[1, 1], 0, Hn[2, 1], 0, 0, 1, 0, Hn[0, 2], Hn[1, 2], 0, Hn[2, 2]]
    fov = math.degrees(2 * math.atan(H / 2 / CAM['f']))
    for e in exitw:   # the rays must leave through the glass
        assert GLASS['x0'] < e[0] < GLASS['x1'] and GLASS['y0'] < e[1] < GLASS['y1'], e
    return {
        'units': 'mark units (the 100x100 mark box), world y up, z toward the back; glass plane z = 0; floor y = 0 is mark y 83',
        'frame': [W, H], 'camera': {**CAM, 'vertical_fov_deg': round(fov, 3), 'note': 'pinhole, pitched down by pitch degrees, looking toward +z'},
        'glass_world': GLASS, 'apex_world': APEX, 'title_floor_rect': TITLE,
        'title_floor_corners_world': corners, 'exit_window_on_glass_world': exitw,
        'title_quad_screen_px': [[round(x, 2), round(y, 2)] for x, y in floor],
        'tv_mark_box_screen': dict(zip(('x', 'y', 'scale_x', 'scale_y'), [round(v, 3) for v in tv_affine()])),
        'texture_px': [tex_w, tex_h],
        'css_matrix3d_texture_to_frame': [round(v, 9) for v in css],
        'how': 'WPF: Viewport3D with this camera and a floor quad, or pre-warp the title texture with the homography. Web: an element of texture_px size with transform-origin 0 0 and transform: matrix3d(...), scaled with the stage.',
    }


def main():
    os.makedirs(OUT, exist_ok=True)
    open(os.path.join(OUT, 'wordmark-tanker.svg'), 'w').write(wordmark_svg())
    tex, mask = title_texture()
    tex.save(os.path.join(OUT, 'title-texture.png'))
    g = geometry()
    json.dump(g, open(os.path.join(OUT, 'projection.json'), 'w'), indent=1)
    # self-check: the homography puts the texture corners on the projected floor corners
    Hm = np.array(g['css_matrix3d_texture_to_frame']).reshape(4, 4).T[[0, 1, 3]][:, [0, 1, 3]]
    tw, th = g['texture_px']
    for (x, y), q in zip([(0, 0), (tw, 0), (tw, th), (0, th)], g['title_quad_screen_px']):
        u, v, w_ = Hm @ np.array([x, y, 1.0])
        assert abs(u / w_ - q[0]) < 0.05 and abs(v / w_ - q[1]) < 0.05
    print('ok projection', g['title_quad_screen_px'], g['tv_mark_box_screen'])


if __name__ == '__main__':
    main()
