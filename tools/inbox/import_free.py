"""Převede volné modely stažené skriptem fetch_free.py do Assets/_Project/Art/Inbox (FBX s LOD, textury, popis).
Spuštění: python tools/inbox/import_free.py <složka se staženými modely> [blender.exe] [jen tato jména...]   Pak v Unity: Eclipse/Inbox/Rebuild Prefabs."""
import sys, json, subprocess
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
import numpy as np
from PIL import Image

root = Path(__file__).resolve().parents[2]; src = Path(sys.argv[1])
blender = sys.argv[2] if len(sys.argv) > 2 else r'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe'
out = root / 'Assets/_Project/Art/Inbox'
jobs = [j for j in json.loads((root / 'tools/inbox/free_models.json').read_text(encoding='utf-8')) if j['name'] in sys.argv[3:] or len(sys.argv) < 4]

def run(j):
    a = j['asset']
    r = subprocess.run([blender, '-b', '--python-exit-code', '1', '--factory-startup', '-P', str(root / 'tools/inbox/convert_free.py'), '--',
        str(src / a / f'{a}.gltf'), json.dumps(j), str(out)], capture_output=True, text=True, encoding='utf-8', errors='replace')
    l = [x for x in r.stdout.splitlines() if x.startswith('RESULT ')] if r.returncode == 0 else []
    return (j, json.loads(l[0][7:])) if l else (j, (r.stdout + r.stderr)[-1200:])

def textures(j, m):
    """Barva sladěná s paletou města (sytost, odraz 30-240 sRGB), normála beze změny, _MS = kov / AO / 0 / hladkost."""
    t = src / j['asset'] / 'textures'; k = m['name']
    if not m['bc']: return
    c = np.asarray(Image.open(t / m['bc']).convert('RGB'), np.float32)
    g = c @ np.array([.2126, .7152, .0722], np.float32)
    c = np.clip(g[..., None] + (c - g[..., None]) * j.get('sat', .9), 12, 236)
    Image.fromarray(c.astype(np.uint8)).save(out / f'Textures/{k}_BC.jpg', quality=90)
    if m['nor']: Image.open(t / m['nor']).convert('RGB').save(out / f'Textures/{k}_N.jpg', quality=92)
    if m['arm']:
        x = np.asarray(Image.open(t / m['arm']).convert('RGB').resize((512, 512), Image.LANCZOS))
        Image.fromarray(np.dstack([x[..., 2], x[..., 0], x[..., 0] * 0, 255 - x[..., 1]])).save(out / f'Textures/{k}_MS.png', optimize=True)

with ThreadPoolExecutor(4) as ex: results = list(ex.map(run, jobs))
bad = [(j['name'], r) for j, r in results if isinstance(r, str)]
for n, r in bad: print('CHYBA', n, r)
if bad: sys.exit(1)
for j, r in results:
    for m in r['mats']: textures(j, m)
    ms = [dict(name=m['name'], base=m['src'], tex=m['name'] if m['bc'] else '', color=[1, 1, 1] if m['bc'] else [round(x, 3) for x in m['color']], ao=bool(m['arm']),
               metallic=round(m['metallic'], 3), smoothness=round(m['smoothness'], 3), alpha=m['alpha']) for m in r['mats']]
    (out / f"Models/{r['name']}.json").write_text(json.dumps(dict(name=r['name'], paint='', source=f"Poly Haven, {j['asset']}, CC0", materials=ms), indent=1, ensure_ascii=False), encoding='utf-8')
    print(r['name'], r['full'], '->', r['tris'], r['size'], len(r['mats']))
