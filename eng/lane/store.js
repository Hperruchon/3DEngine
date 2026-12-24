// The files of the locks, which lane.js and restart.js share (ADR-0289, TASK-0640).
// They are in the folder "lanes" of the common git folder, so that each worktree of one clone sees the same files.
// A test sets LANE_DIR (this folder), LANE_DATA (the folder of the rows) and LANE_NOW (the time in milliseconds).
'use strict';
const fs = require('fs');
const path = require('path');
const { execFileSync } = require('child_process');

const LANES = ['B', 'S'];
const DEAD_AFTER_MS = 45 * 60 * 1000;
const MUTEX_WAIT_MS = 10_000;
const MUTEX_DEAD_MS = 30_000;

const root = path.resolve(__dirname, '..', '..');
const now = process.env.LANE_NOW ? Number(process.env.LANE_NOW) : Date.now();
const locks = process.env.LANE_DIR
  || path.resolve(root, execFileSync('git', ['rev-parse', '--git-common-dir'], { cwd: root, encoding: 'utf8' }).trim(), 'lanes');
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

// The value of a JSON file, or the fallback when the file is absent. A file that does not parse is an error: a program that
// reads it as empty then writes over its content.
function read(file, fallback) {
  let text;
  try { text = attempts(() => fs.readFileSync(file, 'utf8')); }
  catch (error) { if (error.code === 'ENOENT') return fallback; throw error; }
  let value;
  try { value = JSON.parse(text.replace(/^\uFEFF/, '')); } catch { throw new Error(`${file} does not parse. Correct it by hand. Nothing was written.`); }
  if (value === null || typeof value !== 'object' || Array.isArray(value) !== Array.isArray(fallback ?? {}))
    throw new Error(`${file} does not have its form. Correct it by hand. Nothing was written.`);
  return value;
}

// A write to a second file and then a new name: a reader sees the old text or the new text, never a part.
function writeText(file, text) {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  const next = `${file}.${process.pid}.new`;
  fs.writeFileSync(next, text);
  attempts(() => fs.renameSync(next, file));
}
const write = (file, value) => writeText(file, JSON.stringify(value, null, 2) + '\n');
const remove = file => attempts(() => fs.rmSync(file, { force: true }));

// One program at a time reads and changes the locks. A folder is made by one program only, on each system.
function exclusive(action) {
  const mutex = path.join(locks, 'mutex');
  fs.mkdirSync(locks, { recursive: true });
  const start = Date.now();
  for (;;) {
    try { fs.mkdirSync(mutex); break; }
    catch (error) {
      if (!['EEXIST', 'EPERM', 'EACCES'].includes(error.code)) throw error;
      let age = 0;
      try { age = Date.now() - fs.statSync(mutex).mtimeMs; } catch { /* the other program gave it back */ }
      if (age > MUTEX_DEAD_MS) { try { fs.rmdirSync(mutex); } catch { /* another program removed it */ } continue; }
      if (Date.now() - start > MUTEX_WAIT_MS) throw new Error('Another program holds the locks for more than 10 seconds. Run the command again.');
      sleep(20);
    }
  }
  try { return action(); } finally { attempts(() => fs.rmSync(mutex, { recursive: true, force: true })); }
}

// A lock. A lock file that is not good JSON is a dead lock, so that a lane never stays closed for this reason.
const lockFile = name => path.join(locks, `${LANES.includes(name) ? 'lane' : 'lock'}-${name}.json`);
function readLock(name) {
  try {
    const lock = read(lockFile(name), null);
    return lock !== null && typeof lock.time === 'number' && typeof lock.session === 'string' ? lock : null;
  } catch { return null; }
}
const alive = lock => lock !== null && now - lock.time < DEAD_AFTER_MS;

const waitingFile = lane => path.join(locks, `waiting-${lane}.json`);

module.exports = { LANES, now, locks, data, read, write, writeText, remove, exclusive, lockFile, readLock, alive, waitingFile };
