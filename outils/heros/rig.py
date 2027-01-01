import sys,json,struct,numpy as np; sys.path.insert(0,'C:/dev/SahelRush-Unreal/outils'); sys.path.insert(0,'.')
import scipy.sparse as sp, scipy.sparse.linalg as sl
from glb import *; from corps import NOMS,PARENT; from tissu import coudre
I_={n:i for i,n in enumerate(NOMS)}
def gab(f): # corps modele : os au repos
    b=open(f,'rb').read(); l=struct.unpack('<I',b[:4])[0]; J=json.loads(b[4:4+l]); d=4+l+J['nv']*(32+16+16); return np.frombuffer(b,'<f4',len(NOMS)*16,d).reshape(-1,4,4).astype(float)
def cadre(B,A): # os du modele poses sur les articulations A du scan
    M=B.copy(); u=lambda v:np.array(v,float)/np.linalg.norm(v)
    def tourne(a,b):
        a,b=u(a),u(b); v=np.cross(a,b); c=a@b; K=np.array([[0,-v[2],v[1]],[v[2],0,-v[0]],[-v[1],v[0],0]]); return np.eye(3)+K+K@K/(1+c)
    fils={'Pelvis':'Spine','Spine':'Spine1','Spine1':'Spine2','Spine2':'Neck','Neck':'Head','Head':'Haut'}
    for c in 'LR': fils.update({c+' Clavicle':c+' UpperArm',c+' UpperArm':c+' Forearm',c+' Forearm':c+' Hand',c+' Hand':c+' Doigts',c+' Thigh':c+' Calf',c+' Calf':c+' Foot',c+' Foot':c+' Toe0'})
    Q={}
    for i,n in enumerate(NOMS):
        p=PARENT[i]; rp=Q[p] if p>=0 else np.eye(3); R=rp@B[i,:3,:3]
        if n in A: M[i,:3,3]=A[n]
        else: M[i,:3,3]=M[p,:3,3]+rp@(B[i,:3,3]-B[p,:3,3])
        if n=='Pelvis': # hanches : cote
            a,b=u(B[I_['L Thigh'],:3,3]-B[I_['R Thigh'],:3,3]),u(A['L Thigh']-A['R Thigh']); R=tourne(a,b)@R
        elif n in fils and fils[n] in A:
            a=(B[I_[fils[n]],:3,3] if fils[n] in I_ else B[i,:3,3]+(np.array([0,.2,0]) if n=='Head' else np.linalg.norm(1)*(B[I_[n[0]+' Finger2'],:3,3]-B[i,:3,3])))-B[i,:3,3]; R=tourne(rp@a,A[fils[n]]-A[n])@R
            if n[2:] in('UpperArm','Thigh'): # plan de flexion du coude et du genou
                e=A[fils[n]]; f=A[n[0]+(' Hand' if 'Arm' in n else ' Foot')]; x=u(e-A[n]); k=np.cross(x,u(f-e))
                if np.linalg.norm(k)>.25:
                    z=u(k)*SENS[n[2:]]; z=u(z-x*(z@x)); sx=np.sign(R[:,0]@x); y=np.cross(z,x*sx); R=np.stack([x*sx,y,z],1)
        M[i,:3,:3]=R; Q[i]=R@B[i,:3,:3].T
    return M
SENS={}
def sens(f): # signe de la flexion, lu dans les gestes
    b=open(f,'rb').read(); l=struct.unpack('<I',b[:4])[0]; J=json.loads(b[4:4+l]); g=[x for x in J['gestes'] if x['nom']=='m_course'][0]; q=np.frombuffer(b,'<i2',g['n']*len(NOMS)*4,4+l+g['debut']).reshape(g['n'],-1,4)/32767
    for a,c in(('UpperArm','L Forearm'),('Thigh','L Calf')):
        r=q[:,I_[c]]; r=r*np.sign(r[:,3:]); m=r[:,:3].mean(0); print(c,'axe moyen',m.round(2)); SENS[a]=np.sign(m[2])
def chaleur(V,I,M,A,ray):
    _,a,w=np.unique(np.round(V,5),axis=0,return_index=True,return_inverse=True); w=w.ravel(); P=V[a]; T=w[I]; T=T[(T[:,0]!=T[:,1])&(T[:,1]!=T[:,2])&(T[:,0]!=T[:,2])]; n=len(P)
    r=[];c=[];v=[]; 
    for x,y,z in((0,1,2),(1,2,0),(2,0,1)):
        e1,e2=P[T[:,x]]-P[T[:,z]],P[T[:,y]]-P[T[:,z]]; ct=(e1*e2).sum(1)/np.maximum(np.linalg.norm(np.cross(e1,e2),axis=1),1e-12); ct=np.clip(ct,.02,8)/2; r+=[T[:,x],T[:,y]]; c+=[T[:,y],T[:,x]]; v+=[ct,ct]
    W=sp.csr_matrix((np.concatenate(v),(np.concatenate(r),np.concatenate(c))),(n,n)); L=sp.diags(np.asarray(W.sum(1)).ravel())-W
    ar=np.zeros(n); q=np.linalg.norm(np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]]),axis=1)/6; [np.add.at(ar,T[:,k],q) for k in range(3)]
    D=np.zeros((len(ray),n))
    for k,(a_,b_,ra) in enumerate(ray.values()):
        a_,b_=np.array(a_),np.array(b_); d=b_-a_; t=np.clip((P-a_)@d/(d@d),0,1); D[k]=np.linalg.norm(P-a_-t[:,None]*d,axis=1)/ra
    pr=D.argmin(0); H=ar*1.2/np.maximum(D.min(0)*.08,.01)**2
    F=sl.splu(sp.csc_matrix(L+sp.diags(H))); X=np.stack([F.solve(H*(pr==k)) for k in range(len(ray))],1); return np.clip(X,0,1)[w],len(P)
