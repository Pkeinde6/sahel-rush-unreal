import json,struct,io,numpy as np
from PIL import Image
Image.MAX_IMAGE_PIXELS=None
def lire(f):
    b=open(f,'rb').read(); l=struct.unpack('<I',b[12:16])[0]; J=json.loads(b[20:20+l]); D=b[28+l:]
    def acc(i):
        a=J['accessors'][i]; v=J['bufferViews'][a['bufferView']]; t={5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']]; n={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}[a['type']]
        o=v.get('byteOffset',0)+a.get('byteOffset',0); s=v.get('byteStride',0); w=np.dtype(t).itemsize*n
        if s and s!=w: r=np.lib.stride_tricks.as_strided(np.frombuffer(D,'u1',offset=o,count=s*(a['count']-1)+w),(a['count'],w),(s,1)).copy().view(t)
        else: r=np.frombuffer(D,t,a['count']*n,o)
        return r.reshape(-1,n) if n>1 else r
    def loc(n):
        if 'matrix' in n: return np.array(n['matrix']).reshape(4,4).T
        M=np.eye(4); x,y,z,w=n.get('rotation',[0,0,0,1]); R=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
        M[:3,:3]=R*np.array(n.get('scale',[1,1,1])); M[:3,3]=n.get('translation',[0,0,0]); return M
    G={}; out=[]
    def va(i,P):
        n=J['nodes'][i]; G[i]=P@loc(n)
        if 'mesh' in n:
            for p in J['meshes'][n['mesh']]['primitives']: out.append((i,n,p,G[i]))
        for c in n.get('children',[]): va(c,G[i])
    for r in J['scenes'][J.get('scene',0)]['nodes']: va(r,np.eye(4))
    def img(k):
        v=J['bufferViews'][J['images'][k]['bufferView']]; o=v.get('byteOffset',0); return Image.open(io.BytesIO(D[o:o+v['byteLength']]))
    return J,acc,out,G,img
