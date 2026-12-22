"""Převede nejnovější verze 3D modelů z Eclipse_Inbox (složky Nazev_vNN) do Assets/_Project/Art/Inbox.
Spuštění: python tools/inbox/import_inbox.py [inbox] [blender.exe]   Pak v Unity: Eclipse/Inbox/Rebuild Prefabs a přestavba města."""
import sys,re,subprocess,json,shutil
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
root=Path(__file__).resolve().parents[2]
inbox=Path(sys.argv[1]) if len(sys.argv)>1 else root.parent/'Eclipse_Inbox'
blender=sys.argv[2] if len(sys.argv)>2 else r'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe'
out=root/'Assets/_Project/Art/Inbox'
jobs={}
for cat,kind in(('3D_vozidla','vehicle'),('3D_predmety','prop')):
    for glb in sorted((inbox/cat).glob('*/*.glb')):
        m=re.search(r'_v(\d+)$',glb.parent.name); v=int(m[1]) if m else 0
        if glb.stem not in jobs or v>jobs[glb.stem][1]: jobs[glb.stem]=(glb,v,kind)
def run(j):
    name,(glb,v,kind)=j
    r=subprocess.run([blender,'-b','--python-exit-code','1','--factory-startup','-P',str(root/'tools/inbox/convert.py'),'--',str(glb),name,str(out),kind],capture_output=True,text=True,encoding='utf-8',errors='replace')
    res=[l for l in r.stdout.splitlines() if l.startswith('RESULT')] if r.returncode==0 else []
    return name,v,glb.parent.name,(res[0] if res else 'CHYBA '+(r.stdout+r.stderr)[-1500:])
with ThreadPoolExecutor(3) as ex: results=list(ex.map(run,jobs.items()))
for r in results: print(f'v{r[1]:02d} {r[3]}')
if any(x[3].startswith('CHYBA') for x in results): sys.exit('Převod selhal, verze ani textury se nemění.')
(out/'versions.json').write_text(json.dumps({n:f for n,_,f,_ in results},indent=1),encoding='utf-8')
# neutrální lak: textura vydělená průměrnou barvou, aby šla v Unity obarvit (_BaseColor) se zachováním špíny
import numpy as np
from PIL import Image
for f in (out/'Models').glob('*.json'):
    k=json.loads(f.read_text())['paint']
    if not k: continue
    a=np.asarray(Image.open(out/f'Textures/{k}_BC.png').convert('RGB'),np.float32)/255
    lin=np.where(a<=.04045,a/12.92,((a+.055)/1.055)**2.4); g=lin.mean(2,keepdims=True)
    t=np.clip(g/g.mean()*.6,0,1)*np.ones(3); t=np.where(t<=.0031308,t*12.92,1.055*t**(1/2.4)-.055)
    Image.fromarray((t*255+.5).astype(np.uint8)).save(out/f'Textures/{k}_BCneutral.png')
used={m['tex'] for f in (out/'Models').glob('*.json') for m in json.loads(f.read_text())['materials'] if m['tex']}
for p in (out/'Textures').glob('*.png'):
    if p.stem.rsplit('_',1)[0] not in used: p.unlink(); print('smazána nepoužitá textura',p.name)
