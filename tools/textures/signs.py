#!/usr/bin/env python3
"""Deterministic Aurelia 2034 shop-fascia atlas (BC + MS).

One 4096x2048 sheet, 3 columns by 8 rows. Board colour fills every cell.
"""

import argparse
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ATLAS_W = 4096
ATLAS_H = 2048
COLS = 3
ROWS = 8
SEED = 2034

# title, subtitle, style. Categories follow the brief, in order.
SIGNS = [
    ("FENN BAKERY", None, "timber"),
    ("BRINE & GILL", "Fresh fish daily", "modern"),
    ("QUAY CHANDLER", None, "brass"),
    ("THE COPPER BUOY", None, "enamel"),
    ("WHITEWAKE LAUNDRY", None, "timber"),
    ("REED & BLOOM", "Cut flowers", "modern"),
    ("ORR CHEMIST", None, "brass"),
    ("KEEL BOOKS", None, "enamel"),
    ("SPOKE REPAIR", None, "timber"),
    ("HEMM TAILOR", "est. 1961", "modern"),
    ("HARBOUR CAFE", None, "brass"),
    ("HINGE & BOLT", None, "enamel"),
    ("CROPP BARBER", None, "timber"),
    ("SACK & BARREL", "Provisions", "modern"),
    ("AMBER TEA ROOM", None, "brass"),
    ("QUAY OPTICIAN", None, "enamel"),
    ("WARD LOCKSMITH", None, "timber"),
    ("PLATEN PRINTERS", "est. 1988", "modern"),
    ("VALVE RADIO", None, "brass"),
    ("TARN ANTIQUES", None, "enamel"),
    ("SOLE REPAIR", None, "timber"),
    ("MARROW BUTCHER", "est. 1952", "modern"),
    ("QUAY STATIONER", None, "brass"),
    ("BRIAR TOBACCO", None, "enamel"),
]

# Muted, aged board / letter pairs (sRGB bytes). Six of each style.
PALETTES = {
    "timber": [
        ((118, 96, 74), (214, 198, 168)),
        ((86, 98, 92), (206, 198, 176)),
        ((128, 84, 70), (222, 206, 182)),
        ((166, 154, 134), (64, 50, 42)),
        ((74, 86, 102), (198, 192, 176)),
        ((102, 78, 60), (210, 196, 170)),
    ],
    "brass": [
        ((32, 34, 32), (166, 136, 78)),
        ((28, 30, 36), (154, 126, 70)),
        ((40, 32, 28), (172, 142, 84)),
        ((24, 26, 28), (160, 132, 74)),
        ((36, 30, 26), (148, 120, 66)),
        ((30, 28, 26), (176, 146, 86)),
    ],
    "enamel": [
        ((36, 70, 86), (220, 214, 196)),
        ((196, 188, 168), (36, 64, 78)),
        ((28, 72, 64), (214, 210, 190)),
        ((140, 78, 70), (224, 214, 196)),
        ((48, 58, 72), (210, 204, 186)),
        ((188, 176, 150), (48, 62, 54)),
    ],
    "modern": [
        ((92, 102, 104), (214, 210, 198)),
        ((108, 112, 96), (48, 52, 44)),
        ((120, 100, 90), (230, 222, 208)),
        ((78, 84, 78), (206, 200, 184)),
        ((140, 136, 128), (52, 50, 46)),
        ((96, 78, 74), (216, 206, 192)),
    ],
}

# Preferred OFL family / file-name fragments, most specific first.
STYLE_HINTS = {
    "timber": [
        "caveat",
        "patrick hand",
        "amatic",
        "permanent marker",
        "rock salt",
        "homemade",
        "kalam",
        "merriweather",
        "libre baskerville",
        "source serif",
        "spectral",
        "crimson",
        "serif",
    ],
    "brass": [
        "cinzel",
        "cormorant",
        "playfair",
        "eb garamond",
        "garamond",
        "im fell",
        "cardo",
        "libre baskerville",
        "spectral",
        "crimson",
        "serif",
    ],
    "enamel": [
        "oswald",
        "bebas",
        "anton",
        "archivo black",
        "fjalla",
        "barlow condensed",
        "roboto condensed",
        "archivo",
        "condensed",
        "sans",
    ],
    "modern": [
        "inter",
        "source sans",
        "ibm plex sans",
        "lato",
        "nunito",
        "carlito",
        "roboto",
        "work sans",
        "barlow",
        "karla",
        "sans",
    ],
}

RESAMPLE = getattr(getattr(Image, "Resampling", Image), "LANCZOS")

def _u8_to_f(rgb):
    return np.asarray(rgb, dtype=np.float32) / 255.0

def hint_match(blob, hint):
    b = blob.lower()
    h = hint.lower()
    if h == "serif":
        return ("serif" in b) and ("sans" not in b)
    return h in b

def collect_fonts(inputs):
    paths = []
    for raw in inputs:
        if os.path.isdir(raw):
            for root, _dirs, files in os.walk(raw):
                for name in files:
                    if name.lower().endswith(".ttf"):
                        paths.append(os.path.join(root, name))
        elif os.path.isfile(raw) and raw.lower().endswith(".ttf"):
            paths.append(raw)
    paths = sorted(set(paths), key=lambda p: (os.path.basename(p).lower(), p.lower()))
    catalog = []
    for path in paths:
        try:
            font = ImageFont.truetype(path, 32)
            family, style = font.getname()
        except Exception:
            continue
        blob = "{} {} {}".format(family, style, os.path.basename(path))
        catalog.append((blob, path))
    return catalog

def pick_font(catalog, style, index):
    hints = list(STYLE_HINTS[style])
    tail = hints[-1:]
    body = hints[:-1]
    rot = index % len(body)
    ordered = body[rot:] + body[:rot] + tail
    for hint in ordered:
        hits = [path for blob, path in catalog if hint_match(blob, hint)]
        if hits:
            return hits[0]
    return catalog[index % len(catalog)][1]

def measure(font, text):
    if hasattr(font, "getbbox"):
        bb = font.getbbox(text)
        return bb[2] - bb[0], bb[3] - bb[1], bb
    w, h = font.getsize(text)
    return w, h, (0, 0, w, h)

def fit_font(path, text, target_cap, max_w, max_h):
    """Largest size whose cap-height is near the target and whose ink fits."""
    target_cap = max(8, int(target_cap))
    max_h = max(8, int(max_h))
    max_w = max(8, int(max_w))
    lo, hi = 6, max(24, target_cap * 5)
    best = None
    while lo <= hi:
        mid = (lo + hi) // 2
        font = ImageFont.truetype(path, mid)
        _rw, ref_h, _rb = measure(font, "H")
        tw, th, _bb = measure(font, text)
        if ref_h <= target_cap and tw <= max_w and th <= max_h:
            best = font
            lo = mid + 1
        else:
            hi = mid - 1
    if best is not None:
        return best
    font = ImageFont.truetype(path, 6)
    for size in range(max(6, hi), 5, -1):
        font = ImageFont.truetype(path, size)
        tw, th, _bb = measure(font, text)
        if tw <= max_w and th <= max_h:
            return font
    return font

def raster_text(font, text):
    """Ink mask of the whole string so the font's own kerning is kept."""
    _tw, _th, bb = measure(font, text)
    pad = 2
    width = max(1, bb[2] - bb[0] + pad * 2)
    height = max(1, bb[3] - bb[1] + pad * 2)
    image = Image.new("L", (width, height), 0)
    ImageDraw.Draw(image).text((pad - bb[0], pad - bb[1]), text, font=font, fill=255)
    arr = np.asarray(image, dtype=np.float32) / 255.0
    ys, xs = np.nonzero(arr > (1.0 / 255.0))
    if ys.size == 0:
        return arr
    return arr[ys.min() : ys.max() + 1, xs.min() : xs.max() + 1]

def scale_mask(arr, max_w, max_h):
    h, w = arr.shape
    if w <= max_w and h <= max_h:
        return arr
    scale = min(max_w / float(w), max_h / float(h))
    nw = max(1, int(round(w * scale)))
    nh = max(1, int(round(h * scale)))
    image = Image.fromarray(np.clip(np.rint(arr * 255.0), 0, 255).astype(np.uint8), "L")
    image = image.resize((nw, nh), RESAMPLE)
    return np.asarray(image, dtype=np.float32) / 255.0

def paste_center(canvas, sprite, cx, cy):
    sh, sw = sprite.shape
    h, w = canvas.shape
    x = int(round(cx - sw / 2.0))
    y = int(round(cy - sh / 2.0))
    x0 = max(0, x)
    y0 = max(0, y)
    x1 = min(w, x + sw)
    y1 = min(h, y + sh)
    if x0 >= x1 or y0 >= y1:
        return
    sx0 = x0 - x
    sy0 = y0 - y
    src = sprite[sy0 : sy0 + (y1 - y0), sx0 : sx0 + (x1 - x0)]
    dst = canvas[y0:y1, x0:x1]
    canvas[y0:y1, x0:x1] = np.maximum(dst, src)

def shift_mask(mask, dx, dy):
    out = np.zeros_like(mask)
    h, w = mask.shape
    src_y0 = max(0, -dy)
    src_y1 = min(h, h - dy)
    src_x0 = max(0, -dx)
    src_x1 = min(w, w - dx)
    if src_y1 <= src_y0 or src_x1 <= src_x0:
        return out
    dst_y0 = max(0, dy)
    dst_x0 = max(0, dx)
    out[dst_y0 : dst_y0 + (src_y1 - src_y0), dst_x0 : dst_x0 + (src_x1 - src_x0)] = mask[
        src_y0:src_y1, src_x0:src_x1
    ]
    return out

def blend(dst, color, alpha):
    a = alpha[..., None]
    col = np.asarray(color, dtype=np.float32).reshape(1, 1, 3)
    dst *= 1.0 - a
    dst += col * a

def over_scalar(dst, value, alpha):
    dst *= 1.0 - alpha
    dst += np.float32(value) * alpha

def wood_grain(h, w, rng, strength):
    ys = np.arange(h, dtype=np.float32)[:, None]
    xs = np.arange(w, dtype=np.float32)[None, :]
    f1 = np.float32(rng.uniform(0.55, 1.15))
    f2 = np.float32(rng.uniform(2.6, 4.4))
    p1 = np.float32(rng.uniform(0.0, 6.28))
    p2 = np.float32(rng.uniform(0.0, 6.28))
    warp = np.sin(xs * np.float32(rng.uniform(0.008, 0.035)) + np.float32(rng.uniform(0.0, 3.0)))
    coarse = np.sin(ys * f1 + warp * np.float32(1.4) + p1)
    fine = np.sin(ys * f2 + warp * np.float32(2.1) + p2)
    wobble = rng.randn(w).astype(np.float32)
    wobble = np.convolve(wobble, np.array([0.25, 0.5, 0.25], dtype=np.float32), mode="same")
    grain = (0.62 * coarse + 0.38 * fine) * (0.78 + 0.22 * wobble[None, :])
    return grain * np.float32(strength)

def fade_field(h, w, rng):
    sh = max(3, h // 36)
    sw = max(6, w // 48)
    small = rng.rand(sh, sw).astype(np.float32)
    image = Image.fromarray(np.clip(np.rint(small * 255.0), 0, 255).astype(np.uint8), "L")
    image = image.resize((w, h), RESAMPLE)
    fade = np.asarray(image, dtype=np.float32) / 255.0
    return 0.91 + 0.09 * fade

def top_dirt(h, w, rng):
    """Patchy grime, heavier in steps toward the top edge. Not a smooth ramp."""
    cols = rng.rand(w).astype(np.float32)
    cols = np.convolve(cols, np.array([0.15, 0.2, 0.3, 0.2, 0.15], dtype=np.float32), mode="same")
    rows = rng.rand(h).astype(np.float32)
    rows = np.convolve(rows, np.ones(11, dtype=np.float32) / 11.0, mode="same")
    bands = np.empty(h, dtype=np.float32)
    c1 = max(2, int(h * 0.07))
    c2 = max(c1 + 1, int(h * 0.20))
    bands[:c1] = 1.0
    bands[c1:c2] = 0.42
    bands[c2:] = 0.10
    grit = bands[:, None] * (0.40 + 0.60 * cols[None, :]) * (0.62 + 0.38 * rows[:, None])
    return np.clip(grit, 0.0, 1.0)

def add_drips(rgb, smooth, rng):
    h, w, _ = rgb.shape
    yy = np.arange(h, dtype=np.float32)[:, None]
    xx = np.arange(w, dtype=np.float32)[None, :]
    acc = np.zeros((h, w), dtype=np.float32)
    for _ in range(4):
        cx = np.float32(rng.uniform(0.0, w))
        length = np.float32(rng.uniform(h * 0.12, h * 0.48))
        width = np.float32(rng.uniform(0.8, 2.4))
        phase = np.float32(rng.uniform(0.0, 6.28))
        freq = np.float32(rng.uniform(0.25, 0.7))
        streak = np.exp(-0.5 * ((xx - cx) / width) ** 2)
        fade = np.clip(1.0 - (yy / length), 0.0, 1.0) ** 1.5
        brk = 0.70 + 0.30 * np.sin(yy * freq + phase)
        acc += streak * fade * brk * np.float32(rng.uniform(0.25, 0.7))
    acc = np.clip(acc, 0.0, 1.0)
    rgb *= 1.0 - acc[..., None] * np.float32(0.10)
    smooth *= 1.0 - acc * np.float32(0.06)

def paint_chips(rgb, metal, smooth, rng, style):
    h, w, _ = rgb.shape
    if style == "timber":
        n = 16
        col = np.array([0.48, 0.38, 0.28], dtype=np.float32)
        met, smo = 0.0, 0.16
    elif style == "brass":
        n = 8
        col = np.array([0.22, 0.20, 0.17], dtype=np.float32)
        met, smo = 0.04, 0.20
    elif style == "enamel":
        n = 12
        col = np.array([0.55, 0.50, 0.42], dtype=np.float32)
        met, smo = 0.28, 0.30
    else:
        n = 7
        col = np.array([0.28, 0.27, 0.24], dtype=np.float32)
        met, smo = 0.0, 0.22
    yy, xx = np.ogrid[:h, :w]
    edge_y = max(3, h // 12)
    edge_x = max(3, w // 28)
    for _ in range(n):
        if rng.rand() < 0.78:
            side = int(rng.randint(0, 4))
            if side == 0:
                cx = int(rng.randint(0, w))
                cy = int(rng.randint(0, edge_y))
            elif side == 1:
                cx = int(rng.randint(0, w))
                cy = int(rng.randint(h - edge_y, h))
            elif side == 2:
                cx = int(rng.randint(0, edge_x))
                cy = int(rng.randint(0, h))
            else:
                cx = int(rng.randint(w - edge_x, w))
                cy = int(rng.randint(0, h))
        else:
            cx = int(rng.randint(0, w))
            cy = int(rng.randint(0, h))
        rw = float(rng.randint(2, 8))
        rh = float(rng.randint(2, 5))
        mask = ((xx - cx) / rw) ** 2 + ((yy - cy) / rh) ** 2 <= 1.0
        rgb[mask] = col
        metal[mask] = met
        smooth[mask] = smo

def border_mask(h, w, inset, thickness):
    mask = np.zeros((h, w), dtype=np.float32)
    y1 = min(h, inset + thickness)
    y2 = max(0, h - inset - thickness)
    x1 = min(w, inset + thickness)
    x2 = max(0, w - inset - thickness)
    mask[inset:y1, inset : w - inset] = 1.0
    mask[y2 : h - inset, inset : w - inset] = 1.0
    mask[inset : h - inset, inset:x1] = 1.0
    mask[inset : h - inset, x2 : w - inset] = 1.0
    return mask

def line_sprite(path, text, target_cap, max_w, max_h):
    font = fit_font(path, text, target_cap, max_w, max_h)
    sprite = raster_text(font, text)
    return scale_mask(sprite, max_w, max_h)

def layout_sprites(path, title, subtitle, cell_w, cell_h):
    margin_x = max(8, int(round(cell_w * 0.04)))
    margin_y = max(4, int(round(cell_h * 0.04)))
    max_w = cell_w - 2 * margin_x
    max_h = cell_h - 2 * margin_y
    target = int(round(cell_h * 0.45))
    sub_target = int(round(cell_h * 0.12)) if subtitle else 0
    gap = max(3, int(round(cell_h * 0.03))) if subtitle else 0
    main = None
    sub = None
    for _ in range(10):
        main = line_sprite(path, title, target, max_w, max_h)
        sub = line_sprite(path, subtitle, sub_target, max_w, max_h) if subtitle else None
        total_h = main.shape[0] + (gap + sub.shape[0] if sub is not None else 0)
        if main.shape[1] <= max_w and total_h <= max_h:
            break
        target = max(8, int(target * 0.90))
        sub_target = max(8, int(sub_target * 0.90)) if subtitle else 0
        gap = max(2, int(gap * 0.90)) if subtitle else 0
    return main, sub, gap

def render_cell(index, font_path):
    title, subtitle, style = SIGNS[index]
    board_u, letter_u = PALETTES[style][index // 4]
    board = _u8_to_f(board_u)
    letter = _u8_to_f(letter_u)
    col = index % COLS
    row = index // COLS
    x0 = col * ATLAS_W // COLS
    x1 = (col + 1) * ATLAS_W // COLS
    y0 = row * ATLAS_H // ROWS
    y1 = (row + 1) * ATLAS_H // ROWS
    w = x1 - x0
    h = y1 - y0

    rng = np.random.RandomState(SEED * 10007 + index * 9176 + 11)
    rgb = np.empty((h, w, 3), dtype=np.float32)
    rgb[:] = board

    if style == "timber":
        g_strength = 0.045
        metal0, smooth0 = 0.0, 0.20
        metal_l, smooth_l = 0.0, 0.34
    elif style == "brass":
        g_strength = 0.018
        metal0, smooth0 = 0.0, 0.22
        metal_l, smooth_l = 0.95, 0.78
    elif style == "enamel":
        g_strength = 0.010
        metal0, smooth0 = 0.0, 0.62
        metal_l, smooth_l = 0.0, 0.70
    else:
        g_strength = 0.012
        metal0, smooth0 = 0.0, 0.36
        metal_l, smooth_l = 0.0, 0.42

    grain = wood_grain(h, w, rng, g_strength)
    rgb *= 1.0 + grain[..., None]
    rgb *= fade_field(h, w, rng)[..., None]

    metal = np.full((h, w), np.float32(metal0), dtype=np.float32)
    smooth = np.full((h, w), np.float32(smooth0), dtype=np.float32)
    smooth = np.clip(smooth + grain * np.float32(0.025), 0.0, 1.0)

    main, sub, gap = layout_sprites(font_path, title, subtitle, w, h)
    total_h = main.shape[0] + (gap + sub.shape[0] if sub is not None else 0)
    top = (h - total_h) / 2.0
    cx = w / 2.0
    letters = np.zeros((h, w), dtype=np.float32)
    paste_center(letters, main, cx, top + main.shape[0] / 2.0)
    if sub is not None:
        sub_cy = top + main.shape[0] + gap + sub.shape[0] / 2.0
        sub_mask = np.zeros((h, w), dtype=np.float32)
        paste_center(sub_mask, sub, cx, sub_cy)
        # Subtitle is the same paint, slightly pulled toward the board.
        sub_col = letter * np.float32(0.78) + board * np.float32(0.22)
        blend(rgb, sub_col, sub_mask * np.float32(0.96))
        over_scalar(metal, metal_l, sub_mask * np.float32(0.96))
        over_scalar(smooth, smooth_l, sub_mask * np.float32(0.96))
        letters = np.maximum(letters, sub_mask)

    if style == "timber":
        inset = max(6, h // 22)
        thickness = max(2, h // 80)
        edge = border_mask(h, w, inset, thickness)
        border_col = letter * np.float32(0.82) + board * np.float32(0.18)
        blend(rgb, border_col, edge)
        over_scalar(smooth, smooth_l, edge)
        shadow = shift_mask(letters, 3, 2)
        shadow *= 1.0 - letters
        rgb *= 1.0 - shadow[..., None] * np.float32(0.40)

    blend(rgb, letter, letters)
    over_scalar(metal, metal_l, letters)
    over_scalar(smooth, smooth_l, letters)

    paint_chips(rgb, metal, smooth, rng, style)
    dirt = top_dirt(h, w, rng)
    rgb *= 1.0 - dirt[..., None] * np.float32(0.16)
    smooth *= 1.0 - dirt * np.float32(0.12)
    add_drips(rgb, smooth, rng)

    speck = rng.randn(h, w).astype(np.float32) * np.float32(0.012)
    rgb += speck[..., None]

    np.clip(rgb, 0.0, 1.0, out=rgb)
    np.clip(metal, 0.0, 1.0, out=metal)
    np.clip(smooth, 0.0, 1.0, out=smooth)
    return x0, y0, x1, y1, rgb, metal, smooth

def to_u8(arr):
    return np.clip(np.rint(arr * 255.0), 0, 255).astype(np.uint8)

def render(catalog, out_dir):
    bc = np.zeros((ATLAS_H, ATLAS_W, 3), dtype=np.float32)
    metal = np.zeros((ATLAS_H, ATLAS_W), dtype=np.float32)
    smooth = np.zeros((ATLAS_H, ATLAS_W), dtype=np.float32)
    for index in range(len(SIGNS)):
        font_path = pick_font(catalog, SIGNS[index][2], index)
        x0, y0, x1, y1, rgb, met, smo = render_cell(index, font_path)
        bc[y0:y1, x0:x1, :] = rgb
        metal[y0:y1, x0:x1] = met
        smooth[y0:y1, x0:x1] = smo

    os.makedirs(out_dir, exist_ok=True)
    bc_u8 = np.ascontiguousarray(to_u8(bc))
    Image.fromarray(bc_u8, "RGB").save(os.path.join(out_dir, "ShopSigns_BC.png"), format="PNG")

    ms = np.zeros((ATLAS_H, ATLAS_W, 4), dtype=np.uint8)
    ms[:, :, 0] = to_u8(metal)
    ms[:, :, 1] = 255
    ms[:, :, 2] = 0
    ms[:, :, 3] = to_u8(smooth)
    Image.fromarray(np.ascontiguousarray(ms), "RGBA").save(
        os.path.join(out_dir, "ShopSigns_MS.png"), format="PNG"
    )

def main():
    parser = argparse.ArgumentParser(description="Render the Aurelia shop-sign atlas.")
    parser.add_argument("--out", required=True, help="Folder for ShopSigns_BC.png and ShopSigns_MS.png")
    parser.add_argument("--fonts", required=True, nargs="+", help="Folder(s) of OFL .ttf fonts")
    args = parser.parse_args()
    if len(SIGNS) != COLS * ROWS:
        sys.stderr.write("Sign table must contain {} entries\n".format(COLS * ROWS))
        return 1
    catalog = collect_fonts(args.fonts)
    if not catalog:
        sys.stderr.write("No readable .ttf fonts in --fonts\n")
        return 1
    render(catalog, args.out)
    return 0

if __name__ == "__main__":
    sys.exit(main())