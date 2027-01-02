// node parcelles.mjs JEU "-2_-2,-3_-2" largeur profondeur : maisons isolees, presque rectangulaires, de cette taille ; facade vers la rue la plus proche
import fs from 'fs';import zlib from 'zlib'
const [J,S,W,D]=[process.argv[2],process.argv[3].split(','),+process.argv[4],+process.argv[5]]
const rb=fs.readFileSync(J+'/donnees_dakar/rues.bin'),n=rb.readUInt32LE(0),m=rb.readUInt32LE(4),P=[],R=[];for(let k=0;k<n;k++)P.push([rb.readFloatLE(8+4+k*8),rb.readFloatLE(12+4+k*8)])
for(let k=0;k<m;k++){const o=12+n*8+k*20,a=rb.readInt32LE(o),b=rb.readInt32LE(o+4);if(P[a]&&P[b])R.push([P[a],P[b]])}
const rue=(x,z)=>{let M=[1e9];for(const [p,q] of R){if(Math.abs(p[0]-x)>150||Math.abs(p[1]-z)>150)continue;const dx=q[0]-p[0],dz=q[1]-p[1],t=Math.max(0,Math.min(1,((x-p[0])*dx+(z-p[1])*dz)/(dx*dx+dz*dz+1e-9))),u=p[0]+dx*t,v=p[1]+dz*t,d=Math.hypot(u-x,v-z);if(d<M[0])M=[d,u,v]}return M}
const pris=JSON.parse(fs.readFileSync(J+'/donnees_dakar/tripo.json','utf8')),out=[]
for(const s of S){const b=fs.readFileSync(`${J}/donnees_dakar2/s_${s}.dkr`),a=b.readUInt32LE(0),info=JSON.parse(b.subarray(8,8+a)),br=zlib.zstdDecompressSync(b.subarray(8+a)),B=[]
  const [o0]=info.parts.toits;let o=o0+4;for(let k=br.readUInt32LE(o0);k--;){const cx=br.readFloatLE(o),cz=br.readFloatLE(o+4),v=br.readUInt32LE(o+8),i=br.readUInt32LE(o+12);o+=16
    const X=q=>[cx+br.readFloatLE(o+q*12),br.readFloatLE(o+q*12+4),cz+br.readFloatLE(o+q*12+8)],I=q=>br.readUInt32LE(o+v*48+q*4),f=new Map(),cle=p=>p.map(t=>Math.round(t*20)).join(),par={},tr=q=>par[q]===q?q:par[q]=tr(par[q])
    for(let q=0;q<v;q++){const c=cle(X(q));if(!f.has(c)){f.set(c,q)}par[q]=q}const u=q=>f.get(cle(X(q)))
    for(let q=0;q<i;q+=3){const [e,g,h]=[u(I(q)),u(I(q+1)),u(I(q+2))];par[tr(e)]=tr(g);par[tr(h)]=tr(g)}
    const C={};for(let q=0;q<i;q+=3){const r=tr(u(I(q)));(C[r]??=[]).push([X(I(q)),X(I(q+1)),X(I(q+2))])}B.push(...Object.values(C));o+=v*48+i*4}
  const F=B.map(T=>{const V=T.flat();let M=[1e9];for(let g=0;g<90;g++){const c=Math.cos(g*Math.PI/180),n=Math.sin(g*Math.PI/180);let a=1e9,b=-1e9,d=1e9,e=-1e9;for(const p of V){const x=p[0]*c-p[2]*n,z=p[0]*n+p[2]*c;a=Math.min(a,x);b=Math.max(b,x);d=Math.min(d,z);e=Math.max(e,z)}if((b-a)*(e-d)<M[0])M=[(b-a)*(e-d),g*Math.PI/180,b-a,e-d,((a+b)/2)*c+((d+e)/2)*n,-((a+b)/2)*n+((d+e)/2)*c]}
    const S=T.reduce((s,[p,q,r])=>s+Math.abs((q[0]-p[0])*(r[2]-p[2])-(q[2]-p[2])*(r[0]-p[0]))/2,0);return{S,A:M[0],g:M[1],w:M[2],d:M[3],x:M[4],z:M[5],r:Math.hypot(M[2],M[3])/2,y:V[0][1]}})
  for(const q of F){if(q.S/q.A<.93||q.A<30)continue;const [e,u,v]=rue(q.x,q.z);if(e>22)continue;let M=[-2];for(let k=0;k<4;k++){const c=q.g+k*Math.PI/2,t=(Math.sin(c)*(u-q.x)+Math.cos(c)*(v-q.z))/e;if(t>M[0])M=[t,c,k%2?q.d:q.w,k%2?q.w:q.d]}
    if(M[0]<.93||Math.abs(M[2]/W-1)>.16||Math.abs(M[3]/D-1)>.16)continue;if(F.some(h=>h!==q&&Math.hypot(h.x-q.x,h.z-q.z)<Math.min(q.r,Math.min(M[2],M[3])/2+1)+Math.min(h.w,h.d)/2))continue
    if(pris.some(h=>Math.hypot(h.x-q.x,h.z-q.z)<12))continue;out.push({x:+q.x.toFixed(2),z:+q.z.toFixed(2),cap:+Math.atan2(Math.sin(M[1]),Math.cos(M[1])).toFixed(4),w:+M[2].toFixed(1),d:+M[3].toFixed(1),rue:+e.toFixed(1)})}}
console.log(JSON.stringify(out));console.error(out.length,'parcelles')
