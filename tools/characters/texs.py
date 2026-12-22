# Rocketbox TGA -> herni textury: odstraneni znacek, prebarveni podle Character Bible, maska (R kuze, G AO, B oko, A hladkost)
import sys,glob,json,os
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
from concurrent.futures import ProcessPoolExecutor
OUT='tex'; U=2048/500
# (stred x, y, polomery) v souradnicich nahledu 500 px; zdroj detailu = posun
PATCH={'Lena':[(287,257,18,17,-74,0),(427-0-0,271,16,16,-4,-32)],'Felix':[(250,306,38,46,0,-196)],'Player01':[(250,270,14,24,0,-22)],'Player07':[(268,251,26,9,-46,-2)]}
PATCH['Lena'][1]=(82,271,1,1,0,0)
PATCH['Lena'][1]=(427-0,271,16,16,0,52)
SKIN={'Player10':[(0,140,160,262),(340,140,500,262),(225,220,275,270)],'Player02':[(220,225,275,272)],'Player06':[(215,215,275,275)],'Player08':[(225,225,275,290),(75,80,150,145),(350,80,425,145)],'Mara':[(70,70,150,145),(350,70,430,145)]}
def lum(a): return a@np.array([.2126,.7152,.0722],np.float32)
def hsv(a):
    mx=a.max(-1); mn=a.min(-1); d=mx-mn+1e-6; r,g,b=a[...,0],a[...,1],a[...,2]
    h=np.where(mx==r,((g-b)/d)%6,np.where(mx==g,(b-r)/d+2,(r-g)/d+4))*60; return h,d/(mx+1e-6),mx
def blur(m,r): return np.asarray(Image.fromarray((np.clip(m,0,1)*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r)),np.float32)/255
def patch(a,name):
    for x,y,rx,ry,dx,dy in PATCH.get(name,[]):
        s=a.shape[0]/500; x0,x1,y0,y1=[int(v*s) for v in(x-rx,x+rx,y-ry,y+ry)]; ox,oy=int(dx*s),int(dy*s)
        h,w=y1-y0,x1-x0; reg=a[y0:y1,x0:x1]; src=a[y0+oy:y1+oy,x0+ox:x1+ox].copy()
        u=np.linspace(0,1,w)[None,:,None]; v=np.linspace(0,1,h)[:,None,None]
        def coons(q):
            k=max(3,int(4*s/4)); L=q[:,:k].mean(1)[:,None]; R=q[:,-k:].mean(1)[:,None]; T=q[:k].mean(0)[None]; B=q[-k:].mean(0)[None]
            sm=lambda z,ax: (lambda w_: np.apply_along_axis(lambda c:np.convolve(np.pad(c,w_,mode='edge'),np.ones(2*w_+1)/(2*w_+1),'valid'),ax,z))(max(2,z.shape[ax]//6))
            L,R,T,B=sm(L,0),sm(R,0),sm(T,1),sm(B,1)
            return (1-u)*L+u*R+(1-v)*T+v*B-((1-u)*(1-v)*L[:1]+u*(1-v)*R[:1]+(1-u)*v*L[-1:]+u*v*R[-1:])
        new=coons(reg)+(src-coons(src)) if dy or name!='Lena' else src   # Lena: kapsa z druhe strany bundy
        e=np.minimum(np.minimum(u,1-u),np.minimum(v,1-v)); m=np.clip(e/.16,0,1)
        a[y0:y1,x0:x1]=reg*(1-m)+new*m
    return a
def rect(shape,rs):
    im=Image.new('L',(shape,shape)); d=ImageDraw.Draw(im); s=shape/500
    for r in rs: d.rectangle([v*s for v in r],fill=255)
    return np.asarray(im,np.float32)/255
def tint(a,m,c,g=1.0):
    l=lum(a)[...,None]; ref=np.median(l[m>.5]) if (m>.5).any() else .5
    t=np.array(c,np.float32)*np.power(np.clip(l/ref,0,3),g); m=m[...,None]; return a*(1-m)+np.clip(t,0,1)*m
def recolor(a,name):
    h,s,v=hsv(a); n=a.shape[0]
    blue=blur(((h>195)&(h<250)&(s>.45)&(v>.08)).astype(np.float32),1.2)
    if name=='Lena': a=tint(a,blue,(.075,.115,.205))
    if name=='Mara':
        top=rect(n,[(0,131,500,264),(138,0,352,388)]); sh=rect(n,[(140,190,356,500)])
        shirt=((h>170)&(h<260)&(s>.06)).astype(np.float32)*sh; jacket=top*(1-np.clip(blur(shirt,1.5)*1.6,0,1)); 
        a=tint(a,jacket,(.135,.137,.15),1.15); a=tint(a,blur(shirt,1.2),(.66,.46,.13))
    if name=='Player07': a=tint(a,blue,(.12,.165,.20)); g=rect(n,[(160,20,340,390)])*((s<.2)&(v>.45)); a=tint(a,blur(g,1),(.50,.30,.12))
    if name=='Felix': a=tint(a,blue,(.13,.25,.36))
    if name=='Player01':
        loud=blur((((h>165)&(h<215)&(s>.4))|((h>270)&(h<345)&(s>.3))).astype(np.float32),1.2); a=tint(a,loud,(.22,.29,.33))
    if name=='Tomas': a=tint(a,blur(((h>330)|(h<12))*(s>.55)*(v>.12)*rect(n,[(0,0,500,418)]),.8)*.45,(.38,.10,.09))
    l=lum(a)[...,None]; return np.clip(l+(a-l)*.94,0,1)
def load(p,mode='RGB'): return np.asarray(Image.open(p).convert(mode),np.float32)/255
def save(a,p,q=94): Image.fromarray((np.clip(a,0,1)*255+.5).astype(np.uint8)).save(p,quality=q,subsampling=0) if p.endswith('.jpg') else Image.fromarray((np.clip(a,0,1)*255+.5).astype(np.uint8)).save(p,optimize=True)
def poly(tris,n):
    im=Image.new('L',(n,n)); d=ImageDraw.Draw(im)
    for t in tris: d.polygon([(u*n,(1-v)*n) for u,v in t],fill=255)
    return np.asarray(im,np.float32)/255
CAP={'Tomas','Player07','Player09'}; BEARD={'Tomas','Player01','Player05','Player07','Player09'}
def ss(x,a,b): x=np.clip((x-a)/(b-a),0,1); return x*x*(3-2*x)
def rot(n):
    y,x=np.mgrid[0:n,0:n].astype(np.float32)/n; return x,y
def face(a,name,eyetris):
    # rozbor hlavy: vlasy, vousy, oboci, rty, smer chloupku, zornice
    n=a.shape[0]; l=lum(a); h,s,v=hsv(a); x,y=rot(n); hh=np.where(h>180,h-360,h)
    chk=(np.abs(np.abs(x-.5)-.09)<.03)&(np.abs(y-.345)<.02); L0=np.median(l[chk]); H0=np.median(hh[chk]); S0=np.median(s[chk])
    lb=blur(l,2.5); dark=1-ss(lb,.52*L0,.72*L0); pale=ss(hh-H0,7,13)*ss(lb,.1,.2)*(1-ss(np.abs(s-S0),.3,.45)); grey=1-ss(s,S0*.42,S0*.68)
    oval=((x-.5)/.15)**2+((y-.33)/.15)**2       # obdelnik tvare v UV
    isl=(y<.72)&~((y>.6)&(x<.36))
    hair=np.clip(np.maximum(dark,np.maximum(pale,grey*.9)),0,1)*isl
    scalp=blur(hair*(oval>1)*((y<.42)|(np.abs(x-.5)>.27)),3)*(y<.56)
    if name in CAP: scalp=scalp*(y>.25)*(y<.46)
    beard=np.zeros_like(l)
    if name in BEARD:
        en=blur(np.clip(np.abs(l-blur(l,5))*6,0,1),7); be=ss(en,.10,.19) if name=='Player05' else 1-ss(lb,.46*L0,.70*L0)
        beard=blur(be*(y>.335)*(y<.60)*(np.abs(x-.5)<.24)*(((x-.5)/.045)**2+((y-.33)/.03)**2>1)*(1-scalp),2)
    ref=blur(l,34); bz=(np.abs(y-.245)<.022)*(np.abs(np.abs(x-.5)-.068)<.052)
    brow=blur((1-ss(blur(l,1.5)/np.maximum(ref,.02),.62,.9))*bz,1.5)
    red=(a[...,0]-a[...,1])/(a.sum(-1)+.05); rb=blur(np.clip(red*3,0,1),3)/3; mz=np.clip(1.25-(((x-.5)/.068)**2+((y-.402)/.030)**2),0,1)
    r0=np.median(rb[chk]); lips=blur(ss(rb-r0,.02,.055)*np.clip(mz*3,0,1)*(1-beard*.7),3)
    g=blur(l,1.0); gx=np.gradient(g,axis=1); gy=np.gradient(g,axis=0); B=lambda q:np.asarray(Image.fromarray(q.astype(np.float32)).resize((n//8,n//8),Image.BOX).resize((512,512),Image.BICUBIC))
    th=.5*np.arctan2(2*B(gx*gy),B(gx*gx)-B(gy*gy))+np.pi/2     # osa vlasu kolmo na gradient (souradnice obrazku)
    # zornice: nejtmavsi misto v ostruvku oka
    e=np.array(eyetris).reshape(-1,2); em=poly(eyetris,n)>.5; c=np.array([e[:,0].min()+e[:,0].max(),2-(e[:,1].min()+e[:,1].max())])/2
    lb2=blur(l,5); w=np.where(em&(np.hypot(x-c[0],y-c[1])<.045),lb2,9); py,px=np.unravel_index(np.argmin(w),w.shape)
    yy,xx=np.mgrid[0:n,0:n]; rr=np.hypot(xx-px,yy-py); prof=np.array([l[(rr>=k)&(rr<k+1)].mean() for k in range(90)]); pr=np.convolve(prof,np.ones(5)/5,'same')
    ir=24+int(np.argmax(np.diff(pr[24:50]))); ring=(rr>ir*.5)&(rr<ir*.85); col=np.median(a[ring],0)
    return dict(scalp=scalp,beard=beard,brow=brow,lips=lips,theta=th,pupil=np.array([px/n,1-py/n]),iris=ir/n,icol=col)
EYECOL=dict(Lena=(.27,.34,.24),Mara=(.33,.20,.11),Tomas=(.30,.17,.09),Felix=(.25,.33,.40),Player02=(.24,.34,.43),Player04=(.26,.15,.08),Player05=(.27,.33,.37),Player06=(.28,.33,.20),Player08=(.34,.22,.12),Player10=(.23,.33,.42))
def eye_tex(name,col):
    N=1024; rng=np.random.default_rng(abs(hash(name))%1000+7); y,x=(np.mgrid[0:N,0:N]-N/2+.5)/N; r=np.hypot(x,y)/.25; t=np.arctan2(y,x)
    def nz(k,m): # sum periodicky v uhlu, nataženy podel polomeru
        o=np.zeros((N,N)); 
        for i in range(k,k*3,max(1,k//12)): o+=np.cos(i*t+rng.uniform(0,6.28)+m*np.sin(r*3+rng.uniform(0,6.28)))*rng.uniform(.3,1)
        return o/o.std()
    fib=.55*nz(24,1.5)+.6*nz(70,1.2)+.35*nz(150,.8); c=np.asarray(col)/max(col.max(),.05)*np.clip(col.max(),.24,.40)
    pup=.36+.012*nz(9,0); coll=np.exp(-((r-.52-.03*nz(14,0))/.10)**2)
    ir=c[None,None]*.82*(1+.23*fib[...,None])*(.80+.5*coll[...,None]*np.array([1.1,1.0,.8]))*(1.12-.35*r[...,None])
    ir*=(1-ss(r,.80,1.0)*.72)[...,None]; ir*=ss(r,pup-.03,pup+.05)[...,None]; ir=np.clip(ir,.008,1)
    vein=np.zeros((N,N))
    for _ in range(46):
        a0=rng.uniform(0,6.28); a0=a0 if rng.random()<.3 else (0 if rng.random()<.5 else np.pi)+rng.normal(0,.45); q=np.linspace(1.95,rng.uniform(1.25,1.7),220); aa=a0+np.cumsum(np.convolve(rng.normal(0,.03,240),np.ones(21)/21,'valid'))
        im=Image.new('L',(N,N)); ImageDraw.Draw(im).line([((.5+.25*b*np.cos(z))*N,(.5+.25*b*np.sin(z))*N) for b,z in zip(q,aa)],fill=255,width=int(rng.integers(1,4))); vein=np.maximum(vein,np.asarray(im,np.float32)/255*rng.uniform(.12,.5))
    vein=blur(vein,1.3)*ss(r,1.15,1.9)
    sc=np.array([.80,.745,.71])*(1-.10*ss(r,1.0,1.9)[...,None])*(1-np.array([.05,.17,.17])*ss(r,1.3,2.0)[...,None]); sc=sc*(1-vein[...,None]*np.array([.12,.55,.52]))
    k=ss(r,.93,1.09)[...,None]; o=ir*(1-k)+sc*k
    save(o,f'{OUT}/{name}_eye_BC.jpg',95)
    hgt=np.where(r<1.12,np.sqrt(np.clip(1-(r/1.12)**2,0,1))*.05,0)+.0006*fib*(r<.95); hgt=np.asarray(Image.fromarray(hgt.astype(np.float32)).filter(ImageFilter.GaussianBlur(5)) if False else hgt)
    gx=np.gradient(hgt,axis=1)*N*.55; gy=np.gradient(hgt,axis=0)*N*.55; m=np.hypot(gx,gy); f=np.minimum(1,.55/np.maximum(m,1e-6)); n=np.stack([-gx*f,gy*f,np.ones_like(gx)],-1); n/=np.linalg.norm(n,axis=-1,keepdims=True); n=blur3(n*.5+.5,2.2)
    save(n,f'{OUT}/{name}_eye_N.jpg',96)
    M=np.stack([(.55*k[...,0]),np.zeros((N,N)),np.ones((N,N)),.97-.10*k[...,0]],-1); Image.fromarray((M*255).astype(np.uint8)).resize((512,512),Image.BOX).save(f'{OUT}/{name}_eye_M.png',optimize=True)
def blur3(n,r): return np.stack([blur(n[...,i],r) for i in range(3)],-1)
def run(l):
    name,c=l; D=f'src/{c}'; m=json.load(open(f'out/{name}_masks.json')); log=[name]
    for part in('body','head'):
        f=glob.glob(f'{D}/*_{part}_color*.tga')[0]; a=load(f); N=load(glob.glob(f'{D}/*_{part}_normal.tga')[0]); S=load(glob.glob(f'{D}/*_{part}_specular.tga')[0])
        N=N.copy(); p,q=-(N[...,0]*2-1),(N[...,1]*2-1); cc=np.corrcoef((p[1:,1:]-p[:-1,1:]).ravel(),(q[1:,1:]-q[1:,:-1]).ravel())[0,1]
        if part=='body': a=patch(a,name); N=patch(N,name); S=patch(S,name); a=recolor(a,name)
        else: g=lum(a)[...,None]; a=np.clip(g+(a-g)*.92,0,1)
        n=a.shape[0]; h,s,v=hsv(a); likely=((h<45)|(h>345))&(s>.18)&(s<.78)&(v>.25)
        sp=lum(S); hairm=np.zeros((n,n),np.float32); lips=hairm; ao=np.ones((n,n),np.float32)
        if part=='head':
            F=face(a,name,m['eye']); eye_tex(name,np.array(EYECOL.get(name,F['icol']))); hairm=np.clip(F['scalp']+F['beard']+F['brow'],0,1); lips=F['lips']
            np.savez(f'out/{name}_face.npz',**{k:(np.asarray(Image.fromarray(q.astype(np.float32)).resize((512,512),Image.BOX)) if getattr(q,'ndim',0)==2 and q.shape[0]>512 else q) for k,q in F.items()})
            log.append(f"iris {F['iris']*2048:.0f}px {F['icol'].round(2)} pupil {F['pupil'].round(3)}")
            sk=blur(((h<48)|(h>340)).astype(np.float32)*(v>.12),3)*(1-hairm)*rect(n,[(0,0,500,375)])
            if name in CAP: x_,y_=rot(n); sk*=(((x_-.5)/.27)**2+((y_-.40)/.24)**2<1)|(y_>.42)
            # vlasy a vousy: pramínky z jasu fotografie vystoupi i v normale
            hg=lum(a); hp=hg-blur(hg,6); gx=np.gradient(blur(np.clip(hp+.5,0,1),.7),axis=1)*7; gy=np.gradient(blur(np.clip(hp+.5,0,1),.7),axis=0)*7
            nn=N*2-1; nn[...,0]-=gx*hairm; nn[...,1]+=gy*hairm; nn/=np.linalg.norm(nn,axis=-1,keepdims=True)+1e-6; N=nn*.5+.5
        else: sk=np.clip(poly(m['hand'],n)*likely+rect(n,SKIN.get(name,[]))*likely,0,1); sk=blur(blur(sk,3),2)
        log.append(f'{part}: skin {sk.mean():.2f} hair {hairm.mean():.3f} lips {lips.mean():.4f}')
        sm=(.10+.45*sp)*(1-sk)+(.33+.32*sp)*sk; sm=sm*(1-hairm)+(.24+.25*sp)*hairm; sm=sm*(1-lips)+(.52+.2*sp)*lips
        mask=np.stack([sk,hairm,ao*(1-.0*sk),np.clip(sm,0,.95)],-1)
        im=Image.fromarray((mask*255).astype(np.uint8)).resize((1024,1024),Image.BOX); im.save(f'{OUT}/{name}_{part}_M.png',optimize=True)
        if part=='head': a=a*(1-lips[...,None]*np.array([.02,.10,.07]))
        save(a,f'{OUT}/{name}_{part}_BC.jpg'); save(N,f'{OUT}/{name}_{part}_N.jpg',95)
    for part in('opacity','glasses'):
        f=glob.glob(f'{D}/*_{part}_color.tga') if part=='opacity' else glob.glob(f'{D}/*_glasses_opacity_color.tga')
        f=[x for x in f if part=='glasses' or 'glasses' not in x]
        if f: im=Image.open(f[0]).convert('RGBA'); log.append(f'{part} {im.size}'); im.resize((1024,1024),Image.LANCZOS).save(f'{OUT}/{name}_{part}_BC.png',optimize=True)
    return ' | '.join(log)
if __name__=='__main__':
    os.makedirs(OUT,exist_ok=True); L=[l.split() for l in open('cast.txt')]
    if len(sys.argv)>1: L=[x for x in L if x[0] in sys.argv[1:]]
    with ProcessPoolExecutor(5) as e:
        for r in e.map(run,L): print(r)
    im=Image.new('RGB',(2000,1600)); im2=Image.new('RGB',(2000,500))
    for i,(r,_) in enumerate([l.split() for l in open('cast.txt')]):
        f=np.load(f'out/{r}_face.npz'); b=np.asarray(Image.open(f'{OUT}/{r}_head_BC.jpg').resize((512,512)),np.float32)/255*.55
        b[...,0]+=f['scalp']*.4+f['lips']*.6; b[...,1]+=f['brow']*.7+f['lips']*.6; b[...,2]+=f['beard']*.6
        im.paste(Image.fromarray((np.clip(b,0,1)*255).astype(np.uint8)).crop((0,0,512,384)).resize((400,300)),(i%5*400,i//5*300))
        im2.paste(Image.open(f'{OUT}/{r}_eye_BC.jpg').resize((250,250)),(i%8*250,i//8*250))
    im.crop((0,0,2000,900)).save('face.jpg',quality=90); im2.save('eyes.jpg',quality=92)
