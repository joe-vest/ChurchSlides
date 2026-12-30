# Draws the sample Library's six backgrounds (C11.6): python backgrounds.py <output folder>. Needs numpy, scipy and Pillow.
import numpy as np, sys
from PIL import Image, ImageFilter, ImageDraw
from scipy.ndimage import gaussian_filter as G
W,H=1920,1200; D=sys.argv[1]
y,x=np.mgrid[0:H,0:W].astype(np.float32); u=x/W; v=y/H
rng=np.random.default_rng(7)
def hx(s): return np.array([int(s[i:i+2],16) for i in(1,3,5)],np.float32)
def grad(t,stops):
    p=[s[0] for s in stops]; c=np.array([hx(s[1]) for s in stops]); return np.stack([np.interp(t,p,c[:,k]) for k in range(3)],-1).astype(np.float32)
def noise(s,seed=0):
    n=G(np.random.default_rng(seed).standard_normal((H,W)).astype(np.float32),s,mode='wrap'); return n/np.abs(n).max()
def mix(a,c,m): return a*(1-m[...,None])+hx(c)*m[...,None]
def vig(a,k,cx=.5,cy=.5): 
    r=np.clip(((u-cx)**2*1.6+(v-cy)**2*1.6),0,1); return a*(1-k*r)[...,None]
def rays(cx,cy,seed,n=9):
    th=np.arctan2(v*H-cy*H,u*W-cx*W); r=np.random.default_rng(seed); o=np.zeros_like(th)
    for k in range(n): o+=r.uniform(.4,1)*np.cos(th*r.integers(5,26)+r.uniform(0,6.28))
    o=(o-o.min())/(o.max()-o.min()); d=np.hypot((u-cx)*1.6,v-cy); return o**1.6, d
def save(a,n,q=86):
    a=a+rng.normal(0,.9,(H,W,1)); Image.fromarray(np.clip(a,0,255).astype(np.uint8)).save(f'{D}/{n}.jpg',quality=q,optimize=True,progressive=True)
# parchment
a=grad(np.clip(v*.6+u*.4,0,1),[(0,'#FBF5E6'),(.55,'#F4EAD3'),(1,'#EBD9B2')])
o,d=rays(.12,-.15,3); a=mix(a,'#FFFDF6',np.clip(o*np.exp(-d*1.1)*1.0,0,.8))
a+= (noise(60,1)*7+noise(14,2)*3+noise(1.2,3)*2.2)[...,None]*np.array([1,1,.85])
a=vig(a,.10,.45,.4)*np.array([1.0,.985,.945]); save(a,'parchment')
# evening: deep blue, warm glow and bokeh
a=grad(v,[(0,'#0A1A38'),(.6,'#123059'),(1,'#1B3F6B')]); g=np.exp(-(((u-.85)/.42)**2+((v-1.02)/.5)**2)); a=mix(a,'#D9A24A',g*.55)
b=np.zeros((H,W),np.float32); im=Image.new('L',(W,H)); 
for i in range(46):
    r=int(rng.uniform(14,74)); t=Image.new('L',(W,H)); dr=ImageDraw.Draw(t); cx=W*np.clip(rng.normal(.82,.22),0,1.05); cy=H*np.clip(rng.normal(.9,.2),.35,1.1)
    dr.ellipse([cx-r,cy-r,cx+r,cy+r],fill=int(rng.uniform(14,46))); b+=np.asarray(t.filter(ImageFilter.GaussianBlur(r*.09)),np.float32)
a=a+(np.clip(b,0,110)/255)[...,None]*np.array([255,205,130])*.9; a=vig(a,.45,.6,.6); save(a,'evening')
# dawn hills
a=grad(v/.72,[(0,'#3E6A96'),(.45,'#9DB8CC'),(.75,'#F3D3A4'),(1,'#FBE6BF')]); s=np.exp(-(((u-.68)*1.6)**2+(v-.56)**2)/.035); a=mix(a,'#FFF6DA',np.clip(s,0,1)*.95)
cl=np.clip(G(np.random.default_rng(5).standard_normal((H,W)),(9,120))*60-.35,0,1)*np.clip(.6-v,0,1)*1.3; a=mix(a,'#FFF1DC',np.clip(G(cl,(5,30))*.8,0,.4))
cols=['#C9BFA9','#A3ABA0','#76897F','#4C675C','#2B463C','#172C26']; base=[.60,.655,.71,.775,.85,.93]
for k,(c,bh) in enumerate(zip(cols,base)):
    r=np.random.default_rng(20+k); xs=np.arange(W)/W; hgt=sum(r.uniform(.4,1)/(j**1.25)*np.sin(xs*j*3.1+r.uniform(0,6.28)) for j in range(1,9)); hgt=bh-hgt*.022*(1+.25*k)
    m=np.clip((y-hgt*H)/2.5,0,1); dep=np.clip((v-hgt)/.16,0,1); col=hx(c)*(1-.0)+(hx('#F0DDBE')-hx(c))*(.34*(1-k/6)*dep)[...,None]; a=a*(1-m[...,None])+col*m[...,None]
save(vig(a,.12),'dawn')
# linen: soft sage/stone for sermon
a=grad(np.clip(u*.5+v*.5,0,1),[(0,'#F3F4EE'),(1,'#D9DFD3')]); hf=G(np.random.default_rng(1).standard_normal((H,W)),(.6,26)); vf=G(np.random.default_rng(2).standard_normal((H,W)),(26,.6)); a+=((hf/hf.std()+vf/vf.std())*1.5)[...,None]; a=vig(a,.18)
m=np.clip((26-x)/1.2,0,1); a=mix(a,'#4C675C',m); save(a,'linen')
# communion: burgundy with a low candle glow
a=grad(v,[(0,'#2A0A12'),(.6,'#4A1420'),(1,'#5E1C28')]); g=np.exp(-(((u-.5)/.5)**2+((v-1.05)/.55)**2)); a=mix(a,'#C9803F',g*.42); o,d=rays(.5,1.15,11); a=mix(a,'#E0A060',o*np.exp(-d*1.6)*.35); a+=(noise(90,6)*6)[...,None]; save(vig(a,.5,.5,.6),'communion')
# christmas night
a=grad(v,[(0,'#050E24'),(.55,'#10274C'),(.85,'#2C4E78'),(1,'#53749A')])
st=np.zeros((H,W),np.float32); n=620; sx=rng.integers(0,W,n); sy=(rng.random(n)**1.5*H*.8).astype(int); st[sy,sx]=rng.random(n)**3*255; a+= (np.clip(G(st,.9)*4.2+G(st,3)*7,0,235))[...,None]
sxx,syy=.79,.17; dx=(u-sxx)*W; dy=(v-syy)*H; r=np.hypot(dx,dy)
star=np.exp(-r/7)*1.6+np.exp(-r/70)*.42+np.exp(-np.abs(dx)/1.9)*np.exp(-np.abs(dy)/95)+np.exp(-np.abs(dy)/1.9)*np.exp(-np.abs(dx)/60); a=a*(1-np.clip(star,0,1))[...,None]+hx('#FFF7E0')*np.clip(star,0,1)[...,None]
for k,(c,bh) in enumerate([('#6E8BAD',.86),('#3B587C',.905),('#152B4A',.95)]):
    q=np.random.default_rng(50+k); xs=np.arange(W)/W; h=bh-.02*sum(q.uniform(.4,1)/j*np.sin(xs*j*2.6+q.uniform(0,6.28)) for j in range(1,6)); mm=np.clip((y-h*H)/2,0,1); a=mix(a,c,mm)
save(a,'christmas')
