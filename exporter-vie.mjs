// Sort la vie de la rue pour Unreal : reseau des rues, trottoirs, passants qui marchent, voitures de la circulation
// usage : node exporter-vie.mjs 1 -1   (apres exporter.mjs)
import fs from 'fs'; import zlib from 'zlib'
const J='C:/dev/SahelRush-Windows/SahelRush/', S='C:/dev/SahelRush-Unreal/export/'
const [i,j]=process.argv.slice(2).map(Number)
const b=fs.readFileSync(J+`donnees_dakar2/s_${i}_${j}.dkr`), a=b.readUInt32LE(0), info=JSON.parse(b.subarray(8,8+a)), brut=zlib.zstdDecompressSync(b.subarray(8+a))
const part=n=>{const p=info.parts[n];return new Uint8Array(brut.subarray(p[0],p[0]+p[1])).slice()}
const T=774,x0=info.x0,z0=info.z0,nx=info.nx,H=new Float32Array(part('relief').buffer),ch=part('champs'),fx=info.fx
const champ=(x,z,k)=>{const u=Math.min(fx-1.001,Math.max(0,(x-x0)/T*fx-.5)),v=Math.min(fx-1.001,Math.max(0,(z-z0)/T*fx-.5)),p=u|0,q=v|0,s=u-p,t=v-q,c=(m,n)=>ch[(n*fx+m)*4+k]/255;return (c(p,q)*(1-s)+c(p+1,q)*s)*(1-t)+(c(p,q+1)*(1-s)+c(p+1,q+1)*s)*t}
const bord=(x,z)=>champ(x,z,0)*16-8, mur=(x,z)=>champ(x,z,3)*12-4
const dedans=(x,z,m=6)=>x>x0+m&&z>z0+m&&x<x0+T-m&&z<z0+T-m
// reseau
const r=fs.readFileSync(J+'donnees_dakar/rues.bin'),n=r.readUInt32LE(0),m=r.readUInt32LE(4),P=k=>[r.readFloatLE(12+k*8),r.readFloatLE(16+k*8)],E=k=>[0,1,2,3,4].map(q=>r.readInt32LE(12+n*8+k*20+q*4))
const num=new Map(),noeuds=[],arcs=[],id=k=>{if(!num.has(k)){num.set(k,noeuds.length);noeuds.push(P(k).map(v=>+v.toFixed(2)))}return num.get(k)}
const tous=[];for(let k=0;k<m;k++){const e=E(k),p=P(e[0]),q=P(e[1]);if(!dedans(...p)||!dedans(...q))continue;tous.push([e,p,q]);if(e[4]%100<9&&e[3]>=60)arcs.push(id(e[0]),id(e[1]),e[3],e[4]>=100?1:0)}
// obstacles poses : la vraie emprise au sol de chaque objet, tournee comme lui
const O=JSON.parse(fs.readFileSync(S+`s_${i}_${j}.json`)).objets,durs=new Map(),cle=(x,z)=>Math.floor(x/8)+','+Math.floor(z/8),D0=new Map()
const taille=t=>{if(!D0.has(t)){const f=fs.readFileSync(S+`objets/${t.startsWith('barriere')?'barriere':t}.glb`),g=JSON.parse(f.subarray(20,20+f.readUInt32LE(12))),q=g.meshes.flatMap(m=>m.primitives.map(p=>g.accessors[p.attributes.POSITION]));D0.set(t,[0,2].map(k=>[Math.min(...q.map(a=>a.min[k])),Math.max(...q.map(a=>a.max[k]))]))}return D0.get(t)}
const PIED=/^(i_|v_|arbre|cocotier|palmier|pot_|poteau|lampadaire|feu)/ // arbres et poteaux : le pied compte, pas les branches
for(const t in O)for(const [rang,e] of O[t].entries()){const [X,Z]=taille(t),auto=t.startsWith('t_')||t.startsWith('carr'),fin=!auto&&(PIED.test(t)||Math.max(X[1]-X[0],Z[1]-Z[0])>3.4),c=Math.cos(e[3]),s=Math.sin(e[3]),q=e[4]
  const o=fin?{x:e[0],z:e[2],c,s,l:.25,w:.25}:{x:e[0]+(c*(X[0]+X[1])+s*(Z[0]+Z[1]))/2*q,z:e[2]+(-s*(X[0]+X[1])+c*(Z[0]+Z[1]))/2*q,c,s,w:(X[1]-X[0])/2*q,l:(Z[1]-Z[0])/2*q}
  o.t=t;o.r=rang;const k=cle(o.x,o.z);durs.has(k)||durs.set(k,[]);durs.get(k).push(o)}
const libre=(x,z,g)=>{for(let u=-1;u<2;u++)for(let v=-1;v<2;v++)for(const o of durs.get(cle(x+u*8,z+v*8))??[]){const a=x-o.x,b=z-o.z,p=Math.abs(a*o.c-b*o.s)-o.w,q=Math.abs(a*o.s+b*o.c)-o.l;if(Math.hypot(Math.max(p,0),Math.max(q,0))<g)return false}return true}
const passe=(p,q)=>{const l=Math.hypot(q[0]-p[0],q[1]-p[1])||1,d=[(q[0]-p[0])/l,(q[1]-p[1])/l];for(let s=0;s<=l;s+=.3)for(const c of [-.42,0,.42])if(!libre(p[0]+d[0]*s-d[1]*c,p[1]+d[1]*s+d[0]*c,.2))return false;return true}
// trottoirs : un point tous les 2 m, des deux cotes ; coupes la ou ca ne passe pas
const trottoirs=[],fins=[];let ml=0
for(const [e,p,q] of tous){if(e[4]%100<1)continue;const l=Math.hypot(q[0]-p[0],q[1]-p[1]);if(l<7)continue;const d=[(q[0]-p[0])/l,(q[1]-p[1])/l]
  for(const c of [1,-1]){let C=[];const fin=()=>{if(C.length>=6){trottoirs.push(...C);fins.push(trottoirs.length);ml+=C.length*2}C=[]}
    for(let s=2;s<l-2;s+=2){let ok=null;const w=e[3]/10;for(let g=Math.max(1.5,w/2-1.5);g<w/2+7;g+=.3){const x=p[0]+d[0]*s-d[1]*c*g,z=p[1]+d[1]*s+d[0]*c*g;if(!dedans(x,z,2))break;const bo=bord(x,z);if(bo>5)break;if(bo>.7&&mur(x,z)>.6&&libre(x,z,.68)){ok=[+x.toFixed(2),+z.toFixed(2)];break}}
      if(!ok||(C.length&&(Math.hypot(ok[0]-C.at(-1)[0],ok[1]-C.at(-1)[1])>3.6||!passe(C.at(-1),ok))))fin();if(ok)C.push(ok)}fin()}}
// files : la voie de droite de chaque rue, un point tous les 3 m, qui contourne les voitures garees
const files=[],finsf=[],bouts=[];let tot=0,pire=0
for(let k=0;k<arcs.length;k+=4){const p=noeuds[arcs[k]],q=noeuds[arcs[k+1]],l=Math.hypot(q[0]-p[0],q[1]-p[1]),w=arcs[k+2]/10,u=arcs[k+3]
  for(const c of u?[1]:[1,-1]){const A=c>0?p:q,B=c>0?q:p,d=[(B[0]-A[0])/l,(B[1]-A[1])/l],g0=u?Math.min(2.2,w*.2):Math.min(3.2,Math.max(1.5,w*.25)),e=Math.min(l*.4,5),n=Math.max(1,Math.round((l-2*e)/3)),pt=(s,g)=>[A[0]+d[0]*s-d[1]*g,A[1]+d[1]*s+d[0]*g],G=[]
    for(let t=0;t<=n;t++){const s=e+(l-2*e)*t/n;let g=g0;for(let z=0;z<=4;z+=.2){const L=[g0-z,g0+z].filter(v=>u?Math.abs(v)<w/2-1:v>.9&&v<w/2-.9),o=L.find(v=>{const x=pt(s,v);return libre(x[0],x[1],1.15)&&bord(x[0],x[1])<-.9});if(o!==undefined){g=o;break}}G.push(g)}
    // l ecart est tenu avant et apres l obstacle, puis lisse
    const D=G.map((_,t)=>{let m=0;for(let z=-2;z<=2;z++){const v=(G[t+z]??g0)-g0;if(Math.abs(v)>Math.abs(m))m=v}return m}),F=D.map((_,t)=>{let s=0,n=0;for(let z=-1;z<=1;z++)if(D[t+z]!==undefined){s+=D[t+z];n++}return s/n})
    F.forEach((v,t)=>{const x=pt(e+(l-2*e)*t/n,g0+v);tot++;if(!libre(x[0],x[1],1))pire++;files.push([+x[0].toFixed(2),+x[1].toFixed(2)])});finsf.push(files.length);bouts.push(c>0?arcs[k]:arcs[k+1],c>0?arcs[k+1]:arcs[k])}}
// ce qui bouche quand meme une voie : importer.py ne le pose pas
const oter={};for(const [x,z] of files)for(let u=-1;u<2;u++)for(let v=-1;v<2;v++){const k=cle(x+u*8,z+v*8),L=durs.get(k);if(!L)continue;durs.set(k,L.filter(o=>{const a=x-o.x,b=z-o.z,p=Math.abs(a*o.c-b*o.s)-o.w,q=Math.abs(a*o.s+b*o.c)-o.l;if(Math.hypot(Math.max(p,0),Math.max(q,0))>=1)return true;(oter[o.t]??=[]).push(o.r);return false}))}
console.log('otes de la voie',JSON.stringify(Object.fromEntries(Object.entries(oter).map(([k,v])=>[k,v.length+'/'+O[k].length]))))
fs.writeFileSync(S+`vie_${i}_${j}.json`,JSON.stringify({coin:[x0,z0],pas:T/(nx-1),nx,relief:[...H].map(v=>+v.toFixed(2)),noeuds,files,fins_files:finsf,bouts,trottoirs,fins_trottoirs:fins,oter}))
console.log(noeuds.length,'carrefours,',finsf.length,'files,',fins.length,'trottoirs,',ml,'m ; points de file',tot,'dont genes',pire)
// controle : un passant marche jusqu a 40 cm du trajet, de chaque cote
let deb=0,essais=0,dans=0;for(const f of fins){for(let k=deb+1;k<f;k++){const p=trottoirs[k-1],q=trottoirs[k],l=Math.hypot(q[0]-p[0],q[1]-p[1])||1,d=[(q[0]-p[0])/l,(q[1]-p[1])/l];for(let s=0;s<l;s+=.4)for(const c of [-.4,0,.4]){essais++;if(!libre(p[0]+d[0]*s-d[1]*c,p[1]+d[1]*s+d[0]*c,.12))dans++}}deb=f}
console.log('points de marche',essais,'dans un objet',dans)
console.log([...D0].map(([n,q])=>n+' '+q.map(v=>(v[1]-v[0]).toFixed(1)).join('x')).join(', '))
{let d=0;const h={};finsf.forEach((f,k)=>{let m=9;for(;d<f;d++)for(let g=.2;g<1.2;g+=.1)if(!libre(files[d][0],files[d][1],g)){if(g<m)m=g;break}if(m<1)h[k]=m.toFixed(1)});console.log('files serrees (place de chaque cote du centre, m)',JSON.stringify(h))}
