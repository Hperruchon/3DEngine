// node lane/render.js : makes order.md. The numbers of the play come from check.js, so no argument is necessary.
const fs=require('fs');
const play=require('./check.js');
const L={B:require('./packages-b.js'),S:require('./packages-s.js')};
const esc=s=>s.replace(/\|/g,'/');
function table(b){
  let o='| No. | Package | Source | Needs | Files | Done when | If it fails, keep |\n|---|---|---|---|---|---|---|\n';
  for(const [id,name,src,needs,hot,files,proof,keep] of b.rows)
    o+=`| ${id} | ${esc(name)} | ${esc(src)} | ${needs.length?needs.join(', '):'-'} | ${hot?'['+[...hot].join('')+'] ':''}${esc(files)} | ${esc(proof)} | ${esc(keep)} |\n`;
  return o;}
function block(b,h){return `#### ${b.id==='P0'?'P0, '+(b.lane==='B'?'first lane':'second lane'):b.id}. ${b.title}\n\nPlan: ${/^\d+$/.test(b.milestone)?'milestone '+b.milestone:b.milestone}. Sheet: ${b.sheet}. Next stop: ${b.stop}.\nStop condition: ${b.halt}\n\n${table(b)}\n`;}
const out={P0:block(L.B[0])+block(L.S[0]),B:L.B.slice(1).map(block).join(''),S:L.S.slice(1).map(block).join('')};
let t=fs.readFileSync(__dirname+'/order.template.md','utf8');
out.PARKED='| No. | Package | Source | Needs | It waits for | Files | Until then |\n|---|---|---|---|---|---|---|\n'+require('./parked.js').map(r=>`| ${r[0]} | ${esc(r[1])} | ${esc(r[2])} | ${r[3].join(', ')} | ${esc(r[6])} | ${esc(r[5])} | ${esc(r[7])} |`).join('\n');
out.LEAVES='| Old file | What takes its place in `Window/` | Row that deletes it |\n|---|---|---|\n'+require('./leaves.js').map(x=>`| \`${x[0]}\` | ${x[1]} | ${x[2]} |`).join('\n');for(const k of ['P0','B','S','PARKED','LEAVES']){if(!t.includes(`{{${k}}}`))throw k;t=t.replace(`{{${k}}}`,()=>out[k].trimEnd()+'\n');}
const n={B:0,S:0,a:0};const rows=[];for(const l of 'BS')for(const b of L[l])for(const r of b.rows){n[l]++;rows.push(r);}
const all=n.B+n.S,rev=play.REVIEWS,m=all-1+rev;
const gap=(a,b)=>Math.abs(play.stops[a]-play.stops[b]),gaps=[Math.max(gap('S3.12','B5.9'),gap('S3.12','S6.8'),gap('B5.9','S6.8')),gap('S7.17','B8.2')];
const list=a=>a.length>1?a.slice(0,-1).join(', ')+' and '+a[a.length-1]:a.join('');
const v={STEPS:play.STEPS,COUNTED:play.COUNTED,LASTB:play.LASTB,LASTS:play.LASTS,HELPED:play.HELPED,HELPBLOCKS:list(play.HELPBLOCKS),IDLE:play.IDLE,HELPSTEPS:play.HELPSTEPS,ABSENT:play.ABSENT,ABSENTB:play.ABSENTB,ABSENTS:play.ABSENTS,
  MA:play.stops['S3.12'],BA:play.stops['B5.9'],MB:play.stops['S6.8'],BB:play.stops['B8.2'],MC:play.stops['S7.17'],BC:play.stops['B10.6'],MD:play.stops['S10.9'],GAPA:gaps[0],GAPB:gaps[1],GAPMAX:Math.max(...gaps),
  ALL:all,TODO:all-1,NB:n.B,NS:n.S,REV:rev,MERGES:m,RUNS:3*m,JOBS:21*m,HOURS:Math.round(3*m*7.5/60),WAIT:Math.round(m*7.5/60),ADR:rows.filter(r=>/ADR/.test(r[5])&&!/no ADR/.test(r[5])).length};
t=t.replace(/\{\{([A-Z]+)\}\}/g,(x,k)=>{if(!(k in v))throw k;return v[k];});
fs.writeFileSync(__dirname+'/../order.md',t);
if(play.faults){console.log('order.md is written, but check.js gives faults');process.exitCode=1;}
console.log(v,t.length,'bytes',t.split('\n').length,'lines');
