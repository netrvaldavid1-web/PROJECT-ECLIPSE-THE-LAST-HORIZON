# Vlastni bezesva textura kuze (4,5 cm, 2048 px): rysky, pory, pigment, prokrveni, lesk. Autor: projekt, zadna cizi data.
import sys,numpy as np
from PIL import Image
_f=np.fft.fftfreq(2048)
def gf(a,s,mode=None):
    g=np.exp(-2*(np.pi*s*_f)**2); return np.fft.ifft2(np.fft.fft2(a)*g[None,:]*g[:,None]).real
class cKDTree:
    # nejblizsi body na torusu: body lezi po jednom v bunkach mrizky, staci okoli 5x5
    def __init__(s,p,boxsize): s.p=p.astype(np.float32); s.n=int(round(len(p)**.5)); s.b=boxsize
    def query(s,q,k=1,workers=0):
        q=q.astype(np.float32); n=s.n; c=np.floor(q/s.b*n).astype(np.int32); D=np.full((len(q),k),1e9,np.float32); I=np.zeros((len(q),k),np.int32)
        for dy in range(-2,3):
            for dx in range(-2,3):
                i=((c[:,1]+dy)%n)*n+(c[:,0]+dx)%n; v=np.abs(s.p[i]-q); v=np.minimum(v,s.b-v); d=np.hypot(v[:,0],v[:,1])
                for j in range(k):
                    m=d<D[:,j]; t=D[m,j].copy(); ti=I[m,j].copy(); D[m,j]=d[m]; I[m,j]=i[m]; d=d.copy(); i=i.copy(); d[m]=t; i[m]=ti
        return (D[:,0],I[:,0]) if k==1 else (D,I)
out=sys.argv[1]; N=2048; MM=45.0; rng=np.random.default_rng(20341017)
yy,xx=np.mgrid[0:N,0:N]; P=np.stack([xx,yy],-1).reshape(-1,2)/N*MM
def noise(sig): 
    a=gf(rng.standard_normal((N,N)),sig,mode='wrap'); return a/a.std()
def grid(sp,j):
    n=int(round(MM/sp)); g=(np.stack(np.meshgrid(np.arange(n),np.arange(n)),-1).reshape(-1,2)+.5)*MM/n; g[:,0]+=(np.arange(len(g))//n%2)*MM/n*.5
    return (g+rng.normal(0,j*sp,g.shape))%MM
wx,wy=noise(26)*.16,noise(26)*.16; Q=(P+np.stack([wx,wy],-1).reshape(-1,2))%MM   # zprohybani rysek
def vor(sp,j,st=1.0):
    # protazene bunky: tah kuze podel jednoho smeru (celociselne kvuli bezesvosti)
    pts=grid(sp,j); d,i=cKDTree(pts,boxsize=MM).query(Q,k=3,workers=-1); return d.reshape(N,N,3),i.reshape(N,N,3)
d,i=vor(.95,.26); e=d[...,1]-d[...,0]; fur1=np.exp(-(e/.085)**2); dome1=np.clip(1-(d[...,0]/.62)**2,0,1); cell=rng.random(i.max()+1)[i[...,0]]
d2,i2=vor(.42,.28); fur2=np.exp(-((d2[...,1]-d2[...,0])/.05)**2); dome2=np.clip(1-(d2[...,0]/.3)**2,0,1)
amp=np.clip(.75+.3*noise(60),.25,1.3)
pp=grid(1.35,.3); pr=rng.uniform(.055,.15,len(pp)); pd,pi=cKDTree(pp,boxsize=MM).query(P,k=1,workers=-1); r=pr[pi].reshape(N,N); pd=pd.reshape(N,N)
pore=np.exp(-(pd/r)**2.4)*np.clip((r-.05)/.07,.2,1); rim=np.exp(-((pd-r*1.5)/(r*.6))**2)*.12
h=.55*dome1*amp+.28*dome2-.62*fur1*amp-.3*fur2-1.15*pore+rim+.10*cell+.05*noise(1.2)+.10*noise(9)
h=gf(h,.8,mode='wrap'); k=N/MM*.030   # vyska rysek ~0,03 mm
gx=(np.roll(h,-1,1)-np.roll(h,1,1))/2*k; gy=(np.roll(h,-1,0)-np.roll(h,1,0))/2*k
n=np.stack([-gx,gy,np.ones_like(gx)],-1); n/=np.linalg.norm(n,axis=-1,keepdims=True)
cav=np.clip(.30*fur1*amp+.14*fur2+.75*pore,0,1)
blood=np.clip(.5+.22*noise(95)+.13*noise(28),0,1); mel=np.clip(.5+.2*noise(70)+.1*noise(16),0,1)
fp=rng.random((26,2))*MM; fr=rng.uniform(.25,.75,26); fd=np.full((N,N),0.)
for c,q in zip(fp,fr):
    dd=np.abs(P-c); dd=np.minimum(dd,MM-dd); fd=np.maximum(fd,(np.exp(-(np.hypot(dd[:,0],dd[:,1]).reshape(N,N)/q)**2.5)*rng.uniform(.25,.7)))
fd*=np.clip(1+.35*noise(5),.3,1.4)
c=np.ones((N,N,3))
c*=1-cav[...,None]*np.array([.16,.27,.30])                       # rysky a pory tmavsi a teplejsi
c*=1+(blood-.5)[...,None]*np.array([.05,-.13,-.11])              # prokrveni
c*=1-(mel-.5)[...,None]*np.array([.08,.13,.17])                  # pigment
c*=1-fd[...,None]*np.array([.16,.27,.33])                        # drobne pihy
c*=1+.018*noise(1)[...,None]; c/=c.mean((0,1))
sm=.5+.16*(dome1-dome1.mean())+.10*noise(40)*.5-.22*cav; sm+=.5-sm.mean()
Image.fromarray((np.clip(np.dstack([c*.5,sm]),0,1)*255+.5).astype(np.uint8)).save(f'{out}/Skin_Detail_CS.png',optimize=True)
Image.fromarray(((n*.5+.5)*255+.5).astype(np.uint8)).save(f'{out}/Skin_Detail_N.png',optimize=True)
# nahled: barva pleti, osvetleni z boku, vpravo 2x2 dlazdice
al=np.array([.80,.58,.47])**2.2; L=np.array([.55,.35,.76]); sh=np.clip(n@L,0,1)[...,None]; H=L+[0,0,1]; H/=np.linalg.norm(H); sp=np.clip(n@H,0,1)[...,None]**(60)*.10
im=np.clip(al*c*(sh*1.15+.15)+sp,0,1)**(1/2.2); a=Image.fromarray((im*255).astype(np.uint8)); v=Image.new('RGB',(1600,800)); v.paste(a.crop((0,0,800,800)),(0,0)); t=Image.new('RGB',(N*2,N*2)); [t.paste(a,(x*N,y*N)) for x in(0,1) for y in(0,1)]; v.paste(t.resize((800,800),Image.LANCZOS),(800,0)); v.save('skin.jpg',quality=92)
