"""Atlas podzimních větviček platanu/javoru 2 x 2 (RGBA, 2048 px) s normálami. Použití: python tools/textures/leaves.py --out SLOZKA"""
import argparse, math
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

C, SS = 1024, 2                                  # velikost buňky a převzorkování
PALETTE = [(104, 104, 48), (126, 116, 50), (150, 124, 52), (166, 122, 50), (146, 92, 44), (118, 76, 44), (92, 96, 48), (176, 142, 66)]


def outline(rng):
    """Laločnatý list v jednotkové velikosti: řapík v (0,0), špička v (0,1)."""
    pts = []
    lobes = [(-118, .50), (-62, .80), (0, 1.0), (62, .80), (118, .50)]
    for i, (a, r) in enumerate(lobes):
        a += rng.normal(0, 5); r *= rng.uniform(.9, 1.08)
        for da, k in ((-22, .60), (-15, .80), (-9, .78), (0, 1.0), (9, .78), (15, .80), (22, .60)):
            pts.append((a + da, r * k))
        if i < 4: pts.append((a + 30, r * .42))
    ox, oy = 0, .32
    out = [(0.02, 0.05)] + [(ox + .62 * r * math.sin(math.radians(a)), oy + .66 * r * math.cos(math.radians(a))) for a, r in pts][::-1] + [(-.02, .05)]
    return out, [(ox + .55 * r * math.sin(math.radians(a)), oy + .58 * r * math.cos(math.radians(a))) for a, r in lobes]


def cell(seed):
    rng = np.random.default_rng(seed); n = C * SS
    col = Image.new("RGB", (n, n), (112, 104, 52)); alpha = Image.new("L", (n, n), 0); nrm = Image.new("RGB", (n, n), (128, 128, 255))
    dc, da, dn = ImageDraw.Draw(col), ImageDraw.Draw(alpha), ImageDraw.Draw(nrm)
    twigs = [((.5, 1.0), (.5 + rng.uniform(-.06, .06), .16))]
    for s, t in ((-1, .66), (1, .54), (-1, .40), (1, .30)):
        twigs.append(((.5, t), (.5 + s * rng.uniform(.24, .34), t - rng.uniform(.14, .24))))
    spots = []
    for k, (a, b) in enumerate(twigs):
        w = (11 if k == 0 else 6) * SS
        for d, c in ((dc, (74, 60, 46)), (da, 255)): d.line([a[0] * n, a[1] * n, b[0] * n, b[1] * n], fill=c, width=w)
        for t in np.linspace(.35 if k == 0 else .25, 1, 7 if k == 0 else 5):
            spots.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, math.atan2(b[0] - a[0], a[1] - b[1])))
    rng.shuffle(spots)
    for x, y, base in spots:
        size = rng.uniform(.15, .235) * n; ang = base + rng.uniform(-1.25, 1.25); sq = rng.uniform(.6, 1.0)
        pts, veins = outline(rng)
        def tr(p):
            px, py = p[0] * size * sq, p[1] * size
            return x * n + px * math.cos(ang) + py * math.sin(ang), y * n + px * math.sin(ang) - py * math.cos(ang)
        c = np.array(PALETTE[rng.integers(len(PALETTE))], float) * rng.uniform(.75, 1.12)
        poly = [tr(p) for p in pts]
        dc.polygon(poly, fill=tuple(int(v) for v in np.clip(c, 0, 255))); da.polygon(poly, fill=255)
        tilt = rng.uniform(-1, 1, 2) * 55
        dn.polygon(poly, fill=(int(128 + tilt[0]), int(128 + tilt[1]), 232))
        dc.line(poly + [poly[0]], fill=tuple(int(v) for v in c * .62), width=2 * SS)               # zaschlý okraj
        for _ in range(4):                                                                       # skvrny
            q = tr((rng.uniform(-.3, .3), rng.uniform(.25, .8))); r = rng.uniform(.01, .035) * size
            dc.ellipse([q[0] - r, q[1] - r, q[0] + r, q[1] + r], fill=tuple(int(v) for v in c * .7))
        root = tr((0, .32))
        dc.line([tr((0, -.06)), root], fill=(120, 96, 60), width=3 * SS); da.line([tr((0, -.06)), root], fill=255, width=3 * SS)
        for v in veins: dc.line([root, tr(v)], fill=tuple(int(k) for k in np.clip(c * 1.28, 0, 255)), width=int(1.5 * SS))
    # barva pod průhlednými místy, aby mipmapy neměly tmavý lem
    a = np.asarray(alpha, np.float32) / 255; rgb = np.asarray(col, np.float32)
    bl = lambda m: np.asarray(Image.fromarray(np.clip(m, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(24)), np.float32)
    w = bl(a * 255) / 255
    fill = bl(rgb * a[..., None]) / np.maximum(w, 1e-3)[..., None]
    fill = np.where(w[..., None] > .1, fill, np.array([112, 98, 50], np.float32))
    rgb = rgb * a[..., None] + fill * (1 - a[..., None])
    out = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), a * 255]).astype(np.uint8), "RGBA").resize((C, C), Image.LANCZOS)
    return out, nrm.filter(ImageFilter.GaussianBlur(2 * SS)).resize((C, C), Image.LANCZOS)


if __name__ == "__main__":
    ap = argparse.ArgumentParser(); ap.add_argument("--out", type=Path, required=True); a = ap.parse_args()
    a.out.mkdir(parents=True, exist_ok=True)
    bc, nm = Image.new("RGBA", (2 * C, 2 * C)), Image.new("RGB", (2 * C, 2 * C))
    for i in range(4):
        c, n = cell(40 + i); bc.paste(c, (i % 2 * C, i // 2 * C)); nm.paste(n, (i % 2 * C, i // 2 * C))
    bc.save(a.out / "S_Leaves_BC.png"); nm.save(a.out / "S_Leaves_N.png")
