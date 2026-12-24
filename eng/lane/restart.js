// The program that the scheduled task of the PC runs each 30 minutes (ADR-0289, TASK-0640; docs/design/order.md, section 2).
// For each lane it starts one session when no session lives there. The session then starts at step 1 of section 2.
//
//   node eng/lane/restart.js            starts the sessions that are necessary
//   node eng/lane/restart.js --dry-run  prints the decision for each lane as JSON, and starts and writes nothing
//
// The file restart.json in the folder of the locks gives the worktree of each lane and the program. It is not in the
// repository, because it holds paths of one PC:
//   { "off": false, "program": "<path of the program>", "arguments": ["-p"], "B": { "folder": "<worktree>" }, "S": { "folder": "<worktree>" } }
// The prompt of the lane becomes the last argument. "off": true stops each start. The owner can delete the scheduled task at
// any time. This program never puts the PC to sleep and never wakes it.
'use strict';
const os = require('os');
const path = require('path');
const { spawn } = require('child_process');
const { LANES, now, locks, read, write, exclusive, readLock, alive, waitingFile } = require('./store.js');

const HOUR = 60 * 60 * 1000;
const WAITING_LOOK_MS = 24 * HOUR;
const GRACE_MS = 10 * 60 * 1000;
// Windows can give the number of an ended process to another program. After this time the number says nothing.
const PROCESS_LIMIT_MS = 12 * HOUR;

const stateFile = path.join(locks, 'restart-state.json');

const prompt = lane =>
  `You are the session of lane ${lane}. Read CLAUDE.md, then docs/design/order.md, section 2, and start at step 1. `
  + `Take the lane with: node eng/lane/lane.js take ${lane}. If the lane is taken, end the session.`;

function processLives(last) {
  if (!last.process || now - last.time > PROCESS_LIMIT_MS || last.time < Date.now() - os.uptime() * 1000) return false;
  try { process.kill(last.process, 0); return true; } catch (error) { return error.code === 'EPERM'; }
}

// The reason to start no session for the lane, or null.
function refusal(lane, config, last) {
  if (config === null) return 'restart.json is absent';
  if (config.off) return 'restart.json says off';
  if (typeof config.program !== 'string' || !Array.isArray(config.arguments)) return 'restart.json needs "program" and a list "arguments"';
  if (/\.(cmd|bat|ps1)$/i.test(config.program)) return 'restart.json must name a program (.exe), not a script';
  if (!config[lane]?.folder) return 'restart.json names no folder for this lane';
  if (alive(readLock(lane))) return 'a session holds the lane';
  if (processLives(last)) return 'the session that this program started still runs';
  if (now - last.time < GRACE_MS) return 'a session started less than 10 minutes ago';
  if (read(waitingFile(lane), null) !== null && now - last.time < WAITING_LOOK_MS) return 'the lane waits, and a session looked less than 24 hours ago';
  return null;
}

function decide() {
  const config = read(path.join(locks, 'restart.json'), null);
  const state = read(stateFile, {});
  return { config, refusals: Object.fromEntries(LANES.map(lane => [lane, refusal(lane, config, state[lane] ?? { time: 0 })])) };
}

function start(lane, config) {
  const child = spawn(config.program, [...config.arguments, prompt(lane)],
    { cwd: config[lane].folder, detached: true, stdio: 'ignore', windowsHide: true, shell: false });
  // The state is written only when the program started. So a wrong path does not use the one look of 24 hours.
  child.on('spawn', () => {
    exclusive(() => write(stateFile, { ...read(stateFile, {}), [lane]: { time: now, process: child.pid } }));
    child.unref();
  });
  child.on('error', error => { console.error(`lane ${lane}: the program did not start: ${error.message}`); process.exitCode = 1; });
}

try {
  const { config, refusals } = exclusive(decide);
  if (process.argv.includes('--dry-run'))
    console.log(JSON.stringify(Object.fromEntries(LANES.map(lane => [lane, { start: refusals[lane] === null, reason: refusals[lane] ?? 'no live session' }]))));
  else for (const lane of LANES) {
    console.log(`lane ${lane}: ${refusals[lane] === null ? 'start' : 'no start, ' + refusals[lane]}`);
    if (refusals[lane] === null) start(lane, config);
  }
} catch (error) {
  console.error(error.message);
  process.exitCode = 1;
}
