// The tool of the lanes (ADR-0289, TASK-0640). Two sessions work at the same time, one for each lane: B and S.
// The rules are in docs/design/order.md, sections 2, 5 and 7. The rows are in docs/design/lane/. store.js holds the files.
//
//   take   <lane> [session]                 takes the lane and prints the session number
//   due    <lane>                           the scheduled task: takes the lane and prints the session number if a session is
//                                           necessary. Exit 2: the lane is alive, or it waits and a session looked today
//   mine   <lock> <session>                 exit 0 and a new time if the lock is yours, else exit 1
//   lock   <merge|review|plan> <session>    takes one of the three other locks
//   give   <lock> <session>                 gives a lock back
//   next   <lane>                           prints the next free row. Exit 2: no row is free
//   start  <lane> <session> <row>           opens the row, and holds its shared files
//   merged <lane> <session> <row>           the row is on main: gives its shared files back
//   leave  <lane> <session> <row>           the branch is left or the row is parked: gives its shared files back
//   done   <row>                            adds the row to done.json, in the branch of the row
//   park   <row> <reason>                   next does not give this row until "unpark"
//   unpark <row>
//   wait   <lane> <session> <what> <reason> no row is free. <what>: the rows or answers, with a comma between them
//   resume <lane>                           the lane does not wait any more
//   visit  <stop row> <date> <words>        the owner answered at this stop
//   status
'use strict';
const path = require('path');
const { LANES, now, locks, data, read, write, writeText, remove, exclusive, lockFile, readLock, alive, waitingFile } = require('./store.js');

const OTHER_LOCKS = ['merge', 'review', 'plan'];
// A row that changes names in each file: no other row is open at the same time (docs/design/order.md, section 8.1).
const ALONE = ['P0.286'];
// A lane that waits gets one session in this time. It looks for an answer of the owner, a due date or a red run.
const WAITING_LOOK_MS = 24 * 60 * 60 * 1000;

const doneFile = path.join(data, 'done.json');
const parkedFile = path.join(data, 'parked-rows.json');
const visitsFile = path.join(locks, 'visits.json');
const openFile = lane => path.join(locks, `open-${lane}.json`);

function stop(message) { throw new Error(message); }
function need(value, text) { return value === undefined || value === '' ? stop('Missing argument: ' + text) : value; }
function laneName(value) { return LANES.includes(value) ? value : stop('The lane must be B or S.'); }
function lockName(value) { return [...LANES, ...OTHER_LOCKS].includes(value) ? value : stop('The lock must be B, S, merge, review or plan.'); }
const otherLane = lane => (lane === 'B' ? 'S' : 'B');

function mine(name, session) {
  const lock = readLock(name);
  if (lock === null || lock.session !== need(session, 'the session number'))
    stop(`The lock ${name} is not yours. Stop at once, change nothing, end the session.`);
  write(lockFile(name), { ...lock, time: now });
}

function take(name, session) {
  const lock = readLock(name);
  if (alive(lock) && lock.session !== session) stop(`The lock ${name} belongs to session ${lock.session}. It is alive.`);
  write(lockFile(name), { session, time: now });
}

// The rows, their order in each lane, and what is true about them now.
function plan() {
  const all = {}, order = { B: [], S: [] };
  for (const [lane, file] of [['B', 'packages-b.js'], ['S', 'packages-s.js']])
    for (const block of require(path.join(data, file)))
      for (const [id, name, , needs, letters] of block.rows) {
        // The owner tries the app at a stop row. check.js finds these rows in the same way.
        all[id] = { id, lane, name, needs, letters: [...letters], block: block.id, sheet: block.sheet, stop: /^(BOXES|MACHINES) STOP \d/.test(name) };
        order[lane].push(id);
      }
  return {
    all, order,
    done: new Set(read(doneFile, [])),
    parked: read(parkedFile, {}),
    visited: new Set(read(visitsFile, []).map(visit => visit.stop)),
    open: { B: read(openFile('B'), []), S: read(openFile('S'), []) },
  };
}
const known = (p, id) => (p.all[need(id, 'the row')] ? id : stop('Unknown row: ' + id));

// The letter R stands for the rules. The two lanes change them in turn, so it holds nothing, as in check.js.
const shared = (row, letters) => row.letters.filter(letter => letter !== 'R' && letters.includes(letter));

// The reason why this lane cannot start the row now, or null.
function held(p, lane, row) {
  if (p.open[lane].includes(row.id)) return 'this lane has it open';
  if (p.open[otherLane(lane)].includes(row.id)) return 'the other lane has it open';
  if (p.parked[row.id]) return 'it is parked: ' + p.parked[row.id];
  const missing = row.needs.filter(id => !p.done.has(id));
  if (missing.length > 0) return 'it needs ' + missing.join(', ');
  const unseen = row.needs.filter(id => p.all[id].stop && !p.visited.has(id));
  if (unseen.length > 0) return 'it waits for the visit of the owner at ' + unseen.join(', ');
  const others = p.open[otherLane(lane)];
  const alone = [...p.open.B, ...p.open.S].find(id => ALONE.includes(id));
  if (alone) return alone + ' runs alone';
  if (ALONE.includes(row.id) && p.open.B.length + p.open.S.length > 0) return 'it runs alone, and these rows are open: ' + [...p.open.B, ...p.open.S].join(', ');
  const taken = shared(row, others.flatMap(id => p.all[id].letters));
  if (taken.length > 0) return `the other lane holds the shared files ${taken.join('')} (${others.join(', ')})`;
  return null;
}

const first = (p, lane, rows) => rows.find(id => !p.done.has(id) && held(p, lane, p.all[id]) === null);

// The rows that the lane can take: its own, or those of the other lane when none of its own is left.
function choices(p, lane) {
  if (p.order[lane].some(id => !p.done.has(id) && !p.parked[id] && !p.open[lane].includes(id))) return p.order[lane];
  const busy = p.open[otherLane(lane)].map(id => p.all[id].block);
  return p.order[otherLane(lane)].filter(id => !busy.includes(p.all[id].block));
}

// If the two lanes want the same shared files, the boxes go first: lane S leaves them to the row that lane B takes next.
function yields(p, id) {
  if (!alive(readLock('B')) || p.open.B.length > 0) return null;
  const wanted = first(p, 'B', p.order.B);
  if (!wanted || wanted === id) return null;
  const same = shared(p.all[id], p.all[wanted].letters);
  return same.length > 0 ? `the boxes go first: ${wanted} takes the shared files ${same.join('')}` : null;
}

function reason(p, lane, id) { return held(p, lane, p.all[id]) ?? (lane === 'S' ? yields(p, id) : null); }

function next(p, lane) {
  const waiting = [];
  for (const id of choices(p, lane)) {
    if (p.done.has(id)) continue;
    const why = reason(p, lane, id);
    if (why === null) return { id, waiting };
    waiting.push(`${id}: ${why}`);
  }
  return { id: null, waiting };
}

function closeRow(lane, session, id) {
  mine(lane, session);
  const open = read(openFile(lane), []);
  if (!open.includes(id)) stop(`The lane ${lane} does not have the row ${id} open.`);
  write(openFile(lane), open.filter(row => row !== id));
}

// A waiting file leaves when the thing that it names arrives.
function arrived(thing) {
  for (const lane of LANES)
    if ((read(waitingFile(lane), {}).for ?? []).includes(thing)) remove(waitingFile(lane));
}

const newSession = () => String(Math.floor(Math.random() * 9e8) + 1e8);

const commands = {
  take([lane, session = newSession()]) { take(laneName(lane), session); console.log(session); },
  due([lane]) {
    if (alive(readLock(laneName(lane)))) { console.log(`No session is necessary: a session holds lane ${lane}.`); return 2; }
    const waiting = read(waitingFile(lane), null);
    if (waiting !== null) {
      if (now - (waiting.looked ?? waiting.time) < WAITING_LOOK_MS) { console.log(`No session is necessary: lane ${lane} waits for ${waiting.for.join(', ')}.`); return 2; }
      write(waitingFile(lane), { ...waiting, looked: now });
    }
    commands.take([lane]);
  },
  mine([name, session]) { mine(lockName(name), session); console.log('yours'); },
  lock([name, session]) {
    if (!OTHER_LOCKS.includes(name)) stop('The lock must be merge, review or plan.');
    take(name, need(session, 'the session number'));
  },
  give([name, session]) { mine(lockName(name), session); remove(lockFile(name)); },
  next([lane]) {
    const p = plan();
    const { id, waiting } = next(p, laneName(lane));
    if (p.open[lane].length > 0) console.error('Rows of this lane that are open: ' + p.open[lane].join(', '));
    if (id === null) {
      console.log(`No free row for lane ${lane}.`);
      for (const line of waiting.slice(0, 10)) console.log('  ' + line);
      return 2;
    }
    const row = p.all[id];
    console.log(`${id} | ${row.name}`);
    console.log(`block ${row.block} | sheet: ${row.sheet} | shared files: ${row.letters.join('') || '-'}`);
    for (const line of waiting.slice(0, 10)) console.log('  before it, ' + line);
  },
  start([lane, session, id]) {
    mine(laneName(lane), session);
    const p = plan();
    if (p.done.has(known(p, id))) stop(`The row ${id} is Done.`);
    if (!choices(p, lane).includes(id)) stop(`The row ${id} belongs to the other lane, and this lane still has rows.`);
    const why = reason(p, lane, id);
    if (why !== null) stop(`The row ${id} cannot start: ${why}`);
    write(openFile(lane), [...p.open[lane], id]);
    remove(waitingFile(lane));
  },
  merged([lane, session, id]) { closeRow(laneName(lane), session, need(id, 'the row')); arrived(id); },
  leave([lane, session, id]) { closeRow(laneName(lane), session, need(id, 'the row')); },
  // One row on one line, in the order of the plan. So the two lanes add their rows at two places of the file.
  done([id]) {
    const p = plan();
    p.done.add(known(p, id));
    writeText(doneFile, '[\n' + [...p.order.B, ...p.order.S].filter(row => p.done.has(row)).map(row => `  "${row}"`).join(',\n') + '\n]\n');
  },
  park([id, ...words]) { const p = plan(); write(parkedFile, { ...p.parked, [known(p, id)]: need(words.join(' '), 'the reason') }); },
  unpark([id]) {
    const p = plan();
    if (!p.parked[id]) stop(`The row ${id} is not parked.`);
    delete p.parked[id];
    write(parkedFile, p.parked);
  },
  wait([lane, session, things, ...words]) {
    mine(laneName(lane), session);
    const open = read(openFile(lane), []);
    if (open.length > 0) stop(`These rows are open: ${open.join(', ')}. Run "merged" or "leave" first, so that no shared file waits for a person.`);
    write(waitingFile(lane), { time: now, for: need(things, 'the rows or the answers').split(','), reason: need(words.join(' '), 'the reason') });
  },
  resume([lane]) { remove(waitingFile(laneName(lane))); },
  visit([id, date, ...words]) {
    const p = plan();
    if (!p.all[known(p, id)].stop) stop(`The row ${id} is not a stop. The stops are ${Object.values(p.all).filter(row => row.stop).map(row => row.id).join(', ')}.`);
    if (!p.done.has(id)) stop(`The stop row ${id} is not Done in this worktree. Take main first.`);
    write(visitsFile, [...read(visitsFile, []), { stop: id, date: need(date, 'the date'), words: need(words.join(' '), 'the words of the owner') }]);
    // An answer of the owner can free each lane.
    for (const lane of LANES) remove(waitingFile(lane));
  },
  status() {
    for (const name of [...LANES, ...OTHER_LOCKS]) {
      const lock = readLock(name);
      console.log(`${name}: ${lock === null ? 'free' : `session ${lock.session}, ${Math.round((now - lock.time) / 60000)} min${alive(lock) ? '' : ', dead'}`}`);
    }
    for (const lane of LANES) {
      console.log(`lane ${lane}, open rows: ${read(openFile(lane), []).join(', ') || 'none'}`);
      const waiting = read(waitingFile(lane), null);
      if (waiting) console.log(`lane ${lane} waits for ${waiting.for.join(', ')}: ${waiting.reason}`);
    }
    console.log('visits: ' + (read(visitsFile, []).map(visit => visit.stop).join(', ') || 'none'));
  },
};

const [command, ...rest] = process.argv.slice(2);
try {
  if (!Object.hasOwn(commands, command ?? '')) stop('Usage: node eng/lane/lane.js ' + Object.keys(commands).join('|'));
  process.exitCode = exclusive(() => commands[command](rest)) ?? 0;
} catch (error) {
  console.error(error.message);
  process.exitCode = 1;
}
