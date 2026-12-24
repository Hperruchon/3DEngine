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
function block(b,h){return `#### ${b.id.startsWith('P0')?'P0, '+(b.lane==='B'?'first lane':'second lane'):b.id}. ${b.title}\n\nPlan: ${/^\d+$/.test(b.milestone)?'milestone '+b.milestone:b.milestone}. Sheet: ${b.sheet}. Next stop: ${b.stop}.\nStop condition: ${b.halt}\n\n${table(b)}\n`;}
const out={P0:block(L.B[0])+block(L.S[0]),B:L.B.slice(1).map(block).join(''),S:L.S.slice(1).map(block).join('')};
let t=fs.readFileSync(__dirname+'/order.template.md','utf8');
out.PARKED='| No. | Package | Source | Needs | It waits for | Files | Until then |\n|---|---|---|---|---|---|---|\n'+require('./parked.js').map(r=>`| ${r[0]} | ${esc(r[1])} | ${esc(r[2])} | ${r[3].join(', ')} | ${esc(r[6])} | ${esc(r[5])} | ${esc(r[7])} |`).join('\n');
out.LEAVES='| Old file | What takes its place in `Window/` | Row that deletes it |\n|---|---|---|\n'+require('./leaves.js').map(x=>`| \`${x[0]}\` | ${x[1]} | ${x[2]} |`).join('\n');for(const k of ['P0','B','S','PARKED','LEAVES']){if(!t.includes(`{{${k}}}`))throw k;t=t.replace(`{{${k}}}`,()=>out[k].trimEnd()+'\n');}
const n={B:0,S:0,a:0};const rows=[];for(const l of 'BS')for(const b of L[l])for(const r of b.rows){n[l]++;rows.push(r);}
const all=n.B+n.S,rev=play.REVIEWS,m=all-1+rev;
const list=a=>a.length>1?a.slice(0,-1).join(', ')+' and '+a[a.length-1]:a.join('');
// The stops in groups: the last stop of a group is at most VISIT steps after its first one. A stop that waits for the visit at
// another stop, directly or through other rows, is never in its group.
const VISIT=10,NAMES={'B5.9':'boxes 1','B8.2':'boxes 2','B10.6':'boxes 3','S3.12':'machines 1','S6.8':'machines 2','S7.17':'machines 3','S10.9':'machines 4'};
const needs={};for(const l of 'BS')for(const b of L[l])for(const r of b.rows)needs[r[0]]=r[3];
const before={},needed=id=>before[id]??=new Set(needs[id].flatMap(n=>[n,...needed(n)]));
const groups=[];for(const [id,at] of Object.entries(play.stops).sort((a,b)=>a[1]-b[1])){if(!NAMES[id])throw id;const g=groups.find(g=>at-g[0].at<=VISIT&&!g.some(s=>needed(id).has(s.id)));if(g)g.push({id,at});else groups.push([{id,at}]);}
const v={STEPS:play.STEPS,TWO:play.TWO,COUNTED:play.COUNTED,LASTB:play.LASTB,LASTS:play.LASTS,HELPED:play.HELPED,HELPBLOCKS:list(play.HELPBLOCKS),IDLE:play.IDLE,PLACES:play.PLACES,ABSENT:play.ABSENT,ABSENTB:play.ABSENTB,ABSENTS:play.ABSENTS,
  MA:play.stops['S3.12'],BA:play.stops['B5.9'],MB:play.stops['S6.8'],BB:play.stops['B8.2'],MC:play.stops['S7.17'],BC:play.stops['B10.6'],MD:play.stops['S10.9'],VISITS:groups.length,VISITGAP:VISIT,GROUPS:groups.map(g=>g.length>1?`${list(g.map(s=>NAMES[s.id]))} within ${g[g.length-1].at-g[0].at} steps`:`${NAMES[g[0].id]} alone`).join('; '),REVAT:play.REVIEWAT,MOST:play.MOST,
  ALL:all,TODO:all-1,NB:n.B,NS:n.S,REV:rev,MERGES:m,ADR:rows.filter(r=>/ADR/.test(r[5])&&!/no ADR/.test(r[5])).length};
t=t.replace(/\{\{([A-Z]+)\}\}/g,(x,k)=>{if(!(k in v))throw k;return v[k];});
fs.writeFileSync(__dirname+'/../order.md',t);
if(play.faults){console.log('order.md is written, but check.js gives faults');process.exitCode=1;}
console.log(v,t.length,'bytes',t.split('\n').length,'lines');
