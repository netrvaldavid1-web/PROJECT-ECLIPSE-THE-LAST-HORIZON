"""Převede fotoskenované CC0 materiály (Poly Haven) na herní textury povrchů.

Výstup pro každý povrch: S_<druh>_BC.jpg (barva), S_<druh>_N.jpg (normály OpenGL),
S_<druh>_M.png (R kovovost, G AO, B výška, A hladkost).
Použití: python tools/textures/surfaces.py --scans SLOZKA_SE_SKENY --out Assets/_Project/Art/Textures/Scans
"""
import argparse, json
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
import numpy as np
from PIL import Image

# druh: (sken, cílová průměrná barva sRGB 0-1, kolik barevnosti skenu ponechat, kontrast, rozlišení)
SURFACES = {
    "Asphalt":         ("asphalt_04", (.31, .31, .32), .5, 1.25, 2048),
    "Pavement":        ("concrete_pavement", (.52, .51, .485), .5, 1.0, 2048),
    "StonePaving":     ("square_concrete_pavers", (.56, .54, .50), .45, 1.0, 2048),
    "Cobble":          ("cobblestone_floor_08", (.44, .43, .41), .8, 1.0, 2048),
    "Courtyard":       ("pavement_04", (.40, .385, .36), .8, 1.0, 2048),
    "QuayConcrete":    ("concrete_floor_worn_001", (.53, .52, .49), 1.0, 1.4, 2048),
    "Roof_Slate":      ("grey_roof_01", (.30, .31, .33), .8, 1.0, 2048),
    "Roof_Terracotta": ("clay_roof_tiles_02", (.50, .30, .22), .65, .9, 1024),
    "Roof_Warehouse":  ("corrugated_iron_02", (.33, .33, .32), 1.0, 1.1, 1024),
    "Roof":            ("concrete_floor_worn_001", (.27, .27, .275), 1.0, 1.2, 1024),
    "Lawn":            ("leafy_grass", (.33, .35, .20), .8, .9, 2048),
    "Planks":          ("weathered_planks", (.44, .39, .33), .9, 1.0, 2048),
    "Corrugated":      ("worn_corrugated_iron", (.50, .51, .51), .8, 1.0, 1024),
    "Bark":            ("bark_platanus", (.46, .43, .37), .9, 1.0, 1024),
}
# zdi: jeden sken, víc barev (wall_colors.json, lineární albedo); normály a maska jsou společné
WALLS = {"Brick": "brick_wall_006", "Stone": "large_sandstone_blocks_01", "Render": "plastered_wall_04", "Panel": "concrete_wall_008"}
W = np.array([.2126, .7152, .0722], np.float32)
to_lin = lambda c: np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
to_srgb = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.clip(c, 0, None) ** (1 / 2.4) - .055)


def load(path, size, mode):
    im = Image.open(path).convert(mode)
    return im if im.size == (size, size) else im.resize((size, size), Image.LANCZOS)


def maps(scans, out, scan, stem, size):
    load(scans / f"{scan}_nor_gl.jpg", size, "RGB").save(out / f"S_{stem}_N.jpg", quality=94, subsampling=0)
    arm = np.asarray(load(scans / f"{scan}_arm.jpg", 1024, "RGB"))
    h = np.asarray(load(scans / f"{scan}_disp.jpg", 1024, "L"), np.float32)
    lo, hi = np.percentile(h, [1, 99])
    h = (np.clip((h - lo) / max(hi - lo, 1), 0, 1) * 255).astype(np.uint8)
    Image.fromarray(np.dstack([arm[..., 2], arm[..., 0], h, 255 - arm[..., 1]]), "RGBA").save(out / f"S_{stem}_M.png")
    return arm


def wall(job):
    kind, scans, out, colors = job
    lin = to_lin(np.asarray(load(scans / f"{WALLS[kind]}_diff.jpg", 2048, "RGB"), np.float32) / 255)
    ratio = lin / lin.mean((0, 1)); lum = ratio.mean(-1, keepdims=True)
    mortar = 0
    if kind == "Brick":                                  # malta si nechá svou barvu, barví se jen cihly
        sat = (lin.max(-1) - lin.min(-1)) / np.maximum(lin.max(-1), 1e-3)
        t = np.clip((sat - .45) / .23, 0, 1); mortar = (1 - t * t * (3 - 2 * t))[..., None]
        ratio = np.clip(.45 * ratio + .55 * lum, .15, 2.4)
    elif kind == "Stone": ratio = np.clip(.5 * ratio + .5 * lum, .2, 2) ** .7
    else: ratio = np.clip(lum, .3, 1.8) ** (1.0 if kind == "Panel" else 1.3)
    for name, rgb in colors.items():
        c = ratio * np.array(rgb, np.float32)
        c = c * (1 - mortar) + np.clip(lum, .5, 1.6) * np.array([.30, .275, .24], np.float32) * mortar
        Image.fromarray((to_srgb(np.clip(c, .003, .85)) * 255 + .5).astype(np.uint8)).save(out / f"S_Wall_{kind}_{name}_BC.jpg", quality=90)
    maps(scans, out, WALLS[kind], f"Wall_{kind}", 2048)
    return f"Wall_{kind}: {len(colors)} barev"


def one(job):
    kind, scans, out = job
    scan, target, chroma, contrast, size = SURFACES[kind]
    lin = to_lin(np.asarray(load(scans / f"{scan}_diff.jpg", size, "RGB"), np.float32) / 255)
    ratio = lin / lin.mean((0, 1))                       # odchylky od průměru, barva se nastaví zvlášť
    lum = (ratio @ W)[..., None]
    ratio = np.clip(lum + (ratio - lum) * chroma, .02, None) ** contrast
    bc = to_srgb(np.clip(ratio / ratio.mean((0, 1)) * to_lin(np.array(target, np.float32)), .003, .85))
    Image.fromarray((bc * 255 + .5).astype(np.uint8)).save(out / f"S_{kind}_BC.jpg", quality=92, subsampling=0)
    arm = maps(scans, out, scan, kind, size)
    return f"{kind}: drsnost {arm[..., 1].mean() / 255:.2f}, kov {arm[..., 2].mean() / 255:.2f}"


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--scans", type=Path, required=True); ap.add_argument("--out", type=Path, required=True)
    a = ap.parse_args(); a.out.mkdir(parents=True, exist_ok=True)
    with ProcessPoolExecutor(5) as ex:
        palette = json.loads((Path(__file__).parent / "wall_colors.json").read_text())
        walls = ex.map(wall, [(k, a.scans, a.out, c) for k, c in palette.items()])
        for line in ex.map(one, [(k, a.scans, a.out) for k in SURFACES]): print(line)
        for line in walls: print(line)
