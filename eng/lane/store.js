// The files of the locks for lane.js (ADR-0289, TASK-0640).
// They are in the folder "lanes" of the common git folder, so that each worktree of one clone sees the same files.
// A test sets LANE_DIR (this folder), LANE_DATA (the folder of the rows), LANE_MAIN (the same folder on main), LANE_FOLDER (the
// worktree) and LANE_NOW (the time in milliseconds).
'use strict';
const fs = require('fs');
const path = require('path');
const { execFileSync } = require('child_process');

// The first letter gives the list of the lane: packages-b.js or packages-s.js.
const LANES = ['B', 'S', 'B2', 'S2'];
const DEAD_AFTER_MS = 45 * 60 * 1000;
const MUTEX_WAIT_MS = 10_000;
const MUTEX_DEAD_MS = 30_000;

const root = path.resolve(__dirname, '..', '..');
const git = (...words) => execFileSync('git', words, { cwd: root, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] });
const now = process.env.LANE_NOW ? Number(process.env.LANE_NOW) : Date.now();
const locks = process.env.LANE_DIR || path.resolve(root, git('rev-parse', '--git-common-dir').trim(), 'lanes');
const data = process.env.LANE_DATA || path.join(root, 'docs', 'design', 'lane');

const sleep = ms => Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, ms);

// A program that scans files can hold a file of Windows for a moment, so each step on a file has some attempts.
function attempts(action) {
  for (let i = 0; ; i++) {
    try { return action(); }
    catch (error) {
      if (i >= 20 || !['EPERM', 'EACCES', 'EBUSY'].includes(error.code)) throw error;
      sleep(25);
    }
  }
}

// The value of a JSON text. A text that does not parse is an error: a program that reads it as empty then writes over its content.
function parse(file, text, fallback) {
  let value;
  try { value = JSON.parse(text.replace(/^\uFEFF/, '')); } catch { throw new Error(`${file} does not parse. Correct it by hand. Nothing was written.`); }
  if (value === null || typeof value !== 'object' || Array.isArray(value) !== Array.isArray(fallback ?? {}))
    throw new Error(`${file} does not have its form. Correct it by hand. Nothing was written.`);
  return value;
}

// The value of a JSON file, or the fallback when the file is absent.
function read(file, fallback) {
  let text;
  try { text = attempts(() => fs.readFileSync(file, 'utf8')); }
  catch (error) { if (error.code === 'ENOENT') return fallback; throw error; }
  return parse(file, text, fallback);
}

// The rows that are Done on main. The worktrees share the name origin/main, and a push of main by one of them moves it. So each
// lane reads one list, and a merge that is taken back leaves it.
function doneOnMain() {
  if (process.env.LANE_MAIN) return read(path.join(process.env.LANE_MAIN, 'done.json'), []);
  return parse('done.json of origin/main', git('show', 'origin/main:docs/design/lane/done.json'), []);
}

// Did main change the rows or this tool since this worktree took it? A lane cuts a row, or corrects the rows after a visit. An old
// tool does not know each lane.
function planMoved() {
  if (process.env.LANE_MAIN) return false;
  const rows = ['b', 's'].map(lane => `docs/design/lane/packages-${lane}.js`);
  return git('diff', '--name-only', 'HEAD...origin/main', '--', 'eng/lane', ...rows).trim() !== '';
}

// A write to a second file and then a new name: a reader sees the old text or the new text, never a part. The text is on the disk
// before the new name, so that a loss of power leaves no empty file.
function writeText(file, text) {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  const next = `${file}.${process.pid}.new`;
  const handle = fs.openSync(next, 'w');
  try { fs.writeFileSync(handle, text); fs.fsyncSync(handle); } finally { fs.closeSync(handle); }
  attempts(() => fs.renameSync(next, file));
}
const write = (file, value) => writeText(file, JSON.stringify(value, null, 2) + '\n');
const remove = file => attempts(() => fs.rmSync(file, { force: true }));

// One program at a time reads and changes the locks. A folder is made by one program only, on each system. A program that crashed
// leaves the folder: it is old, or it comes from the future after a change of the clock.
function exclusive(action) {
  const mutex = path.join(locks, 'mutex');
  fs.mkdirSync(locks, { recursive: true });
  const start = Date.now();
  for (;;) {
    try { fs.mkdirSync(mutex); break; }
    catch (error) {
      if (!['EEXIST', 'EPERM', 'EACCES'].includes(error.code)) throw error;
      if (Date.now() - start > MUTEX_WAIT_MS) throw new Error(`Another program holds the locks for more than 10 seconds. Run the command again. The folder is ${mutex}.`);
      try { if (Math.abs(Date.now() - fs.statSync(mutex).mtimeMs) > MUTEX_DEAD_MS) fs.rmSync(mutex, { recursive: true, force: true }); }
      catch { /* the other program gave it back, or it cannot leave now */ }
      sleep(20);
    }
  }
  try { return action(); } finally { attempts(() => fs.rmSync(mutex, { recursive: true, force: true })); }
}

// A lock. A lock file that is not good JSON is a dead lock, so that a lane never stays closed for this reason. A file that another
// program holds is not a dead lock: the command stops, and the session runs it again.
const lockFile = name => path.join(locks, `${LANES.includes(name) ? 'lane' : 'lock'}-${name}.json`);
function readLock(name) {
  try {
    const lock = read(lockFile(name), null);
    return lock !== null && typeof lock.time === 'number' && typeof lock.session === 'string' ? lock : null;
  } catch (error) {
    if (error.code) throw new Error(`Another program holds ${lockFile(name)} (${error.code}). Run the command again.`);
    return null;
  }
}
// The clock of a PC can change, so a time that is too far in the future is dead too.
const alive = lock => lock !== null && Math.abs(now - lock.time) < DEAD_AFTER_MS;

// The reason why a lane waits. A file that is not good does not close the lane: the next session looks, and waits again.
const waitingFile = lane => path.join(locks, `waiting-${lane}.json`);
function readWaiting(lane) { try { return read(waitingFile(lane), null); } catch { return null; } }

// The worktree of each lane. Two sessions in one folder change the same files, and no lock sees it.
const foldersFile = path.join(locks, 'folders.json');
function real(folder) {
  let full = path.resolve(folder);
  try { full = fs.realpathSync.native(full); } catch { /* it does not exist */ }
  return process.platform === 'win32' ? full.toLowerCase() : full;
}
const here = process.env.LANE_FOLDER || root;
// A folder that git does not list any more is no worktree, also when Windows could not delete it.
function isWorktree(folder) {
  if (!fs.existsSync(folder)) return false;
  if (process.env.LANE_FOLDER) return true;
  return git('worktree', 'list', '--porcelain').split(/\r?\n/).some(line => line.startsWith('worktree ') && real(line.slice(9)) === real(folder));
}
// A file that is not good is empty: the next session of each lane writes its folder again.
function readFolders() { try { return read(foldersFile, {}); } catch { return {}; } }
// "moves": the scheduled task names the worktree of its lane, so it brings the lane back from a wrong folder.
function checkFolder(lane, moves = false) {
  const folders = readFolders();
  const other = LANES.find(name => name !== lane && folders[name] && real(folders[name]) === real(here) && isWorktree(folders[name]));
  if (other) throw new Error(`This folder is the worktree of lane ${other}. Go to the worktree of lane ${lane}.`);
  if (!moves && folders[lane] && real(folders[lane]) !== real(here) && isWorktree(folders[lane])) throw new Error(`Lane ${lane} works in ${folders[lane]}. Go there.`);
}
const writeFolder = lane => write(foldersFile, { ...readFolders(), [lane]: here });

module.exports = {
  LANES, now, locks, data, read, write, writeText, remove, exclusive, doneOnMain, planMoved,
  lockFile, readLock, alive, waitingFile, readWaiting, readFolders, checkFolder, writeFolder,
};
