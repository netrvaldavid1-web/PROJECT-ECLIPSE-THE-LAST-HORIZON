import numpy as np,sys
from PIL import Image,ImageFilter
O=sys.argv[1]; N=1024; r=np.random.default_rng(3); y,x=np.mgrid[0:N,0:N]/N
def fb(a,s): f=np.fft.fft2(a); k=np.fft.fftfreq(N)[:,None]**2+np.fft.fftfreq(N)[None]**2; return np.real(np.fft.ifft2(f*np.exp(-2*(np.pi*s)**2*k)))
def nz(s): a=fb(r.standard_normal((N,N)),s); return a/a.std()
def nor(h,k): gx=(np.roll(h,-1,1)-np.roll(h,1,1))*k; gy=(np.roll(h,-1,0)-np.roll(h,1,0))*k; n=np.stack([-gx,gy,np.ones_like(h)],-1); return n/np.linalg.norm(n,axis=-1,keepdims=True)
def save(n,h,col,smo,k):
    Image.fromarray((np.clip(col,0,1)*255).astype(np.uint8)).save(f'{O}/{n}_BC.jpg',quality=93); Image.fromarray(((nor(h,k)*.5+.5)*255).astype(np.uint8)).save(f'{O}/{n}_N.jpg',quality=93)
    m=np.zeros((N,N,4),np.uint8); m[...,1]=0; m[...,2]=255; m[...,3]=(np.clip(smo,0,1)*255); Image.fromarray(m).save(f'{O}/{n}_M.png')
def weave(T):
    u=x*T; v=y*T; iu=np.floor(u).astype(int); iv=np.floor(v).astype(int); fu=u-iu-.5; fv=v-iv-.5; over=(iu+iv)%2==0
    w1=np.sqrt(np.clip(1-(fu*2)**2,0,1))*(.6+.4*np.cos(fv*np.pi)); w2=np.sqrt(np.clip(1-(fv*2)**2,0,1))*(.6+.4*np.cos(fu*np.pi)); a=r.normal(0,1,T)[iu%T]*over+r.normal(0,1,T)[iv%T]*~over
    fibre=np.where(over,np.sin((fu*6+fv*1.5)*2*np.pi),np.sin((fv*6+fu*1.5)*2*np.pi)); return np.where(over,w1,w2),a,fibre
h,a,f=weave(96); dirt=nz(60)*.5+nz(20)*.3; wear=np.clip(nz(35)-1,0,1)
c=np.array([.345,.355,.285])*(1+.05*a+.05*f*h+.06*dirt)[...,None]*(.62+.5*h)[...,None]; c+=wear[...,None]*.05
save('Pack_fabric',h+.1*f,c,.30+.12*h-.05*dirt,1.6)
h,a,f=weave(64); rib=.5+.5*np.cos(x*2*np.pi*10); c=np.array([.17,.17,.165])*(1+.06*a+.08*f*h+.05*dirt)[...,None]*(.65+.45*h)[...,None]; save('Pack_strap',h*.7+rib*.5,c,.33+.1*h,1.5)
g=nz(2.2)*.5+nz(5)*.6+nz(1)*.35; c=np.array([.44,.36,.27])*(1+.07*g+.05*dirt)[...,None]; st=(np.abs(y-.5)<.06); c[st]*=np.array([.42,.40,.42]); save('Pack_roll',g*.25,c,.12+0*g,1.6)
