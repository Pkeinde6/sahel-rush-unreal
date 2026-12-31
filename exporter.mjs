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
  maille(nom,P,pos=[0,0,0]){P.forEach(p=>this.droit(nom,p));this.j.meshes.push({name:nom,primitives:P.filter(p=>p.I.length).map(p=>({attributes:{POSITION:this.acc(p.V,'VEC3',34962),NORMAL:this.acc(p.N,'VEC3',34962),TEXCOORD_0:this.acc(p.U,'VEC2',34962),...(p.U2?{TEXCOORD_1:this.acc(p.U2,'VEC2',34962),TEXCOORD_2:this.acc(p.U3,'VEC2',34962)}:{}),...(p.C?{COLOR_0:this.acc(p.C,'VEC4',34962)}:{})},indices:this.acc(p.I,'SCALAR',34963),material:p.m}))})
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
// bordures peintes : uv = (distance au bord en m, 0 grise 1 rouge 2 bleue), uv2 = (longueur le long de la rue, 1 si face de bordure)
const bordures=l=>{const M=new Map(),L=[],I=new Uint32Array(l.I.length),D=[];for(let k=0;k<I.length;k+=3){const ab=[0,1,2].map(q=>{const w=l.C[l.I[k+q]*4+3];return w-Math.floor(w/1e4)*1e4}),d=Math.floor(Math.min(...ab)/6)*6
    for(let q=0;q<3;q++){const v=l.I[k+q],c=v+'_'+d;if(!M.has(c)){M.set(c,L.length);L.push(v);D.push(d)}I[k+q]=M.get(c)}}
  const f=(T,n)=>{const r=new Float32Array(L.length*n);L.forEach((v,k)=>{for(let q=0;q<n;q++)r[k*n+q]=T[v*n+q]});return r},C=l.C,U=new Float32Array(L.length*2),U2=new Float32Array(L.length*2)
  L.forEach((v,k)=>{const w=C[v*4+3],t=Math.floor(w/1e4);U[k*2]=C[v*4]*8;U[k*2+1]=t;U2[k*2]=w-t*1e4-D[k];U2[k*2+1]=C[v*4+2]});l.V=f(l.V,3);l.N=f(l.N,3);l.U=U;l.U2=U2;l.I=I}
const T={loin:'facade_loin',cachees:'facade_loin',toits:'toit',trottoirs:'trottoir',marques:'marquage',boutiques:'boutique',rideaux:'verre_tour',divers:'divers'}
for(const n in T) for(const [k,l] of lots(n).entries()){const mur=['loin','cachees','divers','boutiques'].includes(n); if(n==='trottoirs')bordures(l); for(let q=0;q<l.V.length;q+=3){l.V[q]+=l.cx;l.V[q+2]+=l.cz} Z.maille(`${n}_${k}`,[{V:l.V,N:l.N,U:l.U,U2:l.U2,U3:l.U2&&Float32Array.from(l.U,(_,k)=>k%2?l.V[(k>>1)*3+2]-info.z0:l.V[(k>>1)*3]-info.x0),C:mur?borne(l.C):null,I:tourner(l.I),m:Z.mat(T[n],n==='loin'||n==='cachees'?[1,1,1,1]:n==='marques'?[.8,.8,.76,1]:n==='trottoirs'?[.5,.48,.45,1]:[.6,.57,.52,1])}])}
// fils electriques : quatre fils par portee, qui pendent
{const d=new Float32Array(part('cables')),V=[],N=[],U=[],I=[],R=.016;for(let i=0;i<d.length;i+=6){const a=d.subarray(i,i+3),b=d.subarray(i+3,i+6),dx=b[0]-a[0],dy=b[1]-a[1],dz=b[2]-a[2],l=Math.hypot(dx,dz)||1,g=[-dz/l,0,dx/l],f=Math.hypot(dx,dy,dz)*.028
   for(const c of [-.75,-.35,.35,.75])for(let k=0;k<=6;k++){const q=k/6,e=V.length/3;for(let t=0;t<3;t++){const w=t*2.0944,n=[g[0]*Math.cos(w),Math.sin(w),g[2]*Math.cos(w)];V.push(a[0]+dx*q+g[0]*c+n[0]*R,a[1]+dy*q+.22-f*4*q*(1-q)+n[1]*R,a[2]+dz*q+g[2]*c+n[2]*R);N.push(...n);U.push(q,t/3)}
     if(k)for(let t=0;t<3;t++){const u=(t+1)%3;I.push(e-3+t,e+t,e-3+u,e-3+u,e+t,e+u)}}}
 Z.maille('cables',[{V:Float32Array.from(V),N:Float32Array.from(N),U:Float32Array.from(U),I:Uint32Array.from(I),m:Z.mat('cable',[.02,.02,.02,1])}])}
console.log('secteur',Z.ecrire(S+`s_${i}_${j}.glb`).toFixed(1),'Mo')
// 3. les positions : facades (12 nombres de matrice, couleur mur, couleur fer) et objets (x y z angle taille variante)
const pres=part('pres'),F={};let o=4,nb=0;{const D=new DataView(pres);for(let g=0;g<D.getUint32(0,true);g++){const cx=D.getFloat32(o,true),cz=D.getFloat32(o+4,true),t=D.getUint32(o+8,true),n=D.getUint32(o+12,true);o+=16;const d=new Float32Array(pres.slice(o,o+n*64));o+=n*64;const L=F[info.pieces[t]]??=[]
  for(let k=0;k<n;k++){const e=[...d.subarray(k*16,k*16+16)];e[3]+=cx;e[11]+=cz;L.push(e.map(x=>+x.toFixed(4)));nb++}}}
// couleur propre a chaque exemplaire, comme dans le jeu
const lin=h=>[0,2,4].map(k=>{const c=parseInt(h.slice(k,k+2),16)/255;return +(c<=.04045?c/12.92:((c+.055)/1.055)**2.4).toFixed(4)})
const couleurs=Object.fromEntries(Object.entries({autos:'f2f1ec e9e8e4 b9bcc0 8b9096 2b2d31 121315 23344d 5a1518 d9cdb4 3c4a3c f2f1ec 6d7278',stands:'c23a22 1f5fa8 e0a21c 1d7a4c d9d3c4 b0402c',barriere:'d2301c efeae0',m_bache:'1f5fb8 2a8f5a e8e4d8 d06a1c c8332a e0b020'}).map(([k,v])=>[k,v.split(' ').map(lin)]))
const objets={};let no=0;for(const n of info.types){const q=part('i_'+n);if(!q)continue;const d=new Float32Array(q);objets[n]=[];for(let k=0;k<d.length;k+=6){objets[n].push([...d.subarray(k,k+6)].map(x=>+x.toFixed(3)));no++}}
fs.writeFileSync(S+`s_${i}_${j}.json`,JSON.stringify({repere:'metres, Y vers le haut, X est, Z sud',coin:[info.x0,info.z0],couleurs,murs:info.murs,fers:info.fers,facades:F,objets}))
console.log(nb,'morceaux de facade,',no,'objets de',Object.keys(objets).length,'sortes')
// 4. le sol : rouge < 128 = rue (distance au bord), vert = plage, bleu = pelouse ; 1032 points pour 774 m
{const c=Buffer.from(part('champs')),n=info.fx,w=part('couvert')?Buffer.from(part('couvert')):null,g=Buffer.alloc((n*3+1)*n),T=Array.from({length:256},(_,k)=>{for(let q=0;q<8;q++)k=k&1?0xedb88320^(k>>>1):k>>>1;return k>>>0}),crc=b=>{let x=~0;for(const v of b)x=T[(x^v)&255]^(x>>>8);return ~x>>>0}
 const nc=w?Math.round(Math.sqrt(w.length/2)):0,lu=(x,y,k)=>{if(!w)return 0;const X=Math.min(nc-1.001,x/n*(nc-1)),Y=Math.min(nc-1.001,y/n*(nc-1)),i=X|0,j=Y|0,u=X-i,v=Y-j,z=(a,b)=>w[(b*nc+a)*2+k];return Math.round((z(i,j)*(1-u)+z(i+1,j)*u)*(1-v)+(z(i,j+1)*(1-u)+z(i+1,j+1)*u)*v)}
 for(let y=0;y<n;y++)for(let x=0;x<n;x++){const o=y*(n*3+1)+1+x*3;g[o]=c[(y*n+x)*4];g[o+1]=lu(x,y,0);g[o+2]=lu(x,y,1)}
 const bloc=(t,d)=>{const b=Buffer.concat([Buffer.from(t),d]),e=Buffer.alloc(4),f=Buffer.alloc(4);e.writeUInt32BE(d.length);f.writeUInt32BE(crc(b));return Buffer.concat([e,b,f])},h=Buffer.alloc(13);h.writeUInt32BE(n,0);h.writeUInt32BE(n,4);h[8]=8;h[9]=2
 fs.writeFileSync(S+`goudron_${i}_${j}.png`,Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),bloc('IHDR',h),bloc('IDAT',zlib.deflateSync(g)),bloc('IEND',Buffer.alloc(0))]))}
console.log('faces remises a l endroit',JSON.stringify(Z.r));console.log('kit',Object.entries(K.r).filter(e=>e[1][0]).map(e=>e[0]+' '+e[1].join('/')).join(', ')||'rien')
// 5. les modeles de rue : arbres, voitures garees, mobilier
{const lire=f=>{const q=new Uint8Array(fs.readFileSync(f)).slice().buffer,D=new DataView(q),v=D.getUint32(0,true),m=D.getUint32(4,true);let o=8;const g=(n,T)=>{const r=new T(q.slice(o,o+n*4));o+=n*4;return r};return {V:g(v*3,Float32Array),N:g(v*3,Float32Array),U:g(v*2,Float32Array),C:borne2(g(v*4,Float32Array)),I:g(m,Uint32Array)}}
 // l alpha des sommets dit la matiere : 1 peinture, .75 vitre, .5 metal
 const borne2=C=>C.map(x=>Math.min(1,Math.max(0,x)))
 // une carte de feuillage montre quatre petites touffes : on coupe chaque rectangle en quatre
 const touffes=p=>{const V=[],N=[],U=[],C=[],I=[],n=p.V.length/3/4;for(let q=0;q<n;q++){const s=[0,1,2,3].map(k=>q*4+k),uv=s.map(k=>[p.U[k*2],p.U[k*2+1]]),x0=Math.min(...uv.map(a=>a[0])),y0=Math.min(...uv.map(a=>a[1])),x1=Math.max(...uv.map(a=>a[0])),y1=Math.max(...uv.map(a=>a[1])),w=(x1-x0)||1,h=(y1-y0)||1
   const L=uv.map(a=>[(a[0]-x0)/w,(a[1]-y0)/h]),coin=(a,b)=>{let r=0;L.forEach((l,k)=>{const d=Math.hypot(l[0]-a,l[1]-b);if(d<Math.hypot(L[r][0]-a,L[r][1]-b))r=k});return s[r]},c=[coin(0,0),coin(1,0),coin(1,1),coin(0,1)]
   const mel=(T,t,a,b)=>[...Array(t).keys()].map(k=>(T[c[0]*t+k]*(1-a)+T[c[1]*t+k]*a)*(1-b)+(T[c[3]*t+k]*(1-a)+T[c[2]*t+k]*a)*b)
   for(let i=0;i<2;i++)for(let j=0;j<2;j++){const e=V.length/3;for(const [a,b] of [[0,0],[1,0],[1,1],[0,1]]){V.push(...mel(p.V,3,(i+a)/2,(j+b)/2));N.push(...mel(p.N,3,(i+a)/2,(j+b)/2));C.push(...mel(p.C,4,(i+a)/2,(j+b)/2));const [f,g]=i===j?[a,b]:[1-b,a];U.push(x0+w*(.02+.96*f),y0+h*(.02+.96*g))}I.push(e,e+1,e+2,e,e+2,e+3)}}
  return {V:Float32Array.from(V),N:Float32Array.from(N),U:Float32Array.from(U),C:Float32Array.from(C),I:Uint32Array.from(I)}}
 const D=S+'objets/';fs.mkdirSync(D,{recursive:true});let mo=0,liste=[]
 const noms=new Set(Object.keys(objets).filter(n=>objets[n].length).map(n=>n.startsWith('barriere')?'barriere':n)),fin=['neem','neem2','cailcedrat','ficus','manguier','badamier','flamboyant','nebeday']
 for(const n of noms){const M=J+'modeles/ville/'+n,G=new Glb(),P=[];if(fs.existsSync(M+'_feuilles.bin')){let p=lire(M+'_feuilles.bin');const quads=p.V.length/12===p.I.length/6;if(fin.includes(n)&&!quads)console.log('feuilles sans rectangles',n);if(fin.includes(n)&&quads)p=touffes(p);P.push({...p,m:G.mat('feuille',[1,1,1,1])});if(fs.existsSync(M+'_bois.bin'))P.push({...lire(M+'_bois.bin'),m:G.mat(['palmier','cocotier'].includes(n)?'stipe':'ecorce',[1,1,1,1])})}
  else if(fs.existsSync(M+'.bin'))P.push({...lire(M+'.bin'),m:G.mat(fs.existsSync(D+n+'.png')?n:'objet',[1,1,1,1])});else{console.log('modele absent',n);continue}
  G.maille(n,P);mo+=G.ecrire(D+n+'.glb');liste.push(n+' '+(P.reduce((a,p)=>a+p.I.length/3,0)))}
 console.log('objets',liste.length,mo.toFixed(1),'Mo :',liste.join(', '))}
