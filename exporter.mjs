// Sort un secteur de Dakar du jeu Godot vers un format qu Unreal ouvre : kit.glb, s_i_j.glb, s_i_j.json
// usage : node exporter.mjs 1 -1
import fs from 'fs'; import zlib from 'zlib'
const J='C:/dev/SahelRush-Windows/SahelRush/', S='C:/dev/SahelRush-Unreal/export/'
const [i,j]=process.argv.slice(2).map(Number)
const b=fs.readFileSync(J+`donnees_dakar2/s_${i}_${j}.dkr`), a=b.readUInt32LE(0), info=JSON.parse(b.subarray(8,8+a)), brut=zlib.zstdDecompressSync(b.subarray(8+a))
const part=n=>{const p=info.parts[n]; return p&&p[1]?new Uint8Array(brut.subarray(p[0],p[0]+p[1])).slice().buffer:null}
function lots(n){const q=part(n); if(!q) return []; const D=new DataView(q), R=[]; let o=4
  for(let k=0;k<D.getUint32(0,true);k++){const cx=D.getFloat32(o,true),cz=D.getFloat32(o+4,true),v=D.getUint32(o+8,true),m=D.getUint32(o+12,true);o+=16
    const g=(n,T)=>{const r=new T(q.slice(o,o+n*4));o+=n*4;return r}; R.push({cx,cz,V:g(v*3,Float32Array),N:g(v*3,Float32Array),U:g(v*2,Float32Array),C:g(v*4,Float32Array),I:g(m,Uint32Array)})} return R}
class Glb{ constructor(){this.t=[];this.n=0;this.j={asset:{version:'2.0',generator:'Sahel Rush'},scene:0,scenes:[{nodes:[]}],nodes:[],meshes:[],materials:[],accessors:[],bufferViews:[],buffers:[{}]};this.m={}}
  mat(n,c=[.8,.8,.8,1],r=.85,me=0){if(!(n in this.m)){this.m[n]=this.j.materials.length;this.j.materials.push({name:n,doubleSided:true,pbrMetallicRoughness:{baseColorFactor:c,roughnessFactor:r,metallicFactor:me}})}return this.m[n]}
  acc(T,type,cible){const B=Buffer.from(T.buffer,T.byteOffset,T.byteLength);this.j.bufferViews.push({buffer:0,byteOffset:this.n,byteLength:B.length,target:cible});this.t.push(B);this.n+=B.length
    const k={SCALAR:1,VEC2:2,VEC3:3,VEC4:4}[type],A={bufferView:this.j.bufferViews.length-1,componentType:T instanceof Uint32Array?5125:5126,count:T.length/k,type}
    if(type==='VEC3'){A.min=[1e9,1e9,1e9];A.max=[-1e9,-1e9,-1e9];for(let q=0;q<T.length;q++){A.min[q%3]=Math.min(A.min[q%3],T[q]);A.max[q%3]=Math.max(A.max[q%3],T[q])}} this.j.accessors.push(A);return this.j.accessors.length-1}
  droit(nom,p){let e=0;const {V,N,I}=p;for(let k=0;k<I.length;k+=3){const [a,b,c]=[I[k]*3,I[k+1]*3,I[k+2]*3],u=[0,1,2].map(q=>V[b+q]-V[a+q]),w=[0,1,2].map(q=>V[c+q]-V[a+q])
      if((u[1]*w[2]-u[2]*w[1])*N[a]+(u[2]*w[0]-u[0]*w[2])*N[a+1]+(u[0]*w[1]-u[1]*w[0])*N[a+2]<0){const t=I[k+1];I[k+1]=I[k+2];I[k+2]=t;e++}} const f=nom.replace(/_\d+$/,'');this.r??={};this.r[f]??=[0,0];this.r[f][0]+=e;this.r[f][1]+=I.length/3}
  maille(nom,P,pos=[0,0,0]){P.forEach(p=>this.droit(nom,p));this.j.meshes.push({name:nom,primitives:P.filter(p=>p.I.length).map(p=>({attributes:{POSITION:this.acc(p.V,'VEC3',34962),NORMAL:this.acc(p.N,'VEC3',34962),TEXCOORD_0:this.acc(p.U,'VEC2',34962),...(p.C?{COLOR_0:this.acc(p.C,'VEC4',34962)}:{})},indices:this.acc(p.I,'SCALAR',34963),material:p.m}))})
    this.j.nodes.push({name:nom,mesh:this.j.meshes.length-1,translation:pos});this.j.scenes[0].nodes.push(this.j.nodes.length-1)}
  ecrire(f){const bin=Buffer.concat(this.t);this.j.buffers[0].byteLength=bin.length;let t=Buffer.from(JSON.stringify(this.j));t=Buffer.concat([t,Buffer.alloc((4-t.length%4)%4,32)]);const h=Buffer.alloc(20),e=Buffer.alloc(8)
    h.write('glTF',0);h.writeUInt32LE(2,4);h.writeUInt32LE(28+t.length+bin.length,8);h.writeUInt32LE(t.length,12);h.write('JSON',16);e.writeUInt32LE(bin.length,0);e.write('BIN\0',4);fs.writeFileSync(f,Buffer.concat([h,t,e,bin]));return (28+t.length+bin.length)/1e6}}
const borne=C=>{const r=new Float32Array(C.length);for(let k=0;k<C.length;k++)r[k]=k%4===3?1:Math.min(1,Math.max(0,C[k]));return r}
const tourner=I=>{const r=new Uint32Array(I.length);for(let k=0;k<I.length;k+=3){r[k]=I[k];r[k+1]=I[k+2];r[k+2]=I[k+1]}return r}
const seul=(p,I)=>{const M=new Map(),L=[],R=new Uint32Array(I.length);I.forEach((v,k)=>{if(!M.has(v)){M.set(v,L.length);L.push(v)}R[k]=M.get(v)});const f=(T,n)=>{const r=new Float32Array(L.length*n);L.forEach((v,k)=>{for(let q=0;q<n;q++)r[k*n+q]=T[v*n+q]});return r};return {V:f(p.V,3),N:f(p.N,3),U:f(p.U,2),C:borne(f(p.C,4)),I:R}}
// 1. le kit : chaque piece, separee en mur, fer, verre, matiere
const K=new Glb(), kit=JSON.parse(fs.readFileSync(J+'donnees_ville/kit.json')); const teinte={mur:[1,1,1,1],fer:[1,1,1,1],verre:[.03,.045,.05,1],matiere:[1,1,1,1]}
for(const n of info.pieces){const f=J+`modeles/kit/${n}.bin`; if(!fs.existsSync(f)){console.log('piece absente',n);continue}
  const q=new Uint8Array(fs.readFileSync(f)).slice().buffer,D=new DataView(q),v=D.getUint32(0,true),m=D.getUint32(4,true);let o=8;const g=(n,T)=>{const r=new T(q.slice(o,o+n*4));o+=n*4;return r}
  const p={V:g(v*3,Float32Array),N:g(v*3,Float32Array),U:g(v*2,Float32Array),C:g(v*4,Float32Array),I:g(m,Uint32Array)},G={mur:[],fer:[],verre:[],matiere:[]}
  for(let k=0;k<m;k+=3){const w=p.C[p.I[k]*4+3];G[w>.75?'mur':w>.25?'fer':w>.1&&w<.24?'verre':'matiere'].push(p.I[k],p.I[k+1],p.I[k+2])}
  K.maille(n,Object.keys(G).map(c=>({...seul(p,Uint32Array.from(G[c])),m:K.mat(c==='verre'?c:c+(kit[n]?.k??0),teinte[c],c==='verre'?.07:.85)})))}
console.log('kit',info.pieces.length,'pieces',K.ecrire(S+'kit.glb').toFixed(1),'Mo')
// 2. le secteur : relief, murs, toits, trottoirs, marquages
const Z=new Glb(), nx=info.nx, H=new Float32Array(part('relief')), pas=774/(nx-1); {const V=[],N=[],U=[],I=[]
  const h=(x,y)=>H[Math.min(nx-1,Math.max(0,y))*nx+Math.min(nx-1,Math.max(0,x))]
  for(let y=0;y<nx;y++)for(let x=0;x<nx;x++){V.push(info.x0+x*pas,h(x,y),info.z0+y*pas);const dx=(h(x+1,y)-h(x-1,y))/(2*pas),dz=(h(x,y+1)-h(x,y-1))/(2*pas),l=Math.hypot(dx,1,dz);N.push(-dx/l,1/l,-dz/l);U.push(x/(nx-1),y/(nx-1))}
  for(let y=0;y<nx-1;y++)for(let x=0;x<nx-1;x++){const k=y*nx+x;I.push(k,k+nx,k+1,k+1,k+nx,k+nx+1)}
  Z.maille('relief',[{V:Float32Array.from(V),N:Float32Array.from(N),U:Float32Array.from(U),I:Uint32Array.from(I),m:Z.mat('sol',[.42,.36,.28,1])}])}
const T={loin:'facade_loin',cachees:'facade_loin',toits:'toit',trottoirs:'trottoir',marques:'marquage',boutiques:'boutique',rideaux:'verre_tour'}
for(const n in T) for(const [k,l] of lots(n).entries()){const mur=n==='loin'||n==='cachees'; for(let q=0;q<l.V.length;q+=3){l.V[q]+=l.cx;l.V[q+2]+=l.cz} Z.maille(`${n}_${k}`,[{V:l.V,N:l.N,U:l.U,C:mur?borne(l.C):null,I:tourner(l.I),m:Z.mat(T[n],n==='loin'||n==='cachees'?[1,1,1,1]:n==='marques'?[.8,.8,.76,1]:n==='trottoirs'?[.5,.48,.45,1]:[.6,.57,.52,1])}])}
console.log('secteur',Z.ecrire(S+`s_${i}_${j}.glb`).toFixed(1),'Mo')
// 3. les positions : facades (12 nombres de matrice, couleur mur, couleur fer) et objets (x y z angle taille variante)
const pres=part('pres'),F={};let o=4,nb=0;{const D=new DataView(pres);for(let g=0;g<D.getUint32(0,true);g++){const cx=D.getFloat32(o,true),cz=D.getFloat32(o+4,true),t=D.getUint32(o+8,true),n=D.getUint32(o+12,true);o+=16;const d=new Float32Array(pres.slice(o,o+n*64));o+=n*64;const L=F[info.pieces[t]]??=[]
  for(let k=0;k<n;k++){const e=[...d.subarray(k*16,k*16+16)];e[3]+=cx;e[11]+=cz;L.push(e.map(x=>+x.toFixed(4)));nb++}}}
const objets={};let no=0;for(const n of info.types){const q=part('i_'+n);if(!q)continue;const d=new Float32Array(q);objets[n]=[];for(let k=0;k<d.length;k+=6){objets[n].push([...d.subarray(k,k+6)].map(x=>+x.toFixed(3)));no++}}
fs.writeFileSync(S+`s_${i}_${j}.json`,JSON.stringify({repere:'metres, Y vers le haut, X est, Z sud',coin:[info.x0,info.z0],murs:info.murs,fers:info.fers,facades:F,objets}))
console.log(nb,'morceaux de facade,',no,'objets de',Object.keys(objets).length,'sortes')
// 4. le goudron : moins de 128 = rue (distance au bord), une image de 1032 points pour 774 m
{const c=Buffer.from(part('champs')),n=info.fx,g=Buffer.alloc((n+1)*n),T=Array.from({length:256},(_,k)=>{for(let q=0;q<8;q++)k=k&1?0xedb88320^(k>>>1):k>>>1;return k>>>0}),crc=b=>{let x=~0;for(const v of b)x=T[(x^v)&255]^(x>>>8);return ~x>>>0}
 for(let y=0;y<n;y++)for(let x=0;x<n;x++)g[y*(n+1)+1+x]=c[(y*n+x)*4]
 const bloc=(t,d)=>{const b=Buffer.concat([Buffer.from(t),d]),e=Buffer.alloc(4),f=Buffer.alloc(4);e.writeUInt32BE(d.length);f.writeUInt32BE(crc(b));return Buffer.concat([e,b,f])},h=Buffer.alloc(13);h.writeUInt32BE(n,0);h.writeUInt32BE(n,4);h[8]=8
 fs.writeFileSync(S+`goudron_${i}_${j}.png`,Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),bloc('IHDR',h),bloc('IDAT',zlib.deflateSync(g)),bloc('IEND',Buffer.alloc(0))]))}
console.log('faces remises a l endroit',JSON.stringify(Z.r));console.log('kit',Object.entries(K.r).filter(e=>e[1][0]).map(e=>e[0]+' '+e[1].join('/')).join(', ')||'rien')
