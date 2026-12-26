// Alone: it prints all. From render.js: it prints only the faults, and gives its numbers.
const alone=require.main===module,say=(...a)=>{if(alone)console.log(...a);};let faults=0;const fault=(...a)=>{faults++;console.log(...a);};
const B=require('./packages-b.js'),S=require('./packages-s.js');
const parked=require('./parked.js'),DONE=new Set(['P0.270']); // DONE: finished before the go
const rows={},order={B:[],S:[]};
// eng/lane/lane.js compares the blocks by their id
const twice=[...B,...S].map(b=>b.id).find((id,i,all)=>all.indexOf(id)!==i);if(twice)fault('TWO BLOCKS WITH ONE ID',twice);
for(const [l,bl] of [['B',B],['S',S]])for(const b of bl)for(const r of b.rows){
  if(rows[r[0]])fault('DOUBLE',r[0]);
  if(r.length!==8)fault('BAD ROW',r[0],r.length);
  rows[r[0]]={id:r[0],lane:l,name:r[1],needs:r[3],hot:r[4],block:b.id,ms:b.milestone};order[l].push(r[0]);}
const known=new Set(Object.keys(rows));
for(const r of parked){if(known.has(r[0]))fault('DOUBLE parked',r[0]);known.add(r[0]);for(const n of r[3])if(!known.has(n))fault('UNKNOWN parked',r[0],n);}
for(const id in rows)for(const n of rows[id].needs)if(parked.some(p=>p[0]===n))fault('NEEDS A PARKED ROW',id,n);
// 1 needs exist and same-lane needs come earlier
for(const l of 'BS')order[l].forEach((id,i)=>{for(const n of rows[id].needs){
  if(!rows[n])fault('UNKNOWN',id,n);
  else if(rows[n].lane===l&&order[l].indexOf(n)>=i)fault('LATER',id,n);}});
// 2 run of the lanes, one unit of time for each row, boxes first. The first letter of a lane gives its list
const counted=id=>/^(?:[RKV]\d+(?:[a-z]\d*|\.\d+)?|P(?!0\.)\d+(?:[a-z]\d*|\.\d+)?|[BS]\d+\.[1-9]\d*)$/.test(id);
const old=id=>/^(?:[RKV]\d+|P(?!0\.)\d+)(?:[a-z]\d*|\.\d+)?$/.test(id);
// As in eng/lane/lane.js: this row runs alone. When its needs are done, no other row starts before it is done.
const ALONE=['P0.286'];
// The gate of the reviews is red above 30 counted rows (ADR-0823). The other lanes merge rows while one lane makes the review.
const REVIEW_AT=23;
function run(lanes){
 const done=new Set(DONE),q={B:order.B.filter(x=>!DONE.has(x)),S:[...order.S]},helped=[],idle=[],t=[];let time=0,cnt=0,reviews=0,most=0;const at={},last={};
 while(q.B.length+q.S.length&&time<600){
  const open=[],taken=[];
  // One lane makes the review in place of a row, each lane in its turn. The rows of the other lanes in this step come after it
  const review=cnt>=REVIEW_AT;let now=0;
  const alone=ALONE.find(id=>rows[id]&&!done.has(id)&&rows[id].needs.every(n=>done.has(n)));
  const why=id=>{const r=rows[id],miss=r.needs.filter(n=>!done.has(n)),hot=[...r.hot].filter(h=>h!=='R'&&open.some(o=>rows[o].hot.includes(h)));
    return alone&&id!==alone?alone+' runs alone':miss.length?id+' needs '+miss.join(' '):hot.length?id+' hot '+hot.join(''):null;};
  const apart=id=>!open.some(o=>rows[o].block===rows[id].block);
  for(const lane of lanes){
    if(review&&lane===lanes[reviews%lanes.length]){taken.push('REVIEW');continue;}
    // As in eng/lane/lane.js: a row of a block that no other lane has open goes first. A lane whose list is empty helps the other list
    const own=lane[0],other=own==='B'?'S':'B',list=q[own].length?own:other;
    let k=q[list].findIndex(id=>apart(id)&&!why(id));
    if(k<0&&list===own)k=q[list].findIndex(id=>!why(id));
    if(k<0){idle.push([lane,time,q[list].length?why(q[list][0])||q[list][0]+' is beside an open row of its block':'no row is left']);taken.push('-');continue;}
    const id=q[list].splice(k,1)[0];open.push(id);taken.push(id);if(list!==own)helped.push(id);
  }
  for(const id of open){done.add(id);at[id]=time;last[rows[id].lane]=time;if(counted(id))now++;}
  most=Math.max(most,cnt+now);cnt=review?now:cnt+now;if(review)reviews++;
  if(!open.length&&!review){fault('BLOCKED',time,q.B.slice(0,3),q.S.slice(0,3));break;}
  t.push([time,...taken,cnt]);
  time++;
 }
 if(most>30)fault('REVIEW TOO LATE',lanes.join(' '),most);
 return {t,idle,reviews,at,time,helped,last,most};
}
const r=run(['B','B2','S','S2']),two=run(['B','S']);
const all=Object.keys(rows);
say('rows',all.length,'B',order.B.length,'S',order.S.length,'counted B',order.B.filter(counted).length,'counted S',order.S.filter(counted).length,'old regex counts',all.filter(old).length);
say('steps',r.time,'with two lanes',two.time,'reviews at',REVIEW_AT,':',r.reviews,'most counted rows',r.most,'last row of each list at',JSON.stringify(r.last));
say('done before the go',[...DONE].join(' '),'| parked',parked.map(p=>p[0]).join(' '),'| helped',r.helped.join(' '));
say('a lane with nothing to take');for(const w of r.idle)say(w.join(' | '));
if(process.argv[2]==='t')for(const x of r.t)say(x.join('  '));
const ms={};for(const id of all){(ms[rows[id].ms]=ms[rows[id].ms]||[]).push(id);}say(Object.entries(ms).map(([k,v])=>k+': '+v.length).join('; '));
const stops=all.filter(id=>/STOP \d/.test(rows[id].name)&&/^(BOXES|MACHINES)/.test(rows[id].name));say('stops',stops.map(s=>s+'@'+r.at[s]).join(' '));
// 3 the owner never comes: which rows can still be done
let absent;
{const stopsN=new Set(['B5.9','B8.2','B8.3','B10.6','B10.7','S3.12','S6.8','S7.17','S10.9','B16.5']);
 const reach=(blocked)=>{const d=new Set();let g=true;while(g){g=false;for(const id of all)if(!d.has(id)&&!blocked.has(id)&&rows[id].needs.every(n=>d.has(n))){d.add(id);g=true;}}return d;};
 const d=reach(stopsN);absent={ABSENT:d.size-DONE.size,ABSENTB:[...d].filter(x=>rows[x].lane==='B'&&!DONE.has(x)).length,ABSENTS:[...d].filter(x=>rows[x].lane==='S').length};say('owner absent for ever: rows possible',d.size,'of',all.length,'B',[...d].filter(x=>rows[x].lane==='B').length,'S',[...d].filter(x=>rows[x].lane==='S').length);
 say('not possible:',all.filter(x=>!d.has(x)).join(' '));
 const judge=reach(new Set(['S2.7','S7.11','S8.13','S9.15']));say('no download permitted, judge rows out and nothing in place:',all.length-judge.size,'rows blocked',all.filter(x=>!judge.has(x)).join(' ').slice(0,200));
 const nophone=all.filter(id=>/T|H/.test(rows[id].hot)).length;say('rows with phone or scenario harness',nophone);
 // hot groups count
 const h={};for(const id of all)for(const c of rows[id].hot){h[c]=h[c]||{B:0,S:0};h[c][rows[id].lane]++;}say(JSON.stringify(h));
 // order of first use: a block that both lanes use
 say('cross needs:');for(const id of all)for(const n of rows[id].needs)if(rows[n].lane!==rows[id].lane)if(alone)process.stdout.write(id+'<-'+n+'  ');say();
}
// 4 the old window: each file has a row that deletes it, not later than B2.15, and no later row names it
for(const [f,,id] of require('./leaves.js')){if(!rows[id])fault('LEAVES unknown row',f,id);else if(order.B.indexOf(id)>order.B.indexOf('B2.15'))fault('LEAVES too late',f,id);}
for(const bl of [...B,...S])for(const x of bl.rows)if(/WindowUi/.test(x.join(' '))&&!['P0.289','B2.15'].includes(x[0]))fault('OLD WINDOW',x[0]);
if(faults)console.log(faults,'faults');else say('no fault');
module.exports={faults,STEPS:r.time,REVIEWS:r.reviews,REVIEWAT:REVIEW_AT,MOST:r.most,COUNTED:all.filter(counted).length,TWO:two.time,LASTB:r.last.B,LASTS:r.last.S,HELPED:r.helped.length,IDLE:r.idle.length,PLACES:r.time*4,
  HELPBLOCKS:[...new Set(r.helped.map(h=>rows[h].block))],stops:Object.fromEntries(stops.map(s=>[s,r.at[s]])),...absent};
