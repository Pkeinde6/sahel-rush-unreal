# L homme scanne de deep3dstudio devient le personnage du joueur : os, poids, mains articulees, habit souple, marques effacees.
# Lancer dans ce dossier : python -X utf8 homme.py   (le modele d origine n est pas dans le depot, voir CREDITS.md)
import scipy.sparse.csgraph
from rig import *
c=np.array([-.007,0,-.038]); a=lambda x,y,h:np.array([x-.007,y,-h-.038]) # lu sur les photos : x de face, h de cote
A={'Pelvis':a(-.005,.92,.01),'Spine':a(-.005,1.02,-.01),'Spine1':a(-.01,1.13,-.02),'Spine2':a(-.01,1.25,-.01),'Neck':a(-.005,1.42,.01),'Head':a(0,1.5,-.045),'Haut':a(0,1.68,-.08),
'L Clavicle':a(.03,1.40,-.02),'L UpperArm':a(.185,1.365,-.035),'L Forearm':a(.225,1.095,-.065),'L Hand':a(.135,1.13,-.29),'L Doigts':a(.085,1.175,-.36),
'R Clavicle':a(-.04,1.40,.03),'R UpperArm':a(-.19,1.355,.085),'R Forearm':a(-.235,1.115,.175),'R Hand':a(-.238,.885,.125),'R Doigts':a(-.22,.80,.10),
'L Thigh':a(.085,.86,-.01),'L Calf':a(.065,.47,-.035),'L Foot':a(.045,.10,-.05),
'R Thigh':a(-.095,.86,.03),'R Calf':a(-.06,.50,.165),'R Foot':a(-.025,.119,.286)}
J,acc,out,G,img=lire('C:/dev/sahel-outils/gens/scans/homme223.glb'); _,_,p,g=out[0]; V=acc(p['attributes']['POSITION'])@g[:3,:3].T+g[:3,3]; V=V/100; N=acc(p['attributes']['NORMAL'])@g[:3,:3].T; N/=np.linalg.norm(N,axis=1,keepdims=True); U=acc(p['attributes']['TEXCOORD_0']).copy(); I=acc(p['indices']).reshape(-1,3); print(len(V),len(I),'uv',U.min(),U.max())
X='C:/dev/SahelRush-Unreal/export/gens'; sens(X+'/gestes.bytes'); B=gab(X+'/male_adult_12.corps'); 
for c_,pi_ in(('L',0),('R',21)): # la semelle garde l angle du modele, talon leve a droite
    q=np.radians(pi_); v_=B[I_[c_+' Toe0'],:3,3]-B[I_[c_+' Foot'],:3,3]; v_[0]*=.4; A[c_+' Toe0']=A[c_+' Foot']+np.array([v_[0],v_[1]*np.cos(q)-v_[2]*np.sin(q),v_[1]*np.sin(q)+v_[2]*np.cos(q)])
dl=B[I_['Pelvis'],:3,3]-(B[I_['L Thigh'],:3,3]+B[I_['R Thigh'],:3,3])/2; print('bassin au dessus des hanches, modele',dl.round(3)); A['Pelvis']=(A['L Thigh']+A['R Thigh'])/2+dl
M=cadre(B,A)
for o,f in(('L UpperArm','L Forearm'),('L Forearm','L Hand'),('R Thigh','R Calf'),('R Calf','R Foot')): print(o,'longueur scan',round(np.linalg.norm(A[o]-A[f]),3),'modele',round(np.linalg.norm(B[I_[o],:3,3]-B[I_[f],:3,3]),3))
ray={'Pelvis':(a(-.07,.9,.01),a(.07,.9,.01),.11),'Spine':(A['Spine'],A['Spine1'],.14),'Spine1':(A['Spine1'],A['Spine2'],.14),'Spine2':(A['Spine2'],A['Neck'],.14),'Neck':(A['Neck'],A['Head'],.06),'Head':(A['Head'],a(0,1.6,-.07),.09)}
for s in 'LR':
    f=lambda n:A[s+' '+n]; ray.update({s+' Clavicle':(f('Clavicle'),f('UpperArm')*.8+f('Clavicle')*.2,.055),s+' UpperArm':(f('UpperArm'),f('Forearm'),.05),s+' Forearm':(f('Forearm'),f('Hand'),.04),s+' Hand':(f('Hand'),f('Doigts'),.04),s+' Thigh':(f('Thigh')*.85+f('Calf')*.15,f('Calf'),.085),s+' Calf':(f('Calf'),f('Foot'),.055),s+' Foot':(f('Foot'),f('Toe0'),.045),s+' Toe0':(f('Toe0'),f('Toe0')+np.array([0,0,.06]),.04)})
W,n=chaleur(V,I,M,A,ray); print('points uniques',n); k=[I_[x] for x in ray]; w=np.zeros((len(V),len(NOMS))); w[:,k]=W; o=np.argsort(-w,1)[:,:4]; w=np.take_along_axis(w,o,1); w/=w.sum(1,keepdims=True)

# ---- texture : position de chaque point de l image, pour effacer les marques
from scipy import ndimage as nd
im=np.asarray(img(0).convert('RGB').resize((2048,2048),3)).astype(float)/255; S_=2048; pos=np.full((S_,S_,3),np.nan)
uv=U*S_-.5
for n_ in range(1,24): pass
t=uv[I]; d1,d2=t[:,1]-t[:,0],t[:,2]-t[:,0]; A2=np.abs(d1[:,0]*d2[:,1]-d1[:,1]*d2[:,0]); k_=np.maximum(1,np.ceil(np.sqrt(A2)*1.6)).astype(int)
for K in np.unique(np.minimum(k_,60)):
    f=np.nonzero(np.minimum(k_,60)==K)[0]; g_=[(i/K,j/K) for i in range(K+1) for j in range(K+1-i)]
    for x,y in g_:
        q=t[f,0]*(1-x-y)+t[f,1]*x+t[f,2]*y; r=V[I[f,0]]*(1-x-y)+V[I[f,1]]*x+V[I[f,2]]*y; q=np.clip(np.round(q).astype(int),0,S_-1); pos[q[:,1],q[:,0]]=r
ok=~np.isnan(pos[...,0]); sat=im.max(2)-im.min(2); x,y,z=pos[...,0],pos[...,1],pos[...,2]
def sole(c): # hauteur au dessus de la semelle : plan mesure sur le dessous du pied
    k=I_[c+' Foot']; m=(w*((o==k)|(o==I_[c+' Toe0']))).sum(1)>.6; n=np.array([0,1.,0]) if c=='L' else np.array([0,np.cos(np.radians(21)),np.sin(np.radians(21))])
    for _ in range(6): b=m&(N@-n>.93); n=-N[b].mean(0); n/=np.linalg.norm(n)
    d=np.percentile(V[b]@n,20); av=np.array([0,0,1.])-n*n[2]; av/=np.linalg.norm(av); print(c,'semelle',b.sum(),'normale',n.round(2),'cheville a',round(float(M[k,:3,3]@n-d),3)); return np.stack([(pos-M[k,:3,3])@np.cross(n,av),pos@n-d,(pos-M[k,:3,3])@av],-1)
# chaussures unies : aucune marque, on ne garde que la peau, la chaussette et les lacets
gr_=im[...,1]/np.maximum(im[...,0],.02); lu_=im.mean(2); vif=(gr_<.4)&(im[...,0]>.45); haut_=np.zeros((S_,S_),bool); bande=np.zeros((S_,S_),bool); ref=None
for c_ in 'LR':
    h=sole(c_); z0=ok&(h[...,1]>-.01)&(h[...,1]<.17)&(np.abs(h[...,0])<.10)&(y<.27)&((z>-.16) if c_=='L' else (z<-.10))
    peau=(gr_>.5)&(gr_<.82)&(lu_<.58)&(h[...,1]>.082)&~nd.binary_dilation(vif,iterations=3); noir=(lu_<.24)&(gr_>.6)&(h[...,1]>.06); lacet=(np.abs(h[...,0])<.03)&(h[...,2]>.062)&(h[...,2]<.15)&(h[...,1]>.055)&(gr_<.45)
    jambe=(h[...,1]>.150)&(h[...,2]<.03); haut_|=z0&(h[...,1]>.034)&~peau&~noir&~jambe; bande|=z0&(h[...,1]>.004)&(h[...,1]<=.034)
ref=np.median(im[haut_&vif],0); blanc=np.median(im[bande&(lu_>.6)],0); tr=np.random.default_rng(3).normal(1,.035,(S_,S_,1)); im=np.where(haut_[...,None],ref*tr,im); im=np.where(bande[...,None],blanc*tr**.4,im); print('chaussures',int(haut_.sum()),int(bande.sum()),ref.round(2),blanc.round(2))
sh=ok&(y>.53)&(y<.62)&(x>.09)&(z>.03); ms=sh&(im.mean(2)>.0); med=np.median(im[ok&(y>.62)&(y<.70)&(x>.09)&(z>.03)],0); fl=nd.gaussian_filter(im,(9,9,0)); logo=sh&(y>.555)&(y<.60)&((im-fl).mean(2)>.02); logo=nd.binary_dilation(logo,iterations=3)&sh&(y>.55); im=np.where(logo[...,None],med,im); print('short',int(logo.sum()))
nr=ok&(y>1.63)&(im.mean(2)<.3); bord=1.600+.02*np.clip((.035-x)/.03,0,1); ch=ok&(x>.004)&(y>bord)&(im.mean(2)>.22); ch=nd.binary_dilation(ch,iterations=5)&ok&(y>bord-.004)&(x>0); ch_=im[nr]; gr=np.random.default_rng(1).integers(0,len(ch_),im.shape[:2]); fo=np.clip((y-bord+.002)/.014+np.random.default_rng(2).normal(0,.22,y.shape),0,1); fo=nd.gaussian_filter(np.where(ch,np.nan_to_num(fo),0),1.2)[...,None]; im=im*(1-fo)+nd.gaussian_filter(ch_[gr],(.7,.7,0))*fo; print('cheveux',int(ch.sum())) # meche claire
# ---- mains articulees du modele
b_=open(X+'/male_adult_12.corps','rb').read(); l_=struct.unpack('<I',b_[:4])[0]; J_=json.loads(b_[4:4+l_]); n_=J_['nv']; d_=4+l_; rd=lambda k,t_,o_:np.frombuffer(b_,t_,n_*k,d_+n_*o_).reshape(-1,k)
Vm,Nm,Um,Wm,Om=rd(3,'<f4',0),rd(3,'<f4',12),rd(2,'<f4',24),rd(4,'<f4',32),rd(4,'<i4',48); Im=np.frombuffer(b_[-J_['ni']*4:],'<u4').reshape(-1,3).astype(int)
from PIL import Image as Im_
tm=np.asarray(Im_.open(X+'/male_adult_12.png').convert('RGB')).astype(float)/255; garde=np.ones(len(I),bool); nV=[V];nN=[N];nU=[U*[2/3,1]];nI=[];no=[o];nw=[w];dec=len(V); large=np.zeros((2048,3072,3)); large[:,:2048]=im
ust=[]
for c_ in 'LR':
    h_,f_=I_[c_+' Hand'],I_[c_+' Forearm']; ax=A[c_+' Hand']-A[c_+' Forearm']; ax/=np.linalg.norm(ax); s_=(V-A[c_+' Hand'])@ax; bras=w[np.arange(len(V)),0]*0+(w*((o==h_)|(o==f_))).sum(1)>.5
    doigts=[i for i,q in enumerate(NOMS) if q.startswith(c_+' Finger') or i==h_]; bm=B[h_,:3,3]; am=bm-B[f_,:3,3]; am/=np.linalg.norm(am); part=(Wm*np.isin(Om,doigts+[f_])).sum(1)>.6; sm=(Vm-bm)@am; vm=part&(sm>-.03); ct=tm[(Um[:,1]*tm.shape[0]).astype(int).clip(0,tm.shape[0]-1),(Um[:,0]*tm.shape[1]).astype(int).clip(0,tm.shape[1]-1)]; cn=ct/(ct.sum(1,keepdims=True)+1e-3); rf=np.median(cn[part&(sm>.05)],0); vm&=(np.linalg.norm(cn-rf,axis=1)<.085)|(sm>.045); vm&=sm>.010; tri=vm[Im].all(1); deb=np.percentile(sm[np.unique(Im[tri])],3); print('peau de la main depuis',deb.round(3)); ids=np.unique(Im[tri])
    an=bras&(np.abs(s_)<.012); ok_=1; rs=np.sort(np.linalg.norm((V[an]-V[an].mean(0))-((V[an]-V[an].mean(0))@ax)[:,None]*ax,axis=1)).mean(); ic=ids[sm[ids]<deb+.02]; rm=np.linalg.norm((Vm[ic]-Vm[ic].mean(0))-((Vm[ic]-Vm[ic].mean(0))@am)[:,None]*am,axis=1).mean(); e_=np.clip(rs/rm,.85,1.25); coupe=bras&(s_>deb*e_+.012); cu_=0.; coupe=bras&(s_>cu_); garde&=~coupe[I].all(1); dep=coupe&np.isin(np.arange(len(V)),I[garde&coupe[I].any(1)]); V[dep]-=ax*(s_[dep]-cu_)[:,None]; nV[0]=V; print(c_,'poignet scan',rs.round(3),'modele',rm.round(3),'echelle',e_.round(2))
    for i in doigts: # main ouverte, a la taille du poignet
        R=M[h_,:3,:3]@B[h_,:3,:3].T; M[i,:3,:3]=R@B[i,:3,:3]; M[i,:3,3]=A[c_+' Hand']+R@(B[i,:3,3]-bm)*e_
    # couture : le bord de la main est amene sur le bord coupe du bras, le reste suit en douceur
    R=M[h_,:3,:3]@B[h_,:3,:3].T; q=(Vm[ids]-bm)@R.T*e_; e1=np.cross(ax,[0,0,1.]); e1/=np.linalg.norm(e1); e2=np.cross(ax,e1)
    _,a_,inv=np.unique(np.round(Vm[ids],5),axis=0,return_index=True,return_inverse=True); inv=inv.ravel(); lo=np.full(n_,-1); lo[ids]=inv; T_=lo[Im[tri]]; E_=np.sort(np.concatenate([T_[:,[0,1]],T_[:,[1,2]],T_[:,[2,0]]]),1); E_=E_[E_[:,0]!=E_[:,1]]; u_,ct_=np.unique(E_,axis=0,return_counts=True); Q=q[a_]; sQ=Q@ax
    bo=np.unique(u_[ct_==1]); bo=bo[sQ[bo]<.060]; n2=len(a_); K=sp.csr_matrix((np.ones(2*len(u_)),(np.r_[u_[:,0],u_[:,1]],np.r_[u_[:,1],u_[:,0]])),(n2,n2)); _,comp=sp.csgraph.connected_components(K); gros=np.bincount(comp).argmax(); bo=bo[comp[bo]==gros]
    pr=V[dep]-A[c_+' Hand']; cb=np.median(pr,0)
    for _ in range(4): ok_=np.linalg.norm(pr-cb,axis=1)<.045; cb=pr[ok_].mean(0)
    pr=pr[ok_]-cb; ta=np.arctan2(pr@e2,pr@e1); ra_=np.hypot(pr@e1,pr@e2); AA=np.linspace(-np.pi,np.pi,49); RR=np.array([np.average(ra_,weights=np.exp(-(((ta-t_+np.pi)%(2*np.pi)-np.pi)/.16)**2)+1e-9) for t_ in AA])
    ch_=Q[bo].mean(0); dq=Q[bo]-ch_; tq=np.arctan2(dq@e2,dq@e1); rr_=np.interp(tq,AA,RR)*.97; but=cb-ax*(cb@ax)-ax*.003+rr_[:,None]*(np.cos(tq)[:,None]*e1+np.sin(tq)[:,None]*e2)
    fixe=(sQ>.085)|(comp!=gros); D_=np.zeros((n2,3)); D_[bo]=but-Q[bo]; fx=fixe.copy(); fx[bo]=True; L_=sp.diags(np.asarray(K.sum(1)).ravel())-K; li_=np.nonzero(~fx)[0]; fi_=np.nonzero(fx)[0]
    from scipy.sparse.linalg import spsolve
    D_[li_]=spsolve(L_[li_][:,li_].tocsc(),-(L_[li_][:,fi_]@D_[fi_])); q=q+D_[inv]; print(c_,'couture',len(bo),'points, rayon du bras',RR.min().round(3),RR.max().round(3),'deplacement max',np.linalg.norm(D_[bo],axis=1).max().round(3),'bord s',sQ[bo].min().round(3),sQ[bo].max().round(3),'comp',(comp!=gros).sum())
    nV.append(q+A[c_+' Hand']); nN.append(Nm[ids]@R.T); ust.append((Um[ids],len(nU))); nU.append(None); no.append(Om[ids]); nw.append(Wm[ids]); mp=np.full(n_,-1); mp[ids]=np.arange(len(ids))+dec; nI.append(mp[Im[tri]]); dec+=len(ids)
tu=np.concatenate([x_[0] for x_ in ust]); u0,u1=tu.min(0)-.004,tu.max(0)+.004; hh=tm.shape[0]; cr=tm[int(u0[1]*hh):int(u1[1]*hh)+1,int(u0[0]*hh):int(u1[0]*hh)+1]
peau_s=np.median(im[ok&((np.linalg.norm(pos-(A['L Hand']*.75+A['L Forearm']*.25),axis=2)<.045)|(np.linalg.norm(pos-(A['R Hand']*.75+A['R Forearm']*.25),axis=2)<.045))],0); q=(tu*hh).astype(int).clip(0,hh-1); pm=tm[q[:,1],q[:,0]]; pl=pm.mean(1); peau_m=np.median(pm[pl<np.percentile(pl,55)],0); cr=cr*(peau_s/peau_m); lu=np.maximum(cr.mean(2,keepdims=True)/peau_s.mean(),.02)**.6; cr=cr*.25+peau_s*lu*.75; mx=np.clip((lu-1.0)/.3,0,1)*.85; cr=np.clip(cr*(1-mx)+peau_s*np.minimum(lu,1.18)*mx,0,1); print('peau scan',peau_s.round(2),'modele',peau_m.round(2)); large[:,2048:]=np.asarray(Im_.fromarray((cr*255).astype('u1')).resize((1024,2048),3))/255.
for uu,i in ust: q=(uu-u0)/(u1-u0); nU[i]=np.c_[(2+q[:,0]*.998+.001)/3,q[:,1]]
I=np.concatenate([I[garde]]+nI); V,N,U,o,w=map(np.concatenate,(nV,nN,nU,no,nw)); us=np.unique(I); mp=np.zeros(len(V),int); mp[us]=np.arange(len(us)); V,N,U,o,w=V[us],N[us],U[us],o[us],w[us]; I=mp[I]; print('final',len(V),len(I)); im_=Im_.fromarray((large*255).astype('u1'))
C=dict(V=V,N=N,U=U,I=I,o=o,w=w,B=M); im=im_; print(coudre(C,NOMS,im,.82))
def lisser(C,tours,nb): # le poids passe doucement d un point a l autre, pas de dechirure
    V,I=C['V'],C['I']; _,a,q=np.unique(np.round(V,5),axis=0,return_index=True,return_inverse=True); q=q.ravel(); n=len(a); T=q[I]; r_=np.concatenate([T[:,0],T[:,1],T[:,2]]); c_=np.concatenate([T[:,1],T[:,2],T[:,0]]); K=sp.csr_matrix((np.ones(2*len(r_)),(np.r_[r_,c_],np.r_[c_,r_])),(n,n)); K.data[:]=1; K=sp.diags(1/np.maximum(np.asarray(K.sum(1)).ravel(),1))@K
    X=np.zeros((n,nb)); 
    for k in range(4): np.add.at(X,(np.arange(n),C['o'][a,k]),C['w'][a,k])
    lib=1-np.clip(X[:,[i for i,x in enumerate(NOMS) if 'Finger' in x or 'Hand' in x]].sum(1)*3,0,1)[:,None]
    for _ in range(tours): X=X+lib*.6*(K@X-X)
    o_=np.argsort(-X,1)[:,:4]; w_=np.take_along_axis(X,o_,1); w_/=w_.sum(1,keepdims=True); C['o'],C['w']=o_[q],w_[q]
lisser(C,22,len(NOMS)+11)
for c_ in 'LR': # bras et main plient avec la meme regle autour du poignet
    h_,f_=I_[c_+' Hand'],I_[c_+' Forearm']; ax=A[c_+' Hand']-A[c_+' Forearm']; ax/=np.linalg.norm(ax); p_=C['V']-A[c_+' Hand']; s_=p_@ax; ra=np.linalg.norm(p_-s_[:,None]*ax,axis=1); dg=(C['w']*np.isin(C['o'],[i for i,q in enumerate(NOMS) if q.startswith(c_+' Finger')])).sum(1)
    m=(s_>-.05)&(s_<.035)&(ra<.075)&(dg<.15); g_=np.clip((s_[m]+.045)/.07,0,1); g_=g_*g_*(3-2*g_); C['o'][m]=[h_,f_,0,0]; C['w'][m]=np.c_[g_,1-g_,0*g_,0*g_]
    ar=m&(C['U'][:,0]<2/3); mn=m&(C['U'][:,0]>=2/3); print(c_,'poignet : bras',[round(float(np.percentile(ra[ar&(np.abs(s_)<.006)],q)),3) for q in(5,50,95)],'main',[round(float(np.percentile(ra[mn&(np.abs(s_)<.006)],q)),3) for q in(5,50,95)])
ja=sum(np.linalg.norm(A[x]-A[y]) for x,y in(('L Thigh','L Calf'),('L Calf','L Foot'))); t=json.dumps(dict(nv=len(V),ni=I.size,jambe=round(float(ja),4),haut=1.684,homme=True)).encode(); t+=b' '*(-len(t)%4)
open(X+'/heros.corps','wb').write(struct.pack('<I',len(t))+t+b''.join(x.astype(q).tobytes() for x,q in((V,'<f4'),(N,'<f4'),(U,'<f4'),(C['w'],'<f4'),(C['o'],'<u4'),(M,'<f4'),(I,'<u4')))); im.save(X+'/heros.png')
