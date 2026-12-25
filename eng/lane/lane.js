// The tool of the lanes (ADR-0289, TASK-0640). Four sessions work at the same time, one for each lane: B and B2 for the boxes, S and
// S2 for the calculation. The two lanes of one list take its rows in its order, each one the next free row.
// The rules are in docs/design/order.md, sections 2, 5 and 7. The rows are in docs/design/lane/. store.js holds the files.
//
//   take   <lane> [session]                 takes the lane and prints the session number
//   due    <lane>                           the scheduled task: takes the lane and prints the session number if a session is
//                                           necessary. Exit 2: no session is necessary now. Exit 1: an error, the lane is not yours
//   mine   <lock> <session>                 exit 0 if the lock is yours, else exit 1. Each lock of the session gets a new time,
//                                           and the command prints their names
//   lock   <merge|review|plan> <session>    takes one of the three other locks. The session must hold a lane
//   give   <lock> <session>                 gives a lock back
//   next   <lane> [except <row,row>]        prints the next free row. Exit 2: no row is free. "except": the session cannot take
//                                           these rows now
//   start  <lane> <session> <row>           opens the row, and holds its shared files
//   start  <lane> <session> <P0.nnn> [letters] [main]
//                                           opens a repair, which is not in the plan. "main": main is red, so it waits for no row.
//                                           A repair has no "done" and no "park"
//   done   <row>                            adds the row to done.json, in the branch of the row, before the merge
//   merged <lane> <session> <row>           the row is on main: gives its shared files back
//   leave  <lane> <session> <row> <branch>  the row stops here: gives its shared files back. Another lane does not take it, and
//                                           "next" prints the branch. "none": no work is left in a branch
//   park   <row> <reason>                   next does not give this row until "unpark"
//   unpark <row>
//   wait   <lane> <session> [except <row,row>] <reason>
//                                           no row is free, or the session cannot take the free ones
//   resume <lane>                           the owner answered: the lane does not wait any more
//   visit  <stop row> <date> <words>        the owner answered at this stop
//   status
'use strict';
const path = require('path');
const {
  LANES, now, locks, data, read, write, writeText, remove, exclusive, doneOnMain, planMoved,
  lockFile, readLock, alive, waitingFile, readWaiting, readFolders, checkFolder, writeFolder,
} = require('./store.js');

const OTHER_LOCKS = ['merge', 'review', 'plan'];
// A row that changes names in each file: no other row is open at the same time, and no other row starts when its needs are Done
// (docs/design/order.md, section 8.1: the names change before new files come).
const ALONE = ['P0.286'];
// A repair or a review has no line in the plan (docs/design/order.md, section 4).
const REPAIR = /^P0\.\d+$/;
// The answers of a far block can be old before its code starts. So a lane writes the answers only of the first blocks of a list that
// still have work (the owner, 2026-12-25; docs/design/order.md, section 2, "Fast").
const ANSWERS = /^[BS]\d+\.0$/;
const NEAR_BLOCKS = 4;
// The answers of a far block that the owner freed by name on 2026-12-25, each with its end (docs/design/order.md, section 2, "Fast").
// They fill an empty place: each other free row of the list goes first. Only the owner adds a name.
const FILLERS_END = Date.parse('2026-12-27T09:00:00Z');
const FREED_ANSWERS = {
  'B7.0': Infinity, 'B9.0': FILLERS_END, 'B10.0': FILLERS_END, 'B17.0': FILLERS_END, 'S8.0': FILLERS_END, 'S9.0': FILLERS_END, 'S10.0': FILLERS_END,
};
const freed = id => now < (FREED_ANSWERS[id] ?? 0);
// A lane that waits gets one session in this time. It looks for an answer of the owner, a due date or a red run.
const WAITING_LOOK_MS = 24 * 60 * 60 * 1000;
// A session that did not give its lane back can still live, for example after a sleep of the PC. It has this time to say so. When
// the last look is older than the second time, the PC slept again, and the session gets its time again.
const SECOND_LOOK_MS = 20 * 60 * 1000;
const OLD_LOOK_MS = 90 * 60 * 1000;

const doneFile = path.join(data, 'done.json');
// The rows that wait for the owner are in the repository. The rows that failed two times are in the folder of the locks, so that
// each lane sees them at once. There, null is a row of the repository that does not wait any more.
const ownerParkedFile = path.join(data, 'parked-rows.json');
const parkedFile = path.join(locks, 'parked.json');
const visitsFile = path.join(locks, 'visits.json');
// The rows whose work waits in a branch: the lane and the name of the branch.
const leftFile = path.join(locks, 'left.json');
// The open rows of a lane, each with its letters and its block: another worktree can have an older plan without this row.
const openFile = lane => path.join(locks, `open-${lane}.json`);
const openRows = lane => read(openFile(lane), []);

function stop(message) { throw new Error(message); }
function need(value, text) { return value === undefined || value === '' ? stop('Missing argument: ' + text) : value; }
function laneName(value) { return LANES.includes(value) ? value : stop(`The lane must be ${LANES.join(', ')}. For merge, review or plan: lock <name> <session>.`); }
function otherLock(value) { return OTHER_LOCKS.includes(value) ? value : stop('The lock must be merge, review or plan.'); }
const listOf = lane => lane[0];
const otherList = lane => (listOf(lane) === 'B' ? 'S' : 'B');
const otherLanes = lane => LANES.filter(each => each !== lane);
const names = rows => rows.map(row => row.id).join(', ');
const has = (rows, id) => rows.some(row => row.id === id);

const holds = (name, session) => readLock(name)?.session === need(session, 'the session number');

function mine(name, session) {
  const lane = LANES.includes(name) ? name : LANES.find(each => holds(each, session));
  if (lane) checkFolder(lane);
  if (!lane || !holds(lane, session)) stop('Your lane is not yours any more. Stop at once, change nothing, end the session.');
  if (!holds(name, session)) stop(`The lock ${otherLock(name)} is not yours. Do not merge and do not push main. Take it again: lock ${name} ${session}. Then start again at the first step that needs it.`);
  const held = [...LANES, ...OTHER_LOCKS].filter(each => holds(each, session));
  for (const each of held) write(lockFile(each), { session, time: now });
  return held;
}

function take(name, session, moves) {
  if (LANES.includes(name)) checkFolder(name, moves);
  const lock = readLock(name);
  if (alive(lock) && lock.session !== session)
    stop(`The lock ${name} belongs to session ${lock.session}. It is alive. If "due" or "take" gave you this number, the lock is yours: continue.`);
  write(lockFile(name), { session, time: now });
  if (LANES.includes(name)) writeFolder(name);
}

// The rows, their order in each list, and what is true about them now.
function plan() {
  const all = {}, order = { B: [], S: [] };
  for (const [list, file] of [['B', 'packages-b.js'], ['S', 'packages-s.js']])
    for (const block of require(path.join(data, file)))
      for (const [id, name, , needs, letters] of block.rows) {
        // The owner tries the app at a stop row. check.js finds these rows in the same way.
        all[id] = { id, name, needs, letters: [...letters], block: block.id, sheet: block.sheet, stop: /^(BOXES|MACHINES) STOP \d/.test(name) };
        order[list].push(id);
      }
  return {
    all, order,
    done: new Set(doneOnMain()),
    parked: { ...read(ownerParkedFile, {}), ...read(parkedFile, {}) },
    left: read(leftFile, {}),
    visited: new Set(read(visitsFile, []).map(visit => visit.stop)),
    open: Object.fromEntries(LANES.map(lane => [lane, openRows(lane)])),
  };
}
const known = (p, id) => (p.all[need(id, 'the row')] ? id : stop('Unknown row: ' + id));

// The letter R stands for the rules. The lanes change them in turn, so it holds nothing, as in check.js.
const shared = (row, letters) => row.letters.filter(letter => letter !== 'R' && letters.includes(letter));

// The reason why the needs of a row are not there, or null. A row that is Done in its branch only is not on main.
function lacks(p, row) {
  const missing = row.needs.filter(id => !p.done.has(id));
  if (missing.length > 0) return 'it needs ' + missing.join(', ');
  const unseen = row.needs.filter(id => p.all[id].stop && !p.visited.has(id));
  return unseen.length > 0 ? 'it waits for the visit of the owner at ' + unseen.join(', ') : null;
}

// A row that waits for a parked row or for a visit of the owner, also through another row, is no work that can come.
function waits(p, id, seen = new Map()) {
  if (!seen.has(id)) {
    seen.set(id, false);
    seen.set(id, Boolean(p.parked[id]) || p.all[id].needs.some(need => (p.all[need].stop && !p.visited.has(need)) || (!p.done.has(need) && waits(p, need, seen))));
  }
  return seen.get(id);
}

// The reason why it is too early for the answers of a block, or null. Answers that a row of another block needs are never too early.
function tooFar(p, id) {
  if (!ANSWERS.test(id) || Object.values(p.all).some(row => row.needs.includes(id) && row.block !== p.all[id].block)) return null;
  const work = p.order[listOf(id)].filter(each => !REPAIR.test(each) && !ANSWERS.test(each) && !p.done.has(each) && !waits(p, each));
  const near = [...new Set(work.map(each => p.all[each].block))].slice(0, NEAR_BLOCKS);
  return near.includes(p.all[id].block) ? null : `its block is too far: only the answers of ${near.join(', ')} are written now`;
}

// The reason why this lane cannot start the row now, or null.
function held(p, lane, row) {
  if (has(p.open[lane], row.id)) return 'this lane has it open';
  const holder = otherLanes(lane).find(other => has(p.open[other], row.id));
  if (holder) return `lane ${holder} has it open`;
  const every = LANES.flatMap(each => p.open[each]);
  if (row.main) {
    // No row merges before the repair is on main, so the repair does not wait for a row. Each open row takes main before its merge.
    const other = LANES.filter(each => each === lane || alive(readLock(each))).flatMap(each => p.open[each]).find(open => open.main);
    return other ? `${other.id} repairs main already. Continue your own row, and do not merge before this repair is on main` : null;
  }
  const left = p.left[row.id];
  if (left && left.lane !== lane) return `lane ${left.lane} left it in the branch ${left.branch}`;
  if (p.parked[row.id]) return 'it is parked: ' + p.parked[row.id];
  const why = lacks(p, row) ?? (left || freed(row.id) ? null : tooFar(p, row.id));
  if (why !== null) return why;
  const alone = every.find(open => ALONE.includes(open.id));
  if (alone) return alone.id + ' runs alone';
  if (ALONE.includes(row.id)) return every.length > 0 ? 'it runs alone, and these rows are open: ' + names(every) : null;
  const coming = row.repair ? undefined : ALONE.find(id => p.all[id] && !p.done.has(id) && !p.parked[id] && lacks(p, p.all[id]) === null);
  if (coming) return coming + ' is next, and it runs alone';
  const holders = otherLanes(lane).filter(other => shared(row, p.open[other].flatMap(open => open.letters)).length > 0);
  return holders.map(other => `lane ${other} holds the shared files ${shared(row, p.open[other].flatMap(open => open.letters)).join('')} (${names(p.open[other])})`).join(', ') || null;
}

// The rows that the lane can take: those of its list, or those of the other list when none of its own is left. Two rows of one block
// often change the same files, so a row of a block that no other lane has open goes first.
function choices(p, lane) {
  const left = rows => rows.filter(id => !p.done.has(id));
  const busy = otherLanes(lane).flatMap(other => p.open[other]).map(open => open.block);
  const apart = id => !busy.includes(p.all[id].block);
  const own = left(p.order[listOf(lane)]);
  const canCome = id => !p.parked[id] && !LANES.some(each => has(p.open[each], id)) && (p.left[id] ?? { lane }).lane === lane;
  const filler = id => freed(id) && tooFar(p, id) !== null;
  const fillersLast = rows => [...rows.filter(id => !filler(id)), ...rows.filter(filler)];
  if (own.some(canCome)) return fillersLast([...own.filter(apart), ...own.filter(id => !apart(id))]);
  return fillersLast(left(p.order[otherList(lane)]).filter(apart));
}

// If a lane of each list wants the same shared files, the boxes go first: the lane of the calculation leaves them to the row that
// each lane of the boxes with no open row takes next. These lanes take their rows one after the other, so they want different files.
function yields(p, id) {
  const wanted = [];
  for (const lane of LANES)
    if (listOf(lane) === 'B' && alive(readLock(lane)) && p.open[lane].length === 0) {
      const row = choices(p, lane).find(each => held(p, lane, p.all[each]) === null && !wanted.some(other => other === each || shared(p.all[each], p.all[other].letters).length > 0));
      if (row && p.order.B.includes(row)) wanted.push(row);
    }
  const first = wanted.includes(id) ? undefined : wanted.find(row => shared(p.all[id], p.all[row].letters).length > 0);
  return first ? `the boxes go first: ${first} takes the shared files ${shared(p.all[id], p.all[first].letters).join('')}` : null;
}

function reason(p, lane, id) { return held(p, lane, p.all[id]) ?? (listOf(lane) === 'S' ? yields(p, id) : null); }

// The next free row of the lane, and the reason of each row before it. The session cannot take the rows of "except": they need the
// phone, a runner or a sheet that is not there.
function next(p, lane, except = []) {
  const before = [];
  for (const id of choices(p, lane)) {
    const why = reason(p, lane, id) ?? (except.includes(id) ? 'you cannot take it now' : null);
    if (why === null) return { id, before };
    before.push(`${id}: ${why}`);
  }
  return { id: null, before };
}

function needPresentRows() { if (planMoved()) stop('Take main first, or start a new branch from origin/main: the rows or the tool changed on main.'); }

// The worktree must hold the work that the row needs. done.json of the worktree says it.
function takeMainFirst(p, id) {
  const local = read(doneFile, []);
  const absent = p.all[id].needs.filter(row => !local.includes(row));
  if (absent.length > 0) stop(`Take main first, or start a new branch from origin/main: the row ${id} needs ${absent.join(', ')}, which is on main and not in this worktree.`);
}

function openRow(lane, session, id) {
  mine(laneName(lane), session);
  return has(openRows(lane), need(id, 'the row')) ? id : stop(`The lane ${lane} does not have the row ${id} open.`);
}
const closeRow = (lane, id) => write(openFile(lane), openRows(lane).filter(row => row.id !== id));

// "except B1.1,B1.2" at the start of the words. The words after it stay.
function exceptRows(p, words) {
  if (words[0] !== 'except') return [];
  return need(words.splice(0, 2)[1], 'the rows after "except"').split(',').map(id => known(p, id));
}

// Is a row free for a lane that waits? When the plan cannot be read, a session must look.
function hasFreeRow(lane, except) { try { return planMoved() || next(plan(), lane, except).id !== null; } catch { return true; } }

const newSession = () => String(Math.floor(Math.random() * 9e8) + 1e8);

const commands = {
  take([lane, session = newSession()]) { take(laneName(lane), session); console.log(session); },
  due([lane]) {
    const lock = readLock(laneName(lane));
    if (alive(lock)) { console.log(`No session is necessary: a session holds lane ${lane}.`); return 2; }
    const age = Math.abs(now - (lock?.seen ?? 0));
    if (lock !== null && !(age >= SECOND_LOOK_MS && age < OLD_LOOK_MS)) {
      if (!(age < SECOND_LOOK_MS)) write(lockFile(lane), { ...lock, seen: now });
      console.log(`No session is necessary now: session ${lock.session} did not give lane ${lane} back. The next look takes the lane if this session gives no sign.`);
      return 2;
    }
    const waiting = readWaiting(lane);
    if (waiting !== null && Math.abs(now - waiting.time) < WAITING_LOOK_MS && !hasFreeRow(lane, waiting.except)) {
      console.log(`No session is necessary: lane ${lane} waits. ${waiting.reason}`);
      return 2;
    }
    const session = newSession();
    take(lane, session, true);
    console.log(session);
    // This session looks. If it finds nothing, it runs "wait" again. If it stops, the next session looks in its place.
    remove(waitingFile(lane));
  },
  mine([name, session]) { console.log('yours: ' + mine(need(name, 'the lock'), session).join(', ')); },
  lock([name, session]) {
    if (!LANES.some(lane => holds(lane, session))) stop('Take a lane first: this session holds no lane.');
    take(otherLock(name), session);
  },
  give([name, session]) {
    if (holds(LANES.includes(name) ? name : otherLock(name), session)) remove(lockFile(name));
    else if (LANES.includes(name)) stop(`The lane ${name} is not yours. Stop at once, change nothing, end the session.`);
    else console.log(`You do not hold the lock ${name}. Go on.`);
  },
  next([lane, ...words]) {
    needPresentRows();
    const p = plan();
    const { id, before } = next(p, laneName(lane), exceptRows(p, words));
    if (p.open[lane].length > 0) console.error('Rows of this lane that are open: ' + names(p.open[lane]));
    if (id === null) {
      console.log(`No free row for lane ${lane}.`);
      for (const line of before) console.log('  ' + line);
      return 2;
    }
    takeMainFirst(p, id);
    const row = p.all[id];
    console.log(`${id} | ${row.name}`);
    console.log(`block ${row.block} | sheet: ${row.sheet} | shared files: ${row.letters.join('') || '-'}`);
    if (p.left[id]) console.log(`  its work waits in the branch ${p.left[id].branch}: continue it`);
    for (const line of before.slice(0, 10)) console.log('  before it, ' + line);
  },
  start([lane, session, id, letters = '', main]) {
    mine(laneName(lane), session);
    const p = plan();
    let row = p.all[need(id, 'the row')], why;
    if (row) {
      needPresentRows();
      if (letters !== '') stop(`The plan gives the shared files of the row ${id}. Give no letters.`);
      if (p.done.has(id)) stop(`The row ${id} is Done.`);
      if (!choices(p, lane).includes(id)) stop(`The row ${id} belongs to the other list, and the list of this lane still has rows.`);
      why = reason(p, lane, id);
    } else {
      if (!REPAIR.test(id)) stop('Unknown row: ' + id);
      if (letters === 'main' && main === undefined) [letters, main] = ['', 'main'];
      if (!/^[A-Z]*$/.test(letters) || (main !== undefined && main !== 'main')) stop('A repair takes the letters of its shared files in capital letters, then "main" if main is red. For example: P0.292 DU main');
      row = { id, needs: [], letters: [...letters], block: 'repair', repair: true, main: main === 'main' };
      why = held(p, lane, row);
    }
    if (why !== null) stop(`The row ${id} cannot start: ${why}`);
    if (p.all[id]) takeMainFirst(p, id);
    write(openFile(lane), [...p.open[lane], { id, letters: row.letters, block: row.block, main: row.main }]);
    remove(waitingFile(lane));
  },
  merged([lane, session, id]) {
    openRow(lane, session, id);
    const p = plan();
    if (p.all[id] && !p.done.has(id)) stop(`done.json of origin/main does not hold the row ${id}. Run "done ${id}" in its branch before the merge, then push main.`);
    closeRow(lane, id);
    if (p.left[id]) write(leftFile, { ...p.left, [id]: undefined });
  },
  leave([lane, session, id, branch]) {
    openRow(lane, session, id);
    need(branch, 'the branch that holds the work, or "none"');
    closeRow(lane, id);
    write(leftFile, { ...read(leftFile, {}), [id]: branch === 'none' ? undefined : { lane, branch } });
  },
  // One row on one line, in the order of the plan. So two lanes add their rows at two places of the file.
  done([id]) {
    const p = plan(), local = new Set([...read(doneFile, []), known(p, id)]);
    writeText(doneFile, '[\n' + [...p.order.B, ...p.order.S].filter(row => local.has(row)).map(row => `  "${row}"`).join(',\n') + '\n]\n');
  },
  park([id, ...words]) { write(parkedFile, { ...read(parkedFile, {}), [known(plan(), id)]: need(words.join(' '), 'the reason') }); },
  unpark([id]) {
    if (!plan().parked[need(id, 'the row')]) stop(`The row ${id} is not parked.`);
    write(parkedFile, { ...read(parkedFile, {}), [id]: null });
  },
  wait([lane, session, ...words]) {
    mine(laneName(lane), session);
    needPresentRows();
    const p = plan();
    if (p.open[lane].length > 0) stop(`These rows are open: ${names(p.open[lane])}. Run "merged" or "leave" first, so that no shared file waits for a person.`);
    const except = exceptRows(p, words);
    const { id } = next(p, lane, except);
    if (id !== null) stop(`The row ${id} is free. Start it. If you cannot take it now, look for the row after it: next ${lane} except ${[...except, id].join(',')}. When no other row is free, run: wait ${lane} ${session} except ${[...except, id].join(',')} <reason>`);
    write(waitingFile(lane), { time: now, reason: need(words.join(' '), 'the reason'), except });
  },
  resume([lane]) { remove(waitingFile(laneName(lane))); },
  visit([id, date, ...words]) {
    const p = plan();
    if (!p.all[known(p, id)].stop) stop(`The row ${id} is not a stop. The stops are ${Object.values(p.all).filter(row => row.stop).map(row => row.id).join(', ')}.`);
    if (!p.done.has(id)) stop(`The stop row ${id} is not on main.`);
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
      if (waiting) console.log(`lane ${lane} waits: ${waiting.reason}`);
    }
    for (const [lane, folder] of Object.entries(readFolders())) console.log(`lane ${lane} works in ${folder}`);
    for (const [id, why] of Object.entries(read(parkedFile, {}))) if (why) console.log(`parked: ${id}, ${why}`);
    for (const [id, { lane, branch }] of Object.entries(read(leftFile, {}))) console.log(`left by lane ${lane}: ${id}, in the branch ${branch}`);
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
