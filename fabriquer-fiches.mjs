// Fiche de chaque rue de Dakar, lue dans les donnees du jeu. Un seul fichier en sortie : dakar.json
// usage : node fabriquer-fiches.mjs lire part total dossier    puis    node fabriquer-fiches.mjs unir total dossier sortie.json
import fs from 'fs'; import zlib from 'zlib'
const J='C:/dev/SahelRush-Windows/SahelRush/', [mode,...A]=process.argv.slice(2)
const r=fs.readFileSync(J+'donnees_dakar/rues.bin'),n=r.readUInt32LE(0),m=r.readUInt32LE(4),P=k=>[r.readFloatLE(12+k*8),r.readFloatLE(16+k*8)],E=k=>[0,1,2,3,4].map(q=>r.readInt32LE(12+n*8+k*20+q*4))
const NOMS=JSON.parse(r.subarray(12+n*8+m*20)),seg=Array.from({length:m},(_,k)=>E(k))
const QU=JSON.parse(fs.readFileSync(J+'donnees_dakar/quartiers.json')).filter(q=>q[0]!=='Dakar'&&q[0].length<32)
const quartier=(x,z)=>{let b=1e18,t='';for(const q of QU){const d=(q[1]-x)**2+(q[2]-z)**2;if(d<b){b=d;t=q[0]}}return t}
// une rue = les troncons de meme nom dans un quartier ; une ruelle sans nom = la chaine de troncons entre deux carrefours
const deg=new Int32Array(n);for(const e of seg){deg[e[0]]++;deg[e[1]]++}
const pere=Int32Array.from({length:m},(_,k)=>k),tete=x=>{while(pere[x]!==x)x=pere[x]=pere[pere[x]];return x},cle=new Map(),parN=new Map()
const QS=seg.map(e=>{const a=P(e[0]),b=P(e[1]);return quartier((a[0]+b[0])/2,(a[1]+b[1])/2)})
seg.forEach((e,k)=>{if(e[2]){const c=e[2]+'|'+QS[k];if(cle.has(c))pere[tete(k)]=tete(cle.get(c));else cle.set(c,k)}else for(const s of [e[0],e[1]])if(deg[s]===2){if(parN.has(s)&&!seg[parN.get(s)][2])pere[tete(k)]=tete(parN.get(s));else parN.set(s,k)}})
const RUE=Int32Array.from({length:m},(_,k)=>tete(k))
if(mode==='lire'){
  const [part,total,dos]=[+A[0],+A[1],A[2]],L=fs.readdirSync(J+'donnees_dakar2').filter(f=>f.startsWith('s_')).sort().filter((_,k)=>k%total===part),F={}
  const fiche=k=>F[k]??={h:[],mur:{},piece:{},obj:{},sable:0,herbe:0,pav:0,ns:0,alt:[0,0]}
  const G=new Map();seg.forEach((e,k)=>{const a=P(e[0]),b=P(e[1]);for(let u=Math.floor((Math.min(a[0],b[0])-45)/48);u<=Math.floor((Math.max(a[0],b[0])+45)/48);u++)for(let v=Math.floor((Math.min(a[1],b[1])-45)/48);v<=Math.floor((Math.max(a[1],b[1])+45)/48);v++){const c=u*100003+v;G.has(c)||G.set(c,[]);G.get(c).push(k)}})
  const proche=(x,z,max)=>{let b=max,t=-1;for(const k of G.get(Math.floor(x/48)*100003+Math.floor(z/48))??[]){const e=seg[k],p=P(e[0]),q=P(e[1]),dx=q[0]-p[0],dz=q[1]-p[1],s=Math.max(0,Math.min(1,((x-p[0])*dx+(z-p[1])*dz)/(dx*dx+dz*dz||1))),d=Math.hypot(x-p[0]-dx*s,z-p[1]-dz*s)-e[3]/20;if(d<b){b=d;t=k}}return t}
  for(const f of L){const b=fs.readFileSync(J+'donnees_dakar2/'+f),a=b.readUInt32LE(0),I=JSON.parse(b.subarray(8,8+a)),B=zlib.zstdDecompressSync(b.subarray(8+a)),pa=n=>{const p=I.parts[n];return p&&p[1]?new Uint8Array(B.subarray(p[0],p[0]+p[1])).slice().buffer:null}
    const nx=I.nx,H=new Float32Array(pa('relief')),sol=(x,z)=>H[Math.min(nx-1,Math.max(0,Math.round((z-I.z0)/774*(nx-1))))*nx+Math.min(nx-1,Math.max(0,Math.round((x-I.x0)/774*(nx-1))))]
    const dans=(x,z)=>x>=I.x0+3&&z>=I.z0+3&&x<I.x0+771&&z<I.z0+771 // les carres se recouvrent de 6 m
    const q=pa('pres');if(q){const D=new DataView(q);let o=4;for(let g=0;g<D.getUint32(0,true);g++){const cx=D.getFloat32(o,true),cz=D.getFloat32(o+4,true),t=I.pieces[D.getUint32(o+8,true)],c=D.getUint32(o+12,true);o+=16;const d=new Float32Array(q.slice(o,o+c*64));o+=c*64
      for(let k=0;k<c;k++){const x=d[k*16+3]+cx,z=d[k*16+11]+cz;if(!dans(x,z))continue;const s=proche(x,z,22);if(s<0)continue;const R=fiche(RUE[s]);R.piece[t]=(R.piece[t]??0)+1
        const w=I.murs[Math.round(d[k*16+12])];if(w&&/^(mur|fen)/.test(t)){const h=w.map(v=>Math.round(Math.min(1,Math.max(0,v<=.0031308?v*12.92:1.055*v**(1/2.4)-.055))*15).toString(16).repeat(2)).join('');R.mur[h]=(R.mur[h]??0)+1}
        if(t==='acrotere'||t==='mur_plein'||t.startsWith('fenetre')){const c=Math.floor(x/12)+','+Math.floor(z/12);R.hh??={};const y=d[k*16+7]-sol(x,z)+(t==='acrotere'?0:3);if(!(R.hh[c]>y))R.hh[c]=+y.toFixed(1)}}}}
    for(const t of I.types){const q=pa('i_'+t);if(!q)continue;const d=new Float32Array(q);for(let k=0;k<d.length;k+=6){if(!dans(d[k],d[k+2]))continue;const s=proche(d[k],d[k+2],14);if(s<0)continue;const R=fiche(RUE[s]);R.obj[t]=(R.obj[t]??0)+1}}
    const w=pa('couvert');if(w){const C=new Uint8Array(w),c=Math.round(Math.sqrt(C.length/2));for(let y=0;y<c;y+=2)for(let x=0;x<c;x+=2){const X=I.x0+x/(c-1)*774,Z=I.z0+y/(c-1)*774;if(!dans(X,Z))continue;const s=proche(X,Z,6);if(s<0)continue;const R=fiche(RUE[s]);R.ns++;R.sable+=C[(y*c+x)*2]/255;R.herbe+=C[(y*c+x)*2+1]/255}}}
  for(const k in F){F[k].h=Object.values(F[k].hh??{});delete F[k].hh}
  fs.writeFileSync(`${dos}/f${part}.json`,JSON.stringify(F));console.log(part,L.length,'carres',Object.keys(F).length,'rues')
}else{
  const [total,dos,sortie]=[+A[0],A[1],A[2]],F={},plus=(a,b)=>{for(const k in b)a[k]=(a[k]??0)+b[k]}
  for(let p=0;p<total;p++){const D=JSON.parse(fs.readFileSync(`${dos}/f${p}.json`));for(const k in D){const d=D[k],R=F[k]??={h:[],mur:{},piece:{},obj:{},sable:0,herbe:0,ns:0};R.h.push(...d.h);plus(R.mur,d.mur);plus(R.piece,d.piece);plus(R.obj,d.obj);R.sable+=d.sable;R.herbe+=d.herbe;R.ns+=d.ns}}
  const G=new Map();seg.forEach((e,k)=>{const t=RUE[k];G.has(t)||G.set(t,[]);G.get(t).push(k)})
  const AR='neem neem2 ficus nebeday flamboyant manguier badamier cailcedrat palmier cocotier filao acacia papayer'.split(' '),AU=/^(t_|carrapide)/,ET=/^(etal|m_)/,CL=['','voie rapide','grande avenue','avenue','rue','rue','rue','ruelle','piste','passage']
  const top=(o,c,f=x=>x)=>Object.entries(o).sort((a,b)=>b[1]-a[1]).slice(0,c).map(e=>f(e[0])),som=(o,t)=>Object.entries(o).reduce((s,[k,v])=>s+(t(k)?v:0),0),med=L=>{if(!L.length)return null;const s=[...L].sort((a,b)=>a-b);return s[s.length>>1]},a1=x=>x==null?null:+x.toFixed(1)
  const rues=[];for(const [t,L] of G){let l=0,lg=0,ty={},su=0;const box=[1e9,1e9,-1e9,-1e9];let cx=0,cz=0;for(const k of L){const e=seg[k],a=P(e[0]),b=P(e[1]),d=Math.hypot(a[0]-b[0],a[1]-b[1]);l+=d;lg+=d*e[3]/10;ty[e[4]%100]=(ty[e[4]%100]??0)+d;if(e[4]>=100)su+=d;cx+=(a[0]+b[0])/2*d;cz+=(a[1]+b[1])/2*d;for(const p of[a,b]){box[0]=Math.min(box[0],p[0]);box[1]=Math.min(box[1],p[1]);box[2]=Math.max(box[2],p[0]);box[3]=Math.max(box[3],p[1])}}
    if(l<12)continue;const R=F[t]??{h:[],mur:{},piece:{},obj:{},sable:0,herbe:0,ns:0},nom=NOMS[seg[L[0]][2]]||'',q=QS[L[0]],cent=l/100,arb={},n100=v=>+(v/cent).toFixed(1);for(const k in R.obj)if(AR.includes(k.replace(/^arbre_/,'')))arb[k.replace('neem2','neem')]=(arb[k.replace('neem2','neem')]??0)+R.obj[k]
    const vo=som(R.obj,k=>AU.test(k)),et=som(R.obj,k=>ET.test(k)),bo=(R.piece.devanture??0)+(R.piece.rideau??0),large=lg/l,sable=R.ns?R.sable/R.ns:null,vie=et*3+bo+vo*.3
    rues.push({id:t,nom,q,centre:[a1(cx/l),a1(cz/l)],boite:box.map(Math.round),longueur:Math.round(l),largeur:a1(large),type:+top(ty,1)[0],sens_unique:su>l/2,
      maisons:{points:R.h.length,hauteur:a1(med(R.h)),haut_max:R.h.length?a1(Math.max(...R.h)):null,couleurs:top(R.mur,4),boutiques:n100(bo),balcons:n100(som(R.piece,k=>/^balcon/.test(k))),etat:(R.piece.fers_attente??0)>R.h.length*.15?'en construction':'fini'},
      sol:{sable:sable==null?null:+sable.toFixed(2),herbe:R.ns?+(R.herbe/R.ns).toFixed(2):null},arbres:Object.fromEntries(Object.entries(arb).sort((a,b)=>b[1]-a[1])),
      voitures:{garees_100m:n100(vo),modeles:top(Object.fromEntries(Object.entries(R.obj).filter(e=>AU.test(e[0]))),3,s=>s.replace(/^t_/,''))},etals_100m:n100(et),poteaux:R.obj.poteau??0,lampadaires:R.obj.lampadaire??0,feux:R.obj.feu??0,
      passants_100m:+Math.min(40,(1.5+vie/cent*.9)*(large<5?.7:1)).toFixed(1)})}
  // le quartier : moyennes de ses rues, pesees par la longueur
  const Q={};for(const s of rues)(Q[s.q]??=[]).push(s);const qs=Object.entries(Q).map(([nom,L])=>{const l=L.reduce((s,x)=>s+x.longueur,0),my=f=>{let s=0,w=0;for(const x of L){const v=f(x);if(v!=null){s+=v*x.longueur;w+=x.longueur}}return w?+(s/w).toFixed(2):null},ar={},co={};for(const x of L){plus(ar,x.arbres);x.maisons.couleurs.forEach((c,k)=>co[c]=(co[c]??0)+(4-k)*x.longueur)}const c=QU.find(q=>q[0]===nom),sa=my(x=>x.sol.sable),pa=my(x=>x.passants_100m)
    return {nom,centre:[c[1],c[2]],rues:L.length,km:+(l/1000).toFixed(1),hauteur:my(x=>x.maisons.hauteur),couleurs:top(co,6),sable:sa,herbe:my(x=>x.sol.herbe),arbres:ar,garees_100m:my(x=>x.voitures.garees_100m),etals_100m:my(x=>x.etals_100m),passants_100m:pa}}).sort((a,b)=>b.km-a.km)
  for(const q of qs){q.style=q.hauteur>=14?'immeubles':q.hauteur>=8?'maisons a etages':q.hauteur>0?'maisons basses':'peu bati'}
  const sources={mesure:'rues, noms, largeurs, arbres, hauteurs : OpenStreetMap, Open Buildings, Sentinel-2, via les donnees du jeu',estime:'couleurs des murs, voitures garees et etals hors des rues relevees en photo ; passants_100m, calcule depuis boutiques, etals et voitures',absent:'tenues, panneaux, ponts : pas encore releves rue par rue'}
  const txt=`{"format":1,"repere":"metres, x est, z sud","types":${JSON.stringify(CL)},"sources":${JSON.stringify(sources)},\n"quartiers":[\n${qs.map(q=>JSON.stringify(q)).join(',\n')}\n],\n"rues":[\n${rues.map(({q,...s})=>JSON.stringify({...s,quartier:q})).join(',\n')}\n]}\n`;fs.writeFileSync(sortie,txt);JSON.parse(txt)
  console.log(qs.length,'quartiers,',rues.length,'rues dont',rues.filter(s=>s.nom).length,'avec un nom,',rues.filter(s=>s.maisons.points).length,'avec des maisons,',(txt.length/1e6).toFixed(1),'Mo')
  for(const q of qs.slice(0,6))console.log(JSON.stringify(q));const pk=rues.find(s=>/Pompidou/i.test(s.nom));console.log(JSON.stringify(pk))
}
