// La vraie ville autour du quartier, en volumes simples (secteurs voisins du jeu) : autour_i_j.glb
// usage : node exporter-autour.mjs 1 -1
import fs from 'fs'; import zlib from 'zlib'
const J='C:/dev/SahelRush-Windows/SahelRush/donnees_dakar2/', S='C:/dev/SahelRush-Unreal/export/', [si,sj]=process.argv.slice(2).map(Number)
const j={asset:{version:'2.0',generator:'Sahel Rush'},scene:0,scenes:[{nodes:[]}],nodes:[],meshes:[],materials:[{name:'lointain'}],accessors:[],bufferViews:[],buffers:[{}]}, t=[]; let n=0
const acc=(T,type,cible)=>{const B=Buffer.from(T.buffer,T.byteOffset,T.byteLength),k={SCALAR:1,VEC2:2,VEC3:3,VEC4:4}[type];j.bufferViews.push({buffer:0,byteOffset:n,byteLength:B.length,target:cible});t.push(B);n+=B.length
  const A={bufferView:j.bufferViews.length-1,componentType:T instanceof Uint32Array?5125:5126,count:T.length/k,type};if(type==='VEC3'){A.min=[1e9,1e9,1e9];A.max=[-1e9,-1e9,-1e9];T.forEach((v,q)=>{A.min[q%3]=Math.min(A.min[q%3],v);A.max[q%3]=Math.max(A.max[q%3],v)})}j.accessors.push(A);return j.accessors.length-1}
let triangles=0
for(let a=si-2;a<=si+2;a++)for(let b=sj-2;b<=sj+2;b++){ if(a===si&&b===sj)continue
  const f=J+`l_${a}_${b}.dkr`; if(!fs.existsSync(f))continue
  const r=new Uint8Array(zlib.zstdDecompressSync(fs.readFileSync(f).subarray(8))).buffer, D=new DataView(r), cx=D.getFloat32(4,true), cz=D.getFloat32(8,true), v=D.getUint32(12,true), m=D.getUint32(16,true); let o=20
  const g=(k,T)=>{const x=new T(r.slice(o,o+k*4));o+=k*4;return x}, V=g(v*3,Float32Array), N=g(v*3,Float32Array), U=g(v*2,Float32Array), C=g(v*4,Float32Array), I=g(m,Uint32Array)
  const q=[]; for(let k=0;k<m;k+=3){const s=[I[k],I[k+1],I[k+2]]; if(s.every(e=>U[e*2]<-.5&&V[e*3+1]<-1.5))continue // fond de la mer : jamais vu
    const [p,w,x]=s.map(e=>e*3),e1=[0,1,2].map(z=>V[w+z]-V[p+z]),e2=[0,1,2].map(z=>V[x+z]-V[p+z]),c=(e1[1]*e2[2]-e1[2]*e2[1])*N[p]+(e1[2]*e2[0]-e1[0]*e2[2])*N[p+1]+(e1[0]*e2[1]-e1[1]*e2[0])*N[p+2]; q.push(s[0],...(c<0?[s[2],s[1]]:[s[1],s[2]]))}
  for(let k=0;k<v;k++){V[k*3]+=cx;V[k*3+2]+=cz;if(U[k*2]<-.5&&V[k*3]>763&&V[k*3]<1541&&V[k*3+2]>-773&&V[k*3+2]<5)V[k*3+1]-=.25;C[k*4+3]=1;for(let z=0;z<3;z++)C[k*4+z]=Math.min(1,Math.max(0,C[k*4+z]))} // le sol precis du quartier passe devant
  if(!q.length)continue; triangles+=q.length/3
  j.meshes.push({name:`autour_${a}_${b}`,primitives:[{attributes:{POSITION:acc(V,'VEC3',34962),NORMAL:acc(N,'VEC3',34962),TEXCOORD_0:acc(U,'VEC2',34962),COLOR_0:acc(C,'VEC4',34962)},indices:acc(Uint32Array.from(q),'SCALAR',34963),material:0}]}); j.nodes.push({name:`autour_${a}_${b}`,mesh:j.meshes.length-1}); j.scenes[0].nodes.push(j.nodes.length-1)}
const bin=Buffer.concat(t); j.buffers[0].byteLength=bin.length; let x=Buffer.from(JSON.stringify(j)); x=Buffer.concat([x,Buffer.alloc((4-x.length%4)%4,32)]); const h=Buffer.alloc(20), e=Buffer.alloc(8)
h.write('glTF',0);h.writeUInt32LE(2,4);h.writeUInt32LE(28+x.length+bin.length,8);h.writeUInt32LE(x.length,12);h.write('JSON',16);e.writeUInt32LE(bin.length,0);e.write('BIN\0',4)
fs.writeFileSync(S+`autour_${si}_${sj}.glb`,Buffer.concat([h,x,e,bin])); console.log(j.meshes.length,'secteurs autour',triangles,'triangles',((28+x.length+bin.length)/1e6).toFixed(1),'Mo')
