// Pour Unity : dans quel bloc de 64 m se trouve chaque morceau de facade, et quel maillage "loin" le remplace de loin.
// usage : node exporter-unity.mjs 1 -1   (apres exporter.mjs)
import fs from 'fs'; import zlib from 'zlib'
const [i,j]=process.argv.slice(2).map(Number),S='C:/dev/SahelRush-Unreal/export/'
const b=fs.readFileSync(`C:/dev/SahelRush-Windows/SahelRush/donnees_dakar2/s_${i}_${j}.dkr`),a=b.readUInt32LE(0),info=JSON.parse(b.subarray(8,8+a)),brut=zlib.zstdDecompressSync(b.subarray(8+a))
const part=n=>brut.subarray(info.parts[n][0],info.parts[n][0]+info.parts[n][1]),loin={},blocs={}
{const d=part('loin');let o=4;for(let k=0;k<d.readUInt32LE(0);k++){loin[d.readFloatLE(o)+','+d.readFloatLE(o+4)]=k;o+=16+d.readUInt32LE(o+8)*48+d.readUInt32LE(o+12)*4}}
{const d=part('pres');let o=4;for(let g=0;g<d.readUInt32LE(0);g++){const c=d.readFloatLE(o)+','+d.readFloatLE(o+4),t=info.pieces[d.readUInt32LE(o+8)],n=d.readUInt32LE(o+12);if(!(c in loin))throw Error('bloc sans version simple '+c);(blocs[t]??=[]).push([loin[c],n]);o+=16+n*64}}
const J=JSON.parse(fs.readFileSync(S+`s_${i}_${j}.json`));let n=0
for(const t in J.facades){const s=blocs[t].reduce((a,q)=>a+q[1],0);if(s!==J.facades[t].length)throw Error(t+' '+s);n+=s}
fs.writeFileSync(S+`blocs_${i}_${j}.json`,JSON.stringify(blocs));console.log(n,'morceaux dans',Object.keys(loin).length,'blocs')
