# Převod GLB -> FBX s LOD0-2, textury a popis materiálů. blender -b --factory-startup -P convert.py -- in.glb Name outdir kind
import bpy,sys,json,os,hashlib,re,math
import numpy as np
src,name,out,kind=sys.argv[sys.argv.index('--')+1:]
os.makedirs(out+'/Textures',exist_ok=True); os.makedirs(out+'/Models',exist_ok=True)
import struct
_b=open(src,'rb').read(); _n=struct.unpack('<I',_b[12:16])[0]
JM={m['name']:m.get('pbrMetallicRoughness',{}) for m in json.loads(_b[20:20+_n])['materials']}
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
FIX={'Harbour01':{'Harbour blue':((.03,.12,.24),0,.55),'Galvanized':((.24,.25,.23),.78,.6),'Olive enamel':((.10,.12,.045),.2,.5),
 'Gasket':((.02,.02,.02),0,.64),'Pine0':((.36,.23,.12),0,.85),'Pine1':((.30,.185,.095),0,.85),'Pine2':((.41,.27,.15),0,.85),'Pine3':((.26,.16,.085),0,.88)}}
INTERIOR={'Roof lining','Graphite cloth','Seat weave','Herringbone','Nappa','Waxed linen','Display off','Projector'}
def srgb(c): return float(12.92*c if c<=.0031308 else 1.055*c**(1/2.4)-.055)
def pixels(img,size):
    w,h=img.size
    a=np.empty(w*h*4,np.float32); img.pixels.foreach_get(a); a=a.reshape(h,w,4)
    k=max(1,w//size)
    if k>1: a=a[:h//k*k,:w//k*k].reshape(h//k,k,w//k,k,4).mean((1,3))
    return a
def save(a,fn):
    p=f'{out}/Textures/{fn}.png'
    if os.path.exists(p): return
    h,w,_=a.shape; im=bpy.data.images.new('o',w,h,alpha=True); im.alpha_mode='CHANNEL_PACKED'
    im.colorspace_settings.name='Non-Color'; im.pixels.foreach_set(a.astype(np.float32).ravel()); im.filepath_raw=p; im.file_format='PNG'; im.save()
def tex_from(sock):
    seen=[]; st=[sock]
    while st:
        s=st.pop()
        for l in s.links:
            if l.from_node.type=='TEX_IMAGE': return l.from_node.image
            st+= [i for i in l.from_node.inputs]
mats=[]; paint=None
for m in list(bpy.data.materials):
    if not m.users or not m.node_tree: continue
    b=next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None)
    if not b: continue
    base=re.sub(r'\.\d+$','',m.name); I=b.inputs
    col=list(I['Base Color'].default_value)[:3]; met=I['Metallic'].default_value; rough=I['Roughness'].default_value; al=I['Alpha'].default_value
    fx=FIX.get('Harbour01',{}).get(base) if 'Harbour01' in src else None
    if fx: col,met,rough=list(fx[0]),fx[1],fx[2]
    bt=tex_from(I['Base Color']); d={'metallic':round(met,3),'smoothness':round(1-rough,3),'alpha':round(al,3),'tex':'' }
    clean=re.sub(r'[^A-Za-z0-9]','',base.title())
    if bt:
        size=1024 if max(bt.size)>=2048 else 512
        A=pixels(bt,size); n=tex_from(I['Normal']); r=tex_from(I['Roughness'])
        N=pixels(n,size) if n else None; P=pixels(r,size) if r else None
        J=JM.get(base,{}); mf,rf=J.get('metallicFactor',1),J.get('roughnessFactor',1)
        R=P[...,1]*rf if r else np.full(A.shape[:2],rough,np.float32)
        mt=P[...,2]*mf if r else np.full(A.shape[:2],met,np.float32)
        if r: print('METAL',base,'B',round(float(P[...,2].mean()),3),'faktor',round(mf,2),'G',round(float(P[...,1].mean()),3))
        H=hashlib.md5()
        for x in (A,N,mt,R):
            if x is not None: H.update((x*255).astype(np.uint8).tobytes())
        key=f'{clean}_{H.hexdigest()[:6]}'
        save(np.dstack([A[...,:3],np.ones(A.shape[:2])]),key+'_BC')
        if n: save(np.dstack([N[...,:3],np.ones(A.shape[:2])]),key+'_N')
        save(np.dstack([mt,mt,mt,1-R]),key+'_MS')
        d.update(tex=key,color=[1,1,1])
        if size==1024: paint=key
    else:
        c=[round(srgb(x),3) for x in col]; d['color']=c
        key=f"{clean}_{hashlib.md5(json.dumps([c,d['metallic'],d['smoothness'],d['alpha']]).encode()).hexdigest()[:4]}"
    d['name']=key; d['base']=base; mats.append(d); m.name=key
info={x['base']:x for x in mats}
# spojit do jednoho meshe v původu
bpy.ops.object.select_all(action='DESELECT')
ms=[o for o in bpy.data.objects if o.type=='MESH']
for o in ms: o.select_set(True)
bpy.context.view_layer.objects.active=ms[0]
bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM'); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
if len(ms)>1: bpy.ops.object.join()
o0=bpy.context.object; o0.name=name+'_LOD0'; o0.data.name=o0.name
for o in list(bpy.data.objects):
    if o!=o0: bpy.data.objects.remove(o)
def tris(o): o.data.calc_loop_triangles(); return len(o.data.loop_triangles)
def lod(i,ratio,mapping):
    o=o0.copy(); o.data=o0.data.copy(); o.name=o.data.name=f'{name}_LOD{i}'; bpy.context.collection.objects.link(o)
    import bmesh
    bm=bmesh.new(); bm.from_mesh(o.data)
    names=[s.material.name for s in o.material_slots]
    drop=[f for f in bm.faces if mapping(names[f.material_index]) is None]
    bmesh.ops.delete(bm,geom=drop,context='FACES')
    new=[]; 
    for f in bm.faces:
        t=mapping(names[f.material_index])
        if t not in new: new.append(t)
        f.material_index=new.index(t)
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.0005 if i==1 else .001)
    # drobné samostatné díly nejsou z dálky vidět
    limit=max(o0.dimensions)*(.02 if i==1 else .1); seen=set(); small=[]
    for v0 in bm.verts:
        if v0 in seen: continue
        part=[]; st=[v0]; seen.add(v0)
        while st:
            v=st.pop(); part.append(v)
            for e in v.link_edges:
                w=e.other_vert(v)
                if w not in seen: seen.add(w); st.append(w)
        size=max(max(v.co[k] for v in part)-min(v.co[k] for v in part) for k in range(3))
        if size<limit: small+=part
    bmesh.ops.delete(bm,geom=small,context='VERTS')
    # sloty měnit před to_mesh: materials.clear() nuluje indexy materiálů na plochách
    o.data.materials.clear()
    for t in new: o.data.materials.append(bpy.data.materials[t])
    bm.to_mesh(o.data); bm.free()
    md=o.modifiers.new('d','DECIMATE'); md.ratio=min(1,goal[1]/max(1,tris(o))) if i==2 and vehicle else ratio; md.use_collapse_triangulate=True
    bpy.context.view_layer.objects.active=o
    bpy.ops.object.modifier_apply(modifier='d')
    # hladké normály s ostrými hranami = méně rozdělených vrcholů
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True)
    if o.data.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40 if i==1 else 60)); return o
key=lambda b: info[b]['name'] if b in info else None
base_of={x['name']:x['base'] for x in mats}
dark=key('Charcoal') or key('Graphite') or key('Gasket')
def m1(n): return None if base_of[n] in INTERIOR else n
def m2(n):
    b=base_of[n]
    if b in INTERIOR: return None
    if n==paint or info[b]['alpha']<1 or b.startswith('Pine') or b in('Harbour blue','Olive enamel'): return n
    if b in('Alloy','Lens','Amber','Stop','Ruby lens'): return n
    return dark or n
vehicle=kind=='vehicle'; goal=(9000,5200) if vehicle else (1000,300)
def ratio(i):
    # cíl se počítá z plného meshe; odebrané díly výsledek ještě sníží
    return min(1,goal[i-1]/tris(o0))
o1=lod(1,ratio(1),m1)
o2=lod(2,ratio(2),m2)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=f'{out}/Models/{name}.fbx',use_selection=True,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,axis_forward='-Z',axis_up='Y',mesh_smooth_type='OFF',use_tspace=False,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
json.dump({'name':name,'paint':paint or '','materials':mats},open(f'{out}/Models/{name}.json','w'),indent=1)
print('RESULT',name,[tris(o) for o in(o0,o1,o2)],[len(o.data.materials) for o in(o0,o1,o2)],'dim',[round(x,3) for x in o0.dimensions])
