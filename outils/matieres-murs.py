# Refait la planche des facades (kit0, kit1) : chaque matiere part d une hauteur, qui donne la couleur, le relief et la brillance.
# usage : python -X utf8 outils/matieres-murs.py        lit export/textures/kit*.png, ecrit textures/kit*_v2.png du jeu Godot
import numpy as np
from scipy.ndimage import gaussian_filter as G, zoom, distance_transform_edt as DT, map_coordinates
from PIL import Image
E='C:/dev/SahelRush-Unreal/export/textures/'; S='C:/dev/SahelRush-Windows/SahelRush/textures/'
R=np.random.default_rng(12)
def bruit(h,w,c,o=4): # bruit doux qui se raccorde ; c : nombre de taches
    r=np.zeros((h,w)); a=1; t=0
    for k in range(o):
        n=max(2,int(c*2**k)); m=max(2,int(round(c*2**k*h/w))); g=R.random((m,n)); y=np.arange(h)*m/h; x=np.arange(w)*n/w
        r+=a*map_coordinates(g,np.meshgrid(y,x,indexing='ij'),order=3,mode='grid-wrap'); t+=a; a*=.55
    r/=t; return (r-r.mean())/(r.std()+1e-6)
def grain(h,w,s=.7): g=G(R.standard_normal((h,w)),s,mode='wrap'); return g/g.std()
L=lambda v,a,b: np.clip((v-a)/(b-a),0,1)
def mix(a,b,k): return a*(1-k[...,None])+np.asarray(b)*k[...,None]
def joints(h,w,nx,ny,j,rond,decale=0.,tort=1.2): # distance au joint et numero de chaque piece ; les bords ondulent un peu
    y,x=np.meshgrid(np.arange(h)+.5,np.arange(w)+.5,indexing='ij'); x=x+bruit(h,w,nx*3,2)*tort; y=y+bruit(h,w,nx*3,2)*tort
    r=np.floor(y*ny/h); u=(x*nx/w+(r%2)*decale); c=np.floor(u)%nx; pw,ph=w/nx,h/ny
    fx,fy=(u%1)*pw,(y*ny/h%1)*ph; d=np.minimum(np.minimum(fx,pw-fx),np.minimum(fy,ph-fy)); k=(r%ny*nx+c).astype(int)%(nx*ny); return d-j/2,k,fx/pw,fy/ph,L(d-j/2,0,rond)**.6
def ombre(H,s=6,k=.9): return np.clip(1+k*(H-G(H,s,mode='wrap')),.45,1.25) # creux plus sombres
P={}
def briques(h,w,nx,ny,tons,joint,dec=.5,j=5,usure=.5):
    d,k,fx,fy,b=joints(h,w,nx,ny,j,5,dec); n=nx*ny; T=np.array(tons)[R.integers(0,len(tons),n)]*R.uniform(.80,1.16,(n,1)); pente=R.uniform(-.12,.12,(n,2))
    g,m=grain(h,w),bruit(h,w,6); trou=L(bruit(h,w,26,3),1.5,2.1); ecl=L(6-d+bruit(h,w,30,2)*3,0,5)*L(bruit(h,w,9,2),.3,1.)*usure
    H=b*(1+pente[k,0]*(fx-.5)*2+pente[k,1]*(fy-.5)*2)-trou*.35-ecl*.5+g*.05+bruit(h,w,40,2)*.05+R.uniform(-.1,.1,n)[k]*b
    C=T[k]*(1+.07*g+.07*bruit(h,w,18,3))[...,None]; C=mix(C,np.array(joint)*(1+.08*g)[...,None],1-L(b,.1,.6)); C=mix(C,np.array(joint)*1.08,np.clip(L(bruit(h,w,5,4),.9,2.)*.45,0,1)); return C*ombre(H)[...,None]*(1+.05*m)[...,None],H*3.2,np.clip(.86+.05*g,0,1)
def carreaux(h,w,nx,ny,tons,joint,j=4,mat=.28,var=.07,casse=.06,motif=None):
    d,k,fx,fy,b=joints(h,w,nx,ny,j,min(3.5,w/nx*.05),0,.18); n=nx*ny; T=np.array(tons)[R.integers(0,len(tons),n)]*R.uniform(1-var,1+var,(n,1)); inc=R.uniform(-.25,.25,(n,2)); g=grain(h,w)
    C=T[k] if motif is None else motif(fx,fy,k)*R.uniform(1-var,1+var,(n,1))[k]
    fis=np.zeros((h,w))
    for q in np.flatnonzero(R.random(n)<casse): a,o=R.uniform(0,3.1),R.uniform(-.15,.15); l=np.abs((fx-.5)*np.cos(a)+(fy-.5)*np.sin(a)+o+bruit(h,w,30,2)*.012); fis=np.maximum(fis,(k==q)*L(.014-l,0,.008))
    ecl=L(4-d+bruit(h,w,45,2)*2,0,3)*L(bruit(h,w,14,2),1.,1.6); H=b*(1+inc[k,0]*(fx-.5)+inc[k,1]*(fy-.5))-fis*.6-ecl*.5+bruit(h,w,22,2)*.025
    C=C*(1+.025*g+.03*bruit(h,w,10,3))[...,None]; C=mix(C,(.62,.57,.50),np.clip(ecl*.9,0,1)); sal=L(bruit(h,w,4,4),.2,2.)*.30+L(7-d,0,7)*.16; C=mix(C,(.40,.35,.28),sal); C=mix(C,np.array(joint)*(1+.1*bruit(h,w,30,2))[...,None],1-L(b,.05,.5)); C*=(1-fis*.6)[...,None]
    return C*ombre(H,4,.5)[...,None],H*2.2,np.clip(np.where(b>.4,mat+sal*.9+ecl*.5,.9),0,1)
def bois(h,w,n,tons,vert=False,jeu=3): # lames : veines etirees, noeuds, bouts grises
    if vert: a,b,c=bois(w,h,n,tons,False,jeu); return a.transpose(1,0,2),b.T,c.T
    y,x=np.meshgrid(np.arange(h)+.5,np.arange(w)+.5,indexing='ij'); k=np.floor(y*n/h).astype(int)%n; f=(y*n/h)%1; ph=h/n; d=np.minimum(f,1-f)*ph-jeu/2; b=L(d,0,4)**.6
    dec=R.uniform(0,900,n)[k]; lg=map_coordinates(bruit(256,1024,5,3),[(y*1.6+k*37)%256,(x*.35+dec)%1024],order=1,mode='grid-wrap'); v=f*ph/ph*9+lg*1.3+R.uniform(0,9,n)[k]
    for q in range(n):
        for _ in range(R.integers(0,2)): cx,cy=R.uniform(.1,.9)*w,(q+R.uniform(.3,.7))*ph; r=np.hypot((x-cx)/3.,(y-cy)); v=v+(k==q)*2.6*np.exp(-(r/(ph*.16))**2)
    an=.5+.5*np.sin(v*6.28); fi=map_coordinates(grain(512,512,.8),[(y*1.)%512,(x*.06+dec)%512],order=1,mode='grid-wrap'); T=np.array(tons)[R.integers(0,len(tons),n)]*R.uniform(.82,1.15,(n,1))
    C=T[k]*(.78+.24*an+.09*fi)[...,None]; gris=L(bruit(h,w,4,4)+.5*fi,.5,2.2)*.45; C=mix(C,np.full(3,.52)*np.array([1.,.96,.90]),gris); H=b*(1+R.uniform(-.15,.15,n)[k])+.10*an+.10*fi-(1-b)*.6; C=C*(L(b,-.1,.7)*.85+.15)[...,None]; return C*ombre(H,5,.35)[...,None],H*2.2,np.clip(.62+.2*gris+.06*fi,0,1)
def store(h,w,n,ton,sale=.3): # rideau de fer : lames bombees, coulures, rouille, bosses
    y=np.arange(h)[:,None]+.5; f=np.repeat((y*n/h)%1,w,1); H=np.sin(np.pi*f)**.55; bo=bruit(h,w,3,2); col=map_coordinates(bruit(64,w,60,3),[np.repeat(np.arange(h)[:,None]*64/h*.25,w,1),np.tile(np.arange(w),(h,1))],order=1,mode='grid-wrap')
    C=np.array(ton)*(.50+.62*H)[...,None]*(1+.06*np.sin(np.pi*2*f)+.05*grain(h,w))[...,None]; ro=L(bruit(h,w,7,4)+.5*col+.5*(f<.2),1.15,2.1); C=mix(C,(.36,.20,.11),ro*.8); C=mix(C,(.42,.37,.30),L(col,.3,2.3)*sale); return C,H*2.4+bo*1.5,np.clip(.42+.4*ro+.1*L(col,0,2),0,1)
def enduit(a,prof=1.): # garde la teinte claire de la planche, ajoute taloche, fissures, retouches
    h,w=a.shape[:2]; t=bruit(h,w,9,5); g=grain(h,w,.8); y,x=np.meshgrid(np.arange(h),np.arange(w),indexing='ij'); tal=map_coordinates(bruit(256,256,40,2),[(y*.5+18*bruit(h,w,5,2))%256,(x*.16+18*bruit(h,w,5,2))%256],order=1,mode='grid-wrap')
    v=np.abs(bruit(h,w,3,4)); fi=L(.018-v*.5,0,.018)*L(bruit(h,w,2.5,2),.6,1.); rt=L(np.abs(bruit(h,w,4,3)),1.9,2.)
    C=a*(1+.022*t+.022*g+.007*tal-.42*fi*prof)[...,None]; C=mix(C,a.mean((0,1))*.90,rt*.35); return C,(.10*t+.16*g+.07*tal-1.1*fi+.35*rt)*1.5,np.clip(.90+.03*t,0,1)
def creuser(a,force=3.,s=1.2,sale=.25): # portes et panneaux deja dessines : le trait devient un vrai creux, avec ombre, usure et mains sales
    h,w=a.shape[:2]; l=a.mean(2); H=G(l,s)-G(l,14); b=bruit(h,w,6,4); C=a*(1+np.clip((H-G(H,5))*1.6,-.35,.2)+.03*grain(h,w)+.03*b)[...,None]; y=np.linspace(0,1,h)[:,None]; us=L(b+y*.9,1.,2.4)*sale*1.6; return mix(C,(.42,.36,.29),us),H*force*3+.06*b,np.clip(.55+.4*us,0,1)
def rayon(a): # etageres : chaque planche fait de l ombre, les boites ne sont plus unies
    h,w=a.shape[:2]; l=a.mean(2); pl=G(a[...,0]-a[...,2],1)*0; H=G(l,1.5)-G(l,10); C=a*(1+.10*bruit(h,w,30,3)+.05*grain(h,w))[...,None]; x=np.abs(np.linspace(-1,1,w))[None]; C=C*(1-.28*x**3)[...,None]*np.clip(1+(H-G(H,6))*1.5,.6,1.2)[...,None]; return mix(C,C.mean(2,keepdims=True)*np.array([1.02,1.,.94]),np.full((h,w),.22)),H*3,np.full((h,w),.6)
def vitre(a,rid): # verre : fond sombre, leger degrade, poussiere en bas et aux coins ; rideau en vrais plis
    h,w=a.shape[:2]; y,x=np.meshgrid(np.linspace(0,1,h),np.arange(w),indexing='ij'); C=np.ones((h,w,3))*np.array([.085,.115,.135])*(1.25-.7*y+.05*bruit(h,w,4,3))[...,None]; po=L(y+.10*bruit(h,w,8,4),.72,1.15)*.30+L(bruit(h,w,30,3),1.3,2.6)*.10; C=mix(C,(.52,.47,.39),po); H=np.zeros((h,w)); ru=.10+po*.9
    for x0,x1,t in rid:
        u=(x-x0)+bruit(h,w,5,2)*2.5+6*np.sin(y*3+x0); f=.5+.5*np.sin(u*2*np.pi/24+1.2*np.sin(u*.045)); m=((x>=x0)&(x<x1)).astype(float); lu=(.42+.62*f**.8)*(1.05-.35*y); q=np.array(t)*lu[...,None]*(1+.05*grain(h,w))[...,None]; C=mix(C,q,m); H=H+m*f*1.4; ru=np.where(m>0,.85,ru); om=L(x1+16-x,0,16)*(x>=x1)+L(x-x0+16,0,16)*(x<x0); C*=(1-.45*om)[...,None]
    return C,H,np.clip(ru,0,1)
def zellige(c1,c2,c3,fond):
    def m(fx,fy,k):
        x,y=np.abs(fx-.5),np.abs(fy-.5); r=np.hypot(x,y); et=np.minimum(np.maximum(x,y),(x+y)/1.414); C=np.ones(fx.shape+(3,))*np.array(fond); C=mix(C,c3,L(.05-np.abs(np.hypot(.5-x,.5-y)-.13),0,.02))
        for s,t in ((.43,c1),(.385,fond),(.365,c2),(.25,fond),(.235,c3),(.13,c1),(.07,fond)): C=mix(C,t,L(s-et+.012*np.cos(np.arctan2(fy-.5,fx-.5)*8),0,.012))
        return C
    return m
def poser(n,x0,y0,x1,y1,r):
    C,H,Q=r; A,N,Z=P[n]; A[y0:y1,x0:x1]=np.clip(C,0,1); gx=(np.roll(H,-1,1)-np.roll(H,1,1)); gy=(np.roll(H,-1,0)-np.roll(H,1,0)); v=np.stack([-gx,gy,np.full_like(H,2.)],2); v/=np.linalg.norm(v,axis=2,keepdims=True); N[y0:y1,x0:x1]=v*.5+.5; Z[y0:y1,x0:x1]=Q[...,None]
for n in (0,1): P[n]=[np.array(Image.open(E+f'kit{n}{s}.png').convert('RGB'),float)/255 for s in ('','_n','_r')]
c=lambda n,x0,y0,x1,y1: P[n][0][y0:y1,x0:x1].copy()
def sur(n,b,f): poser(n,*b,f(c(n,*b)))
if __name__=='__main__':
    for b in ((0,0,640,640),(640,0,1280,640),(768,1408,1408,2048)): sur(0,b,enduit)
    for b in ((0,0,640,640),(640,0,1024,384),(0,1664,384,2048)): sur(1,b,enduit)
    poser(0,1280,0,1664,384,carreaux(384,384,8,8,[(.86,.86,.84),(.80,.81,.80),(.90,.89,.86),(.76,.78,.78)],(.50,.47,.42),2.5))
    sur(0,(1664,0,2048,768),creuser); poser(0,0,640,640,1280,store(640,640,32,(.80,.80,.79)))
    poser(0,640,640,1024,1152,vitre(c(0,640,640,1024,1152),[(0,138,(.78,.70,.55))]))
    poser(0,1024,1056,1664,1280,carreaux(224,640,10,4,[(.66,.60,.49),(.44,.40,.34)],(.33,.30,.26),3,.35,.1,.12,lambda fx,fy,k:np.array([(.67,.61,.50),(.43,.39,.33)])[((k//10)+(k%10))%2]))
    poser(0,1664,896,2048,1280,bois(384,384,6,[(.46,.30,.17),(.40,.25,.14),(.52,.35,.21)],True))
    poser(0,1664,1280,2048,1664,briques(384,384,4,8,[(.62,.58,.51),(.54,.51,.46),(.66,.61,.53)],(.47,.44,.39)))
    sur(0,(0,1280,768,1920),rayon); sur(0,(1664,1664,2048,2048),rayon)
    poser(1,1024,0,1536,512,carreaux(512,512,3,6,[(.84,.80,.71),(.80,.76,.68),(.87,.84,.76)],(.48,.43,.35),4,.45,.05,.1))
    poser(1,1536,0,2048,512,briques(512,512,5,10,[(.80,.74,.69),(.74,.68,.64),(.85,.80,.75),(.70,.66,.63)],(.56,.51,.46)))
    poser(1,0,640,512,1152,carreaux(512,512,4,4,[(1,1,1)],(.52,.49,.43),3,.16,.05,.1,zellige((.07,.38,.28),(.78,.38,.12),(.85,.66,.24),(.90,.86,.76))))
    poser(1,0,1152,512,1664,carreaux(512,512,4,4,[(1,1,1)],(.52,.50,.46),3,.16,.05,.1,zellige((.10,.24,.46),(.30,.55,.68),(.80,.58,.22),(.90,.88,.81))))
    poser(1,512,640,1024,1152,briques(512,512,4,15,[(.42,.38,.35),(.34,.32,.30),(.50,.46,.41),(.38,.33,.29)],(.20,.18,.16),.5,5,.8))
    poser(1,512,1152,1024,1664,store(512,512,24,(.84,.84,.83)))
    lames=bois(1278,512,28,[(.50,.27,.13),(.44,.23,.11),(.56,.32,.16),(.40,.22,.12)]); poser(1,1024,512,1536,1024,[v[:512] for v in lames]); poi=c(1,1362,1296,1376,1534); poser(1,1024,1024,1408,1790,[v[512:1278,:384] for v in lames]); P[1][0][1296:1534,1362:1376]=poi
    poser(1,1536,512,2048,1024,vitre(c(1,1536,512,2048,1024),[(0,122,(.66,.68,.66)),(430,512,(.66,.68,.66))]))
    poser(1,1536,1024,2048,1536,store(512,512,20,(.24,.24,.26),.15)); poser(1,384,1664,896,2048,vitre(c(1,384,1664,896,2048),[])); sur(1,(1536,1536,1920,2048),creuser)
    for n in (0,1):
        for s,a in zip(('','_n','_r'),P[n]): Image.fromarray((np.clip(a,0,1)*255+.5).astype('u1')).save(S+f'kit{n}{s}_v2.png',compress_level=6)
    a=[Image.open(S+f'kit{n}_v2.png').resize((900,900),Image.LANCZOS) for n in (0,1)]; o=Image.new('RGB',(1800,900)); [o.paste(i,(900*k,0)) for k,i in enumerate(a)]; o.save('C:/dev/SahelRush-Windows/SahelRush/_essais/kits_v2.jpg',quality=92)
