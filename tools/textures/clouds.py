"""Mapa mraků ze skutečných fotografií oblohy (Poly Haven, CC0): horní polokoule, zeměpisná projekce.
R = hustota polojasných mraků, G = jejich stínování, B = stínování zatažené oblohy (0,5 = průměr). Barvu a světlo počítá EclipseSky.shader.
Spuštění: python tools/textures/clouds.py polojasno.hdr zatazeno.hdr vystup.png"""
import sys
import cv2
import numpy as np

W, H = 4096, 1024

def load(p):
    a = cv2.imread(p, cv2.IMREAD_ANYDEPTH | cv2.IMREAD_COLOR)[..., ::-1]
    a = a[:a.shape[0] // 2]
    return cv2.resize(a, (W, H), interpolation=cv2.INTER_AREA)

def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def blur(a, s):  # vodorovně navazuje
    p = int(s * 3); return cv2.GaussianBlur(np.concatenate([a[:, -p:], a, a[:, :p]], 1), (0, 0), s, borderType=cv2.BORDER_REPLICATE)[:, p:-p]

def shade(a, w):
    """Místní jas mraku bez záře slunce."""
    l = np.log(a @ np.array([.2126, .7152, .0722], np.float32) + 1e-4)
    base = blur(l * w, 150) / np.maximum(blur(w, 150), 1e-3)
    d = l - base; return np.clip(.5 + d / (5 * np.sqrt((d * d * w).sum() / w.sum())), 0, 1)

part, over = load(sys.argv[1]), load(sys.argv[2])
dens = smooth(.50, .88, part[..., 0] / np.maximum(part[..., 2], 1e-4))
closed = cv2.morphologyEx(dens, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (45, 45)))
dens = np.maximum(dens, blur(cv2.erode(closed, np.ones((7, 7))), 4))  # stinné vnitřky mraků nejsou díry
out = np.dstack([dens, shade(part, dens + .02), shade(over, np.ones((H, W), np.float32))])
cv2.imwrite(sys.argv[3], (out[..., ::-1] * 255 + .5).astype(np.uint8))
