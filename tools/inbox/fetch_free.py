"""Stáhne volné modely (Poly Haven, licence CC0) ze seznamu free_models.json do pracovní složky mimo repozitář.
Spuštění: python tools/inbox/fetch_free.py <složka>"""
import sys, json, hashlib, urllib.request
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor

dst = Path(sys.argv[1]); jobs = json.loads((Path(__file__).parent / 'free_models.json').read_text(encoding='utf-8'))

def get(url):
    return urllib.request.urlopen(urllib.request.Request(url, headers={'User-Agent': 'generic-client'}), timeout=60).read()

def fetch(asset):
    f = json.loads(get(f'https://api.polyhaven.com/files/{asset}'))['gltf']['1k']['gltf']
    base = (dst / asset).resolve()
    for rel, x in [(f'{asset}.gltf', f)] + list(f['include'].items()):
        p = (base / rel).resolve()
        if not p.is_relative_to(base) or not x['url'].startswith('https://dl.polyhaven.org/'): raise ValueError(rel)
        if p.exists() and hashlib.md5(p.read_bytes()).hexdigest() == x['md5']: continue
        data = get(x['url'])
        if hashlib.md5(data).hexdigest() != x['md5']: raise ValueError('kontrolní součet ' + rel)
        p.parent.mkdir(parents=True, exist_ok=True); p.write_bytes(data)
    return asset

with ThreadPoolExecutor(6) as ex:
    for a in ex.map(fetch, sorted({j['asset'] for j in jobs})): print('OK', a)
