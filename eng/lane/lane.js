// The tool of the lanes (ADR-0289, TASK-0640). Two sessions work at the same time, one for each lane: B and S.
// The rules are in docs/design/order.md, sections 2, 5 and 7. The rows are in docs/design/lane/. store.js holds the files.
//
//   take   <lane> [session]                 takes the lane and prints the session number
//   due    <lane>                           the scheduled task: takes the lane and prints the session number if a session is
//                                           necessary. Exit 2: the lane is alive, or it waits and a session looked today.
//                                           Exit 1: an error, and the lane is not yours
//   mine   <lock> <session>                 exit 0 and a new time if the lock is yours, else exit 1
//   lock   <merge|review|plan> <session>    takes one of the three other locks
//   give   <lock> <session>                 gives a lock back
//   next   <lane>                           prints the next free row. Exit 2: no row is free
//   start  <lane> <session> <row> [letters] opens the row, and holds its shared files. A repair (P0.nnn, not in the plan)
//                                           gives the letters of its shared files itself
//   merged <lane> <session> <row>           the row is on main, and done.json holds it: gives its shared files back
//   leave  <lane> <session> <row>           the branch is left or the row is parked: gives its shared files back
//   done   <row>                            adds the row to done.json, in the branch of the row
//   park   <row> <reason>                   next does not give this row until "unpark"
//   unpark <row>
//   wait   <lane> <session> <what> <reason> no row is free. <what>: the rows or answers, with a comma between them
//   resume <lane>                           the lane does not wait any more
//   visit  <stop row> <date> <words>        the owner answered at this stop
//   status
'use strict';
const fs = require('fs');
const path = require('path');
const { LANES, now, locks, data, folder, read, write, writeText, remove, exclusive, lockFile, readLock, alive, waitingFile, readWaiting } = require('./store.js');

const OTHER_LOCKS = ['merge', 'review', 'plan'];
// A row that changes names in each file: no other row is open at the same time, and no other row starts when its needs are Done
// (docs/design/order.md, section 8.1: the names change before new files come).
const ALONE = ['P0.286'];
// A lane that waits gets one session in this time. It looks for an answer of the owner, a due date or a red run.
const WAITING_LOOK_MS = 24 * 60 * 60 * 1000;

const doneFile = path.join(data, 'done.json');
const parkedFile = path.join(data, 'parked-rows.json');
const visitsFile = path.join(locks, 'visits.json');
// The rows on main. done.json of a worktree does not hold them before the worktree takes main.
const mergedFile = path.join(locks, 'merged.json');
// The worktree of each lane.
const foldersFile = path.join(locks, 'folders.json');
// The open rows of a lane, each with its letters and its block: the other worktree can have an older plan without this row.
const openFile = lane => path.join(locks, `open-${lane}.json`);
const openRows = lane => read(openFile(lane), []);
const names = rows => rows.map(row => row.id).join(', ');

function stop(message) { throw new Error(message); }
function need(value, text) { return value === undefined || value === '' ? stop('Missing argument: ' + text) : value; }
function laneName(value) { return LANES.includes(value) ? value : stop('The lane must be B or S.'); }
function lockName(value) { return [...LANES, ...OTHER_LOCKS].includes(value) ? value : stop('The lock must be B, S, merge, review or plan.'); }
const otherLane = lane => (lane === 'B' ? 'S' : 'B');

// One lane works in one worktree. Two sessions in one folder change the same files, and no lock sees it.
function place(name) {
  if (!LANES.includes(name)) return;
  const same = (a, b) => (process.platform === 'win32' ? a.toLowerCase() === b.toLowerCase() : a === b);
  const folders = read(foldersFile, {});
  const other = otherLane(name);
  if (folders[other] && same(folders[other], folder)) stop(`This folder is the worktree of lane ${other}. Go to the worktree of lane ${name}.`);
  if (folders[name] && same(folders[name], folder)) return;
  if (folders[name] && fs.existsSync(folders[name])) stop(`Lane ${name} works in ${folders[name]}. Go there. If the lane must move, correct ${foldersFile}.`);
  write(foldersFile, { ...folders, [name]: folder });
}

function mine(name, session) {
  place(name);
  const lock = readLock(name);
  if (lock === null || lock.session !== need(session, 'the session number'))
    stop(`The lock ${name} is not yours. Stop at once, change nothing, end the session.`);
  write(lockFile(name), { ...lock, time: now });
}

function take(name, session) {
  place(name);
  const lock = readLock(name);
  if (alive(lock) && lock.session !== session)
    stop(`The lock ${name} belongs to session ${lock.session}. It is alive. If "due" or "take" gave you this number, the lock is yours: continue.`);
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
    merged: new Set(read(mergedFile, [])),
    parked: read(parkedFile, {}),
    visited: new Set(read(visitsFile, []).map(visit => visit.stop)),
    open: { B: openRows('B'), S: openRows('S') },
  };
}
const known = (p, id) => (p.all[need(id, 'the row')] ? id : stop('Unknown row: ' + id));
const has = (rows, id) => rows.some(row => row.id === id);
// A repair has no line in the plan (docs/design/order.md, section 4).
const REPAIR = /^P0\.\d+$/;
const finished = (p, id) => p.done.has(id) || p.merged.has(id);

// The letter R stands for the rules. The two lanes change them in turn, so it holds nothing, as in check.js.
const shared = (row, letters) => row.letters.filter(letter => letter !== 'R' && letters.includes(letter));

// The reason why the needs of a row are not there, or null. A row is Done in its own branch before its merge, so an open row is
// no need that is Done.
function lacks(p, row) {
  const missing = row.needs.filter(id => !finished(p, id) || has(p.open.B, id) || has(p.open.S, id));
  if (missing.length > 0) return 'it needs ' + missing.join(', ');
  const absent = row.needs.filter(id => !p.done.has(id));
  if (absent.length > 0) return `it needs ${absent.join(', ')}, which is on main and not in this worktree. Take main first`;
  const unseen = row.needs.filter(id => p.all[id].stop && !p.visited.has(id));
  return unseen.length > 0 ? 'it waits for the visit of the owner at ' + unseen.join(', ') : null;
}

// The reason why this lane cannot start the row now, or null.
function held(p, lane, row) {
  if (has(p.open[lane], row.id)) return 'this lane has it open';
  if (has(p.open[otherLane(lane)], row.id)) return 'the other lane has it open';
  if (p.parked[row.id]) return 'it is parked: ' + p.parked[row.id];
  const why = lacks(p, row);
  if (why !== null) return why;
  const others = p.open[otherLane(lane)], every = [...p.open.B, ...p.open.S];
  const alone = every.find(open => ALONE.includes(open.id));
  if (alone) return alone.id + ' runs alone';
  if (ALONE.includes(row.id)) return every.length > 0 ? 'it runs alone, and these rows are open: ' + names(every) : null;
  // A repair of main does not wait for it.
  const coming = row.repair ? undefined : ALONE.find(id => p.all[id] && !finished(p, id) && !p.parked[id] && lacks(p, p.all[id]) === null);
  if (coming) return coming + ' is next, and it runs alone';
  const taken = shared(row, others.flatMap(open => open.letters));
  if (taken.length > 0) return `the other lane holds the shared files ${taken.join('')} (${names(others)})`;
  return null;
}

const first = (p, lane, rows) => rows.find(id => !finished(p, id) && held(p, lane, p.all[id]) === null);

// The rows that the lane can take: its own, or those of the other lane when none of its own is left.
function choices(p, lane) {
  if (p.order[lane].some(id => !finished(p, id) && !p.parked[id] && !has(p.open[lane], id))) return p.order[lane];
  const busy = p.open[otherLane(lane)].map(open => open.block);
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

function repair(p, lane, id, letters) {
  if (!REPAIR.test(id)) stop('Unknown row: ' + id);
  if (!/^[A-Z]*$/.test(letters)) stop('The letters of the shared files are capital letters, for example DU.');
  const row = { id, needs: [], letters: [...letters], block: 'repair', repair: true };
  return { row, why: held(p, lane, row) };
}

function next(p, lane) {
  const waiting = [];
  for (const id of choices(p, lane)) {
    if (finished(p, id)) continue;
    const why = reason(p, lane, id);
    if (why === null) return { id, waiting };
    waiting.push(`${id}: ${why}`);
  }
  return { id: null, waiting };
}

function openRow(lane, session, id) {
  mine(laneName(lane), session);
  return has(openRows(lane), need(id, 'the row')) ? id : stop(`The lane ${lane} does not have the row ${id} open.`);
}

// The row gives its shared files back. A lane that waits for this row looks again.
function closeRow(lane, id) {
  write(openFile(lane), openRows(lane).filter(row => row.id !== id));
  arrived(id);
}

// A waiting file leaves when the thing that it names arrives.
function arrived(thing) {
  for (const lane of LANES)
    if (readWaiting(lane)?.for.includes(thing)) remove(waitingFile(lane));
}

const newSession = () => String(Math.floor(Math.random() * 9e8) + 1e8);

const commands = {
  take([lane, session = newSession()]) { take(laneName(lane), session); console.log(session); },
  due([lane]) {
    if (alive(readLock(laneName(lane)))) { console.log(`No session is necessary: a session holds lane ${lane}.`); return 2; }
    const waiting = readWaiting(lane);
    if (waiting !== null && now - waiting.time < WAITING_LOOK_MS) { console.log(`No session is necessary: lane ${lane} waits for ${waiting.for.join(', ')}.`); return 2; }
    commands.take([lane]);
    // This session looks. If it finds nothing, it runs "wait" again. If it stops, the next session looks in its place.
    remove(waitingFile(lane));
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
    if (p.open[lane].length > 0) console.error('Rows of this lane that are open: ' + names(p.open[lane]));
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
  start([lane, session, id, letters]) {
    mine(laneName(lane), session);
    const p = plan();
    if (finished(p, need(id, 'the row'))) stop(`The row ${id} is Done.`);
    if (p.all[id] && letters !== undefined) stop(`The plan gives the shared files of the row ${id}. Give no letters.`);
    if (p.all[id] && !choices(p, lane).includes(id)) stop(`The row ${id} belongs to the other lane, and this lane still has rows.`);
    const { row, why } = p.all[id] ? { row: p.all[id], why: reason(p, lane, id) } : repair(p, lane, id, letters ?? '');
    if (why !== null) stop(`The row ${id} cannot start: ${why}`);
    write(openFile(lane), [...p.open[lane], { id, letters: row.letters, block: row.block }]);
    remove(waitingFile(lane));
  },
  merged([lane, session, id]) {
    openRow(lane, session, id);
    const p = plan();
    if (p.all[id] && !p.done.has(id)) stop(`done.json of this worktree does not hold the row ${id}. Run "done ${id}" in its branch before the merge.`);
    write(mergedFile, [...p.merged, id]);
    closeRow(lane, id);
  },
  leave([lane, session, id]) { closeRow(lane, openRow(lane, session, id)); },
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
    const open = openRows(lane);
    if (open.length > 0) stop(`These rows are open: ${names(open)}. Run "merged" or "leave" first, so that no shared file waits for a person.`);
    const list = need(things, 'the rows or the answers').split(',').map(thing => thing.trim()).filter(thing => thing !== '');
    const here = list.filter(thing => read(mergedFile, []).includes(thing));
    if (here.length > 0) stop(`These rows are on main: ${here.join(', ')}. Take main, and run "next" again.`);
    write(waitingFile(lane), { time: now, for: list.length > 0 ? list : need('', 'the rows or the answers'), reason: need(words.join(' '), 'the reason') });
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
      console.log(`lane ${lane}, open rows: ${names(openRows(lane)) || 'none'}`);
      const waiting = readWaiting(lane);
      if (waiting) console.log(`lane ${lane} waits for ${waiting.for.join(', ')}: ${waiting.reason}`);
    }
    for (const [lane, place] of Object.entries(read(foldersFile, {}))) console.log(`lane ${lane} works in ${place}`);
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
