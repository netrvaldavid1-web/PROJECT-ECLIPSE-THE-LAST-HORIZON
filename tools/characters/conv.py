# Blender: Rocketbox facial FBX -> hladsi LOD0, puvodni LOD1, zjednoduseny LOD2, vybrane vyrazy, UV masky (oci, kuze rukou)
import bpy,sys,os,json,bmesh,math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
src,out,name=sys.argv[sys.argv.index('--')+1:][:3]
KEEP={'AK_09_EyeBlinkLeft':'BlinkL','AK_10_EyeBlinkRight':'BlinkR','AK_25_JawOpen':'JawOpen','AA_VI_01_PP':'V_PP','AA_VI_10_aa':'V_AA','AA_VI_11_E':'V_E','AA_VI_13_O':'V_O','AK_03_BrowInnerUp':'BrowUp','AK_44_MouthSmileLeft':'SmileL','AK_45_MouthSmileRight':'SmileR'}
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); me=next(o for o in bpy.data.objects if o.type=='MESH')
for o in list(bpy.data.objects):
    if o not in (arm,me): bpy.data.objects.remove(o)
arm.animation_data_clear()
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
for b in arm.pose.bones: b.matrix_basis.identity()
kb=me.data.shape_keys.key_blocks
for k in kb: k.value=0
if me.data.shape_keys.animation_data: me.data.shape_keys.animation_data_clear()
missing=[k for k in KEEP if k not in kb]; print('MISSING',missing)
for k in list(kb)[1:]:
    if k.name not in KEEP: me.shape_key_remove(k)
    else: k.name=KEEP[k.name]
# materialy: body/head/opacity
for m in me.data.materials:
    p=m.name.split('_')[-1].split('.')[0]; m.name=f'{name}_{p}'
print('MATS',[m.name for m in me.data.materials], 'polys',len(me.data.polygons),'tris',sum(len(p.vertices)-2 for p in me.data.polygons))
# masky UV: trojuhelniky podle prevladajici kosti
def dom(v):
    return me.vertex_groups[max(v.groups,key=lambda g:g.weight).group].name if v.groups else ''
D=[dom(v) for v in me.data.vertices]; uv=me.data.uv_layers.active.data
masks={'eye':[],'hand':[]}
me.data.calc_loop_triangles()
for t in me.data.loop_triangles:
    ns=[D[i] for i in t.vertices]; mat=me.data.materials[t.material_index].name
    pts=[tuple(uv[l].uv) for l in t.loops]
    if all(n in('Bip01 REye','Bip01 LEye') for n in ns) and mat.endswith('_head'): masks['eye'].append(pts)
    if sum(('Hand' in n or 'Finger' in n) for n in ns)>=2 and mat.endswith('_body'): masks['hand'].append(pts)
json.dump(masks,open(f'{out}/{name}_masks.json','w')); print('MASK',{k:len(v) for k,v in masks.items()})

# ---------- oci: vlastni material, projekce UV podle osy zornice ----------
F=np.load(f'{out}/{name}_face.npz'); CAP=name in('Tomas','Player07','Player09'); LONG=name in('Lena','Mara','Irena','Player04','Player06','Player08','Player10','Player02')
def samp(m,u): return m[np.clip(((1-u[...,1])*512).astype(int),0,511),np.clip((u[...,0]*512).astype(int),0,511)]
eyemat=bpy.data.materials.new(f'{name}_eye'); me.data.materials.append(eyemat); ei=len(me.data.materials)-1
mw=np.array(me.matrix_world); co=np.array([v.co[:] for v in me.data.vertices])@mw[:3,:3].T+mw[:3,3]
EYE={}
for side in('L','R'):
    polys=[p for p in me.data.polygons if all(D[i]==f'Bip01 {side}Eye' for i in p.vertices) and me.data.materials[p.material_index].name.endswith('_head')]
    ids=sorted({i for p in polys for i in p.vertices}); P=co[ids]
    A=np.c_[2*P,np.ones(len(P))]; s_=np.linalg.lstsq(A,(P**2).sum(1),rcond=None)[0]; C=s_[:3]; R=math.sqrt(s_[3]+C@C)
    def at(q):
        best=None
        for p in polys:
            T=np.array([uv[l].uv[:] for l in p.loop_indices]); M=np.r_[T.T,[[1,1,1]]]
            if abs(np.linalg.det(M))<1e-12: continue
            b=np.linalg.solve(M,[q[0],q[1],1]); m=b.min(); X=b@co[list(p.vertices)]
            if (best is None or m>best[0]+1e-6): best=(m,X)
        return best[1]
    pu=F['pupil']; ax=at(pu)-C; ax/=np.linalg.norm(ax); ir=np.mean([np.linalg.norm(at(pu+np.array(d)*float(F['iris']))-at(pu)) for d in((1,0),(-1,0),(0,1),(0,-1))]); ir=float(np.clip(ir,.44*R,.56*R))
    up=np.array([0,0,1.]); rt=np.cross(up,ax); rt/=np.linalg.norm(rt); up=np.cross(ax,rt)
    for p in polys:
        p.material_index=ei
        for l,i in zip(p.loop_indices,p.vertices): q=co[i]-C; uv[l].uv=(.5+.25*(q@rt)/ir,.5+.25*(q@up)/ir)
    EYE[side]=(C,R,ax); print('EYE',side,C.round(3),'R',round(R*1000,1),'mm iris',round(ir*1000,1),'axis',ax.round(2))
eyez=float(EYE['L'][0][2]); eyey=float(EYE['L'][0][1]); headx=float((EYE['L'][0][0]+EYE['R'][0][0])/2)
# ---------- kosti vlasu ----------
matn=[m.name.rsplit('_',1)[1] for m in me.data.materials]; vh=np.zeros(len(co)); vo=np.zeros(len(co),bool)
for p in me.data.polygons:
    k=matn[p.material_index]
    for l,i in zip(p.loop_indices,p.vertices):
        if k=='opacity': vo[i]=True; vh[i]=1
        elif k=='head':
            u=np.array(uv[l].uv[:]); h=float(samp(F['scalp'],u)); 
            if u[1]<.29 and u[0]>.38 and not CAP: h=1
            if D[i]!='Bip01 Head': h=0   # krk a ramena nejsou vlasy
            vh[i]=max(vh[i],h)
SC=np.array([headx,eyey+.085,eyez+.035]); far=np.linalg.norm((co-SC)/np.array([.082,.105,.115]),axis=1)
front=(co[:,1]<eyey+.02); lash=vo&(np.abs(co[:,2]-eyez)<.022)&front&(np.abs(co[:,0]-headx)<.055); HASLASH=int(lash.sum()); vh[lash]=0
ss=lambda x,a,b:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
flex=vh*np.maximum(ss(far,1.12,1.75),ss(eyez+.01-co[:,2],0,.14)*ss(far,.95,1.25))*.9
if not LONG: flex*=.35
NB=6; hz=co[(vh>.5)][:,2].min() if (vh>.5).any() else eyez-.05; ln=float(np.clip(eyez+.04-hz,.09,.24))
bpy.context.view_layer.objects.active=arm; bpy.ops.object.mode_set(mode='EDIT'); inv=np.linalg.inv(np.array(arm.matrix_world)); W=lambda q:Vector((inv[:3,:3]@q+inv[:3,3]))
def bone(n,h,t):
    b=arm.data.edit_bones.new(n); b.head=W(h); b.tail=W(t); b.parent=arm.data.edit_bones['Bip01 Head']; b.use_deform=True
for k in range(NB):
    a_=k*2*math.pi/NB; h=SC+np.array([.075*math.sin(a_),-.09*math.cos(a_),.015]); bone(f'Hair_{k}',h,h+np.array([0,0,-ln]))
BEARD=F['beard'].mean()>.01
if BEARD: h=np.array([headx,eyey-.005,eyez-.085]); bone('Hair_Beard',h,h+np.array([0,-.01,-.07]))
bpy.ops.object.mode_set(mode='OBJECT')
def hw(P):
    a_=(np.arctan2(P[0]-SC[0],-(P[1]-SC[1]))%(2*math.pi))/(2*math.pi)*NB; k=int(a_)%NB; f=a_-int(a_); return [(f'Hair_{k}',1-f),(f'Hair_{(k+1)%NB}',f)]
VG=lambda o,n:o.vertex_groups.get(n) or o.vertex_groups.new(name=n)
for n in [f'Hair_{k}' for k in range(NB)]+(['Hair_Beard'] if BEARD else []): VG(me,n)
for i in np.nonzero(flex>.02)[0]:
    v=me.data.vertices[int(i)]; f=float(flex[i])
    for g in v.groups: g.weight*=1-f
    for n,w in hw(co[i]): VG(me,n).add([int(i)],f*w,'ADD')
print('HAIR flex',(flex>.02).sum(),'max',round(float(flex.max()),2),'len',round(ln,3),'lash cards',HASLASH,'beard',BEARD)
def dup(suffix):
    o=me.copy(); o.data=me.data.copy(); o.name=o.data.name=f'{name}_{suffix}'; bpy.context.collection.objects.link(o); return o
def select(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
def weld(o):
    select(o); bm=bmesh.new(); bm.from_mesh(o.data); 
    bmesh.ops.join_triangles(bm,faces=bm.faces[:],angle_face_threshold=.7,angle_shape_threshold=.9,cmp_uvs=True,cmp_materials=True); bm.to_mesh(o.data); bm.free()
# LOD0: vyhlazeni; kazdy vyraz se vyhodnoti zvlast, protoze modifikator nejde pouzit na sit s vyrazy
l0=dup('LOD0'); weld(l0)
for m in list(l0.modifiers): l0.modifiers.remove(m)
s=l0.modifiers.new('s','SUBSURF'); s.levels=1; s.render_levels=1; s.uv_smooth='PRESERVE_BOUNDARIES'; s.boundary_smooth='PRESERVE_CORNERS'; s.use_limit_surface=False
def ev(o):
    bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get(); return bpy.data.meshes.new_from_object(o.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg)
keys=l0.data.shape_keys.key_blocks; shapes={}
for k in list(keys)[1:]:
    k.value=1; m=ev(l0); shapes[k.name]=[v.co.copy() for v in m.vertices]; k.value=0; bpy.data.meshes.remove(m)
base=ev(l0); l0.modifiers.clear(); l0.shape_key_clear(); l0.data=base; l0.data.name=l0.name
l0.shape_key_add(name='Basis',from_mix=False)
for n,co in shapes.items():
    k=l0.shape_key_add(name=n,from_mix=False)
    for i,c in enumerate(co): k.data[i].co=c
    k.value=0

# ---------- chloupky: obocí, vousy, prameny a rasy (jen LOD0) ----------
def strands():
    rng=np.random.default_rng(7); m=l0.data; m.calc_loop_triangles(); hi=matn.index('head')
    V=np.array([v.co[:] for v in m.vertices])@mw[:3,:3].T+mw[:3,3]; Nv=np.array([v.normal[:] for v in m.vertices])@mw[:3,:3].T; Nv/=np.linalg.norm(Nv,axis=1,keepdims=True)
    T=[t for t in m.loop_triangles if t.material_index==hi]; TI=np.array([t.vertices[:] for t in T]); UU=m.uv_layers.active.data; TU=np.array([[UU[l].uv[:] for l in t.loops] for t in T])
    A=np.linalg.norm(np.cross(V[TI[:,1]]-V[TI[:,0]],V[TI[:,2]]-V[TI[:,0]]),axis=1); cen=TU.mean(1)
    SH={k.name:np.array([d.co[:] for d in k.data])@mw[:3,:3].T+mw[:3,3]-V for k in m.shape_keys.key_blocks if k.name!='Basis'}
    gn=[g.name for g in l0.vertex_groups]; WG=[[(gn[g.group],g.weight) for g in v.groups] for v in m.vertices]
    bv=BVHTree.FromPolygons([Vector(v) for v in V],[tuple(t) for t in TI.tolist()])
    vs=[];fs=[];us=[];ns=[];ws=[];sh={k:[] for k in SH}
    def add(pts,wd,nor,u,w,dl):
        k=len(vs); d=pts[-1]-pts[0]; sd=np.cross(d,nor); sd/=np.linalg.norm(sd)+1e-9; n=len(pts)
        for i,p in enumerate(pts):
            f=i/(n-1); q=wd*(1-f*.75)*.5
            for s in((-1,1) if i<n-1 else (0,)):
                vs.append(p+sd*q*s); nn=nor+sd*s*.45; ns.append(nn/np.linalg.norm(nn)); us.append(u); ws.append(w(f)); [sh[x].append(dl[x]) for x in sh]
        for i in range(n-2): b_=k+2*i; fs.append((b_,b_+1,b_+3)); fs.append((b_,b_+3,b_+2))
        b_=k+2*(n-2); fs.append((b_,b_+1,b_+2))
    def norm(w): s=sum(w.values()); return {k:v/s for k,v in w.items()}
    def grow(mask,count,kind):
        Wt=A*np.maximum(samp(mask,TU).max(1),samp(mask,cen)); 
        if Wt.sum()<=0: return 0
        c=0; pick=rng.choice(len(TI),count*4,p=Wt/Wt.sum()); r1=np.sqrt(rng.random(len(pick))); r2=rng.random(len(pick)); B=np.c_[1-r1,r1*(1-r2),r1*r2]
        for t,b in zip(pick,B):
            if c>=count: break
            u=b@TU[t]; mk=float(samp(mask,u))
            if rng.random()>mk*1.3-.25: continue
            I=TI[t]; p=b@V[I]; n=b@Nv[I]; n/=np.linalg.norm(n); th=float(samp(F['theta'],u)); du=np.array([math.cos(th),-math.sin(th)])
            M=np.c_[TU[t,1]-TU[t,0],TU[t,2]-TU[t,0]]
            if abs(np.linalg.det(M))<1e-10: continue
            ab=np.linalg.solve(M,du); d=ab[0]*(V[I[1]]-V[I[0]])+ab[1]*(V[I[2]]-V[I[0]]); d-=n*(d@n); L=np.linalg.norm(d)
            if L<1e-9: continue
            d/=L; sx=np.sign(p[0]-headx)
            if kind=='brow': g=np.array([sx,0,.25]); d=d if d@g>0 else -d; d=d*.6+g*.4+rng.normal(0,.14,3); ln_=rng.uniform(.005,.0085); lift=.22; w=.00028; seg=2
            elif kind=='beard': g=np.array([sx*.15,-.15,-1]); d=d*(1 if d@g>0 else -1)*.45+g*.55+rng.normal(0,.25,3); ln_=rng.uniform(.5,1)*{'Tomas':.017,'Player05':.012,'Player01':.009}.get(name,.007); lift=.45; w=.0003; seg=3
            else: g=np.array([0,1.,.7 if p[1]<SC[1]-.02 else -.5]) if name in('Lena','Player08','Player06','Player02') and p[2]>eyez-.03 else np.array([sx*.2,.1,-1]); d=d if d@g>0 else -d; d=d+rng.normal(0,.07,3); ln_=rng.uniform(.6,1.25)*(.045 if LONG else .018); lift=0; w=.00042 if LONG else .00034; seg=5 if LONG else 3
            d-=n*(d@n); d/=np.linalg.norm(d); wt={}
            for q,i in zip(b,I):
                for k,x in WG[i]: wt[k]=wt.get(k,0)+q*x
            wt=norm(wt); pts=[p-n*.0004]
            if kind=='scalp':
                fly=rng.random()<.025; off=rng.uniform(.0004,.0016)*(2.2 if fly else 1); q=p.copy(); nn=n; dd=d
                for s in range(1,seg):
                    q=q+dd*ln_/(seg-1); loc,no,_,ds=bv.find_nearest(Vector(q)); no=np.array(no); 
                    if ds<.012: q=np.array(loc)+no*off*(s/(seg-1))**.7*(1 if not fly else 1+s*.25); dd=dd-no*(dd@no); dd/=np.linalg.norm(dd)+1e-9
                    pts.append(q)
                ex=hw(p); amt=.55 if fly else .22
                def wf(f,wt=wt,ex=ex,amt=amt):
                    a_=amt*f; o={k:v*(1-a_) for k,v in wt.items()}
                    for k,x in ex: o[k]=o.get(k,0)+a_*x
                    return o
            else:
                for s in range(1,seg): f=s/(seg-1); pts.append(p+d*ln_*f+n*ln_*lift*(f-.45*f*f)+(np.array([0,0,-1])*ln_*.35*f*f if kind=='beard' else 0))
                am=.5 if kind=='beard' and ln_>.007 else 0
                def wf(f,wt=wt,am=am):
                    a_=am*f; o={k:v*(1-a_) for k,v in wt.items()}
                    if a_>0: o['Hair_Beard']=o.get('Hair_Beard',0)+a_
                    return o
            add(pts,w*rng.uniform(.75,1.25),n,u,wf,{x:b@SH[x][I] for x in SH}); c+=1
        return c
    cnt={'brow':grow(F['brow'],620,'brow'),'beard':grow(F['beard'],2600,'beard') if BEARD else 0,'scalp':grow(F['scalp'],2400 if LONG else 1500,'scalp')}
    # rasy: okraj vicka = vrchol nejblize stredu oka v kazdem sloupci
    lc=0; DD=[max(w,key=lambda q:q[1])[0] if w else '' for w in WG]; hv=set(TI.ravel().tolist())
    if HASLASH<20:
        for side in('L','R'):
            C,R,ax=EYE[side]
            for part,up,L in(('Top',1,.0085 if LONG else .0068),('Bottom',-1,.0045)):
                c_=[i for i in hv if DD[i]==f'Bip01 {side}EyeBlink{part}' and np.linalg.norm(V[i]-C)<R*1.32 and V[i][1]<C[1]]
                if len(c_)<4: continue
                xs=V[c_][:,0]; bins=np.linspace(xs.min(),xs.max(),12); edge=[]
                for a_,b_ in zip(bins[:-1],bins[1:]):
                    q=[i for i in c_ if a_<=V[i][0]<=b_]
                    if q: edge.append(min(q,key=lambda i:up*V[i][2]))
                edge=list(dict.fromkeys(edge))
                for _ in range(85 if up>0 else 45):
                    j=rng.integers(0,len(edge)-1) if len(edge)>1 else 0; f=rng.random(); i,k=edge[j],edge[min(j+1,len(edge)-1)]; p=V[i]*(1-f)+V[k]*f; r=p-C; r/=np.linalg.norm(r)
                    d=r+np.array([(p[0]-C[0])/R*.35,-.25,0])+rng.normal(0,.08,3); d/=np.linalg.norm(d); ll=L*rng.uniform(.65,1.1); pts=[p+d*ll*f_+np.array([0,0,up])*ll*(.55*f_*f_-.12*f_) for f_ in(0,.5,1)]
                    wt=norm(dict(WG[i])); add(pts,.00026,r,F['pupil'],lambda f_,wt=wt:wt,{x:SH[x][i]*(1-f)+SH[x][k]*f for x in SH}); lc+=1
    cnt['lash']=lc; print('STRANDS',cnt,'tris',len(fs))
    o=bpy.data.objects.new(f'{name}_Strands',bpy.data.meshes.new(f'{name}_Strands')); bpy.context.collection.objects.link(o); o.data.from_pydata([Vector(v) for v in vs],[],fs)
    sm=bpy.data.materials.new(f'{name}_strands'); o.data.materials.append(sm); ul=o.data.uv_layers.new(name=m.uv_layers.active.name).data
    for l in o.data.loops: ul[l.index].uv=us[l.vertex_index]
    o.data.shade_smooth(); o.data.normals_split_custom_set_from_vertices([Vector(n) for n in ns])
    for g in gn: VG(o,g)
    for i,w in enumerate(ws):
        for k,x in sorted(w.items(),key=lambda q:-q[1])[:4]: VG(o,k).add([i],x,'REPLACE')
    o.shape_key_add(name='Basis',from_mix=False)
    for x in sh:
        kb_=o.shape_key_add(name=x,from_mix=False); q=np.array(vs)+np.array(sh[x]); kb_.data.foreach_set('co',q.astype(np.float32).ravel()); kb_.value=0
    o.parent=arm; o.matrix_parent_inverse=arm.matrix_world.inverted(); return o
st=strands()
# ---------- kuryrni batoh usity na telo (jen hraci) ----------
def pack():
    from mathutils import noise
    m=l0.data; V=np.array([v.co[:] for v in m.vertices])@mw[:3,:3].T+mw[:3,3]; gn=[g.name for g in l0.vertex_groups]; WG=[[(gn[g.group],g.weight) for g in v.groups] for v in m.vertices]
    D=[max(w,key=lambda q:q[1])[0] if w else '' for w in WG]; AR=('Arm','Hand','Finger'); fc=[tuple(p.vertices) for p in m.polygons if not any(any(a in D[i] for a in AR) for i in p.vertices) and not any('Hair' in D[i] or 'Head' in D[i] for i in p.vertices)]
    bv=BVHTree.FromPolygons([Vector(v) for v in V],fc); hb=lambda n:np.array(arm.matrix_world@arm.pose.bones[n].head)
    neck=hb('Bip01 Neck'); up=[b.name for b in arm.data.bones if b.name in('Bip01 Spine2','Bip01 Spine1')]; SP='Bip01 Spine2' if 'Bip01 Spine2' in up else 'Bip01 Spine1'
    def out(c0,d,mx=.32):
        c0=Vector(c0); d=Vector(d).normalized(); h=[]; o=0
        while o<mx:
            r=bv.ray_cast(c0+d*o,d,mx-o)
            if r[0] is None: break
            o+=r[3]+.001; h.append(o)
        if not h: return None
        k=h[0]
        for q in h[1:]:
            if q-k<.05: k=q
        return np.array(c0+d*k)
    vs=[];fs=[];uvs=[];mi=[];ws=[];H=.46; top=neck[2]-.045; cz=top-H/2; cx=neck[0]
    ys=[p[1] for z in np.linspace(top-.03,top-H+.06,8) for x in(-.06,0,.06) if (p:=out((cx+x,neck[1]-.01,z),(0,1,0))) is not None]; y0=float(np.percentile(ys,85))+.004
    rig=lambda p:{SP:1.}
    def grid(P,U,mat,w,close=False):
        k=len(vs); n,q=P.shape[:2]
        for i in range(n):
            for j in range(q): vs.append(P[i,j]); ws.append(w(P[i,j]) if callable(w) else w[i])
        for i in range(n-1):
            for j in range(q-1): fs.append((k+i*q+j,k+i*q+j+1,k+(i+1)*q+j+1,k+(i+1)*q+j)); uvs.append((U[i,j],U[i,j+1],U[i+1,j+1],U[i+1,j])); mi.append(mat)
    def blob(c0,wd,dp,ht,ex=3.6,ez=5,n=20,q=33,wr=.003,taper=.12,mat=0,seed=0):
        # superelipsoid: zaobleny pytel s mirnymi vlnami latky
        P=np.zeros((n,q,3)); U=np.zeros((n,q,2)); sp=lambda a,e:np.sign(a)*np.abs(a)**(2/e)
        for i,f in enumerate(np.linspace(-math.pi/2,math.pi/2,n)):
            z=sp(math.sin(f),ez); rr=max(abs(math.cos(f))**(2/ez),.02)
            for j,a in enumerate(np.linspace(0,2*math.pi,q)):
                s_=1-taper*max(z,0); x=sp(math.cos(a),ex)*rr*s_; y=sp(math.sin(a),ex)*rr*s_
                p=np.array([x*wd/2,y*dp/2,z*ht/2]); 
                nz=noise.noise(Vector((p[0]*14+seed,p[1]*14,p[2]*7)))*wr+noise.noise(Vector((p[0]*38,p[1]*38+seed,p[2]*22)))*wr*.35
                d=np.array([x,y,z*.3]); d/=np.linalg.norm(d)+1e-6
                if j==q-1: p=P[i,0]
                else: p=c0+p+d*nz*(1 if y>-.5 else .3)
                P[i,j]=p; U[i,j]=(a/(2*math.pi)*round((wd+dp)*2/.12),(z+1)*ht/2/.12)
        grid(P,U,mat,rig); return P
    def tube(pts,r,mat=1,q=7):
        pts=np.array(pts); P=np.zeros((len(pts),q,3)); U=np.zeros((len(pts),q,2)); L=0
        for i,p in enumerate(pts):
            t_=pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]; t_/=np.linalg.norm(t_)+1e-9; a=np.cross(t_,[.01,1,.02]); a/=np.linalg.norm(a)+1e-9; b=np.cross(t_,a); L+=0 if i==0 else np.linalg.norm(p-pts[i-1])
            for j in range(q): g=j/(q-1)*2*math.pi; P[i,j]=p+r*(a*math.cos(g)+b*math.sin(g)); U[i,j]=(j/(q-1)*.2,L/.12)
        grid(P,U,mat,rig)
    def ribbon(pts,side,nor,wd,th,w,mat=1):
        n=len(pts); P=np.zeros((n,9,3)); U=np.zeros((n,9,2)); L=0; pr=[(-1,0),(-1,.7),(-.8,1),(0,1.12),(.8,1),(1,.7),(1,0),(0,-.05),(-1,0)]; ac=[0,.05,.1,.25,.4,.45,.5,.75,1]
        for i in range(n):
            L+=0 if i==0 else np.linalg.norm(pts[i]-pts[i-1])
            for j,(a,b) in enumerate(pr): P[i,j]=pts[i]+side[i]*a*wd[i]/2+nor[i]*b*th[i]; U[i,j]=(ac[j]*.8,L/.12)
        grid(P,U,mat,w)
    B0=np.array([cx,y0+.075,cz]); body=blob(B0,.30,.15,H)
    blob(np.array([cx,y0+.155,cz-.075]),.235,.075,.23,wr=.0035,seed=5,n=14,q=25,taper=.05)          # predni kapsa
    blob(np.array([cx,y0+.08,top-.045]),.315,.175,.13,ez=3,wr=.003,seed=9,n=14,taper=.2)                # viko
    for s in(-1,1): blob(np.array([cx+s*.158,y0+.075,cz-.10]),.055,.105,.2,wr=.003,seed=12+s,n=12,q=21,taper=.05)
    # srolovana deka dole
    q_=[]; R=.05
    for x in np.linspace(-.17,.17,15): q_.append(x)
    P=np.zeros((17,19,3));U=np.zeros((17,19,2)); xs=[-.17]+q_+[.17]
    for i,x in enumerate(xs):
        r=R*(.15 if i in(0,16) else 1)*(1-.06*(abs(abs(x)-.09)<.02))
        for j in range(19): g=j/18*2*math.pi; P[i,j]=(cx+x,y0+.075+r*math.cos(g),cz-H/2-.038+r*math.sin(g)); U[i,j]=(x/.12,g/2/math.pi*3)
    grid(P,U,2,rig)
    for s in(-1,1): tube([(cx+s*.09,y0+.075+(R+.004)*math.cos(g),cz-H/2-.038+(R+.004)*math.sin(g)) for g in np.linspace(0,2*math.pi,17)],.0045)
    # svisle popruhy pres viko a prezky
    for s in(-1,1):
        pth=[]; 
        for z in np.linspace(top+.015,cz-.02,12): pth.append(np.array([cx+s*.075,y0+.17 if z<top-.03 else y0+.17-.02*((z-top+.03)/.045)**2,z]))
        n_=len(pth); ribbon(pth,[np.array([1.,0,0])]*n_,[np.array([0,1.,0])]*n_,[.022]*n_,[.0025]*n_,rig)
        blob(np.array([cx+s*.075,y0+.176,top-.13]),.034,.012,.044,ex=6,ez=6,wr=0,n=8,q=17,taper=0,mat=3)
    tube([(cx+.045*math.cos(g),y0+.03,top+.012+.032*math.sin(g)) for g in np.linspace(math.pi,0,11)],.006)
    # ramenni popruhy: paprsky z trupu ven, pak vyhlazeni
    kd=__import__('mathutils').kdtree.KDTree(len(V))
    ok_=[i for i in range(len(V)) if not any(a in D[i] for a in AR) and 'Head' not in D[i] and 'Hair' not in D[i]]
    for i in ok_: kd.insert(Vector(V[i]),i)
    kd.balance()
    def bw(p):
        _,i,_=kd.find(Vector(p)); w={k:x for k,x in WG[i] if 'Arm' not in k and 'Hand' not in k and 'Hair' not in k}; s=sum(w.values()) or 1
        return {k:x/s for k,x in w.items()} if w else {SP:1.}
    cl=hb('Bip01 L UpperArm'); hw_=abs(cl[0]-cx)
    for s in(-1,1):
        c0=np.array([cx+s*hw_*.56,neck[1]-.02,neck[2]-.15]); pts=[];nr=[]
        for g in np.linspace(62,205,16):   # 90 = nahoru, 180 = vpred (-Y)
            a=math.radians(g); d=np.array([s*.10*math.sin(a),math.cos(a),math.sin(a)]); p=out(c0,d)
            if p is not None: pts.append(p); nr.append(d/np.linalg.norm(d))
        zc=c0[2]
        for g in np.linspace(20,160,9):    # pod pazi: vodorovne paprsky zepredu dozadu
            a=math.radians(g); d=np.array([s*math.sin(a),-math.cos(a),0]); z=zc-.10-.17*(g-20)/140; p=out((cx+s*.03,neck[1]-.01,z),d,.26)
            if p is not None: pts.append(p); nr.append(d)
        pts=[np.array([cx+s*hw_*.5,y0+.012,top-.075])]+pts+[np.array([cx+s*.13,y0+.02,cz-H*.36])]; nr=[np.array([0,-.3,1.])]+nr+[np.array([s*.9,0,-.2])]
        pts=np.array(pts); nr=np.array(nr)
        for _ in range(3): pts[1:-1]=np.maximum(0,1)*(pts[:-2]+2*pts[1:-1]+pts[2:])/4; nr[1:-1]=(nr[:-2]+2*nr[1:-1]+nr[2:])/4
        fine=np.linspace(0,len(pts)-1,58); I=np.arange(len(pts)); pts=np.stack([np.interp(fine,I,pts[:,k]) for k in range(3)],1); nr=np.stack([np.interp(fine,I,nr[:,k]) for k in range(3)],1)
        for _ in range(4): pts[1:-1]=(pts[:-2]+2*pts[1:-1]+pts[2:])/4
        nr/=np.linalg.norm(nr,axis=1,keepdims=True)
        # po vyhlazeni vratit nad povrch
        for i in range(1,len(pts)-1):
            loc,no,_,ds=bv.find_nearest(Vector(pts[i]))
            if loc is not None:
                sd=(pts[i]-np.array(loc))@nr[i]
                if sd<.004: pts[i]=pts[i]+nr[i]*(.004-sd)
        T=np.gradient(pts,axis=0); T/=np.linalg.norm(T,axis=1,keepdims=True); SD=np.cross(T,nr); SD/=np.linalg.norm(SD,axis=1,keepdims=True); f=np.linspace(0,1,len(pts)); k=np.clip((f-.52)/.08,0,1)
        W=[bw(p) for p in pts]
        for _ in range(10):   # plynule vahy podel popruhu, jinak se pri behu lame
            W=[{k:sum(q.get(k,0)*c for q,c in((W[max(i-1,0)],.25),(W[i],.5),(W[min(i+1,len(W)-1)],.25))) for k in set(W[max(i-1,0)])|set(W[i])|set(W[min(i+1,len(W)-1)])} for i in range(len(W))]
        ribbon(pts,SD,nr,.058*(1-k)+.024*k,.010*(1-k)+.0028*k,W)
    o=bpy.data.objects.new(f'{name}_Pack',bpy.data.meshes.new(f'{name}_Pack')); bpy.context.collection.objects.link(o); o.data.from_pydata([Vector(v) for v in vs],[],fs)
    for n in('Pack_fabric','Pack_strap','Pack_roll','Pack_buckle'): o.data.materials.append(bpy.data.materials.new(n))
    ul=o.data.uv_layers.new(name=m.uv_layers.active.name).data
    for p,u,k in zip(o.data.polygons,uvs,mi):
        p.material_index=k
        for l,q in zip(p.loop_indices,u): ul[l].uv=q
    for i,w in enumerate(ws):
        for k,x in w.items(): VG(o,k).add([i],x,'REPLACE')
    bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.0002); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(o.data); bm.free()
    o.parent=arm; o.matrix_parent_inverse=arm.matrix_world.inverted(); return o
pk=pack() if name.startswith('Player') else None
l1=dup('LOD1')
for k in list(l1.data.shape_keys.key_blocks): 
    if k.name not in('Basis','JawOpen','BlinkL','BlinkR'): l1.shape_key_remove(k)
l2=dup('LOD2'); l2.shape_key_clear(); select(l2)
for m in list(l2.modifiers): l2.modifiers.remove(m)
d=l2.modifiers.new('d','DECIMATE'); d.ratio=.33; bpy.ops.object.modifier_apply(modifier='d')
bpy.data.objects.remove(me)
for o in [q for q in (l0,l1,l2,st,pk) if q]:
    for m in list(o.modifiers): o.modifiers.remove(m)
    a=o.modifiers.new('Armature','ARMATURE'); a.object=arm
    if o is not st:
        for p in o.data.polygons: p.use_smooth=True
    select(o); bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL',limit=4); bpy.ops.object.vertex_group_normalize_all(lock_active=False)
    print('LOD',o.name,sum(len(p.vertices)-2 for p in o.data.polygons),'h',round(o.dimensions.z,3))
# normaly vlasovych karet od stredu hlavy: osvetli se jako jeden objem, ne jako cerne listy
for o in (l0,l1,l2):
    d=o.data; cn=np.array([c.vector[:] for c in d.corner_normals]); R3=mw[:3,:3]; Ri=np.linalg.inv(R3)
    for p in d.polygons:
        if d.materials[p.material_index].name.endswith('_opacity'):
            for l,i in zip(p.loop_indices,p.vertices): q=R3@np.array(d.vertices[i].co[:])+mw[:3,3]; q=(q-SC)/np.array([.082,.105,.115])**1.0; q[2]=max(q[2],-.4)+.25; q=Ri@q; cn[l]=q/np.linalg.norm(q)
    d.normals_split_custom_set([Vector(c) for c in cn])
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx',use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,mesh_smooth_type='OFF',use_mesh_modifiers=False,apply_scale_options='FBX_SCALE_UNITS',armature_nodetype='NULL',use_armature_deform_only=False)
bpy.ops.wm.save_as_mainfile(filepath=f'{out}/{name}.blend')
