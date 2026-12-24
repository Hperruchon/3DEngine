'use strict';
// What is on this PC of the three programs that check our numbers (ADR-0600; docs/design/sheets/faits-a-confirmer.md, section 1).
//
//   node eng/judges/check.js            each judge of judges.json
//   node eng/judges/check.js mujoco     this one only
//
// It uses no network and changes no file. One line for each judge: "present", "absent", "wrong checksum" or "wrong version".
// "absent" means that the judge did not run. It never means that our number is right. Exit code 0: each named judge is present.
// 1: one is not. 2: a wrong argument. The setting ENGINE_JUDGE_TOOLS names the folder of the judges, outside each repository.
const { spawnSync } = require('child_process');
const { createHash } = require('crypto');
const fs = require('fs');
const os = require('os');
const path = require('path');

const PINS = path.join(__dirname, 'judges.json');
const readPins = file => JSON.parse(fs.readFileSync(file, 'utf8'));

// The downloaded file stays on the disk: a later look compares it with its pin again.
const places = (judge, tools) => ({ file: path.join(tools, 'downloads', judge.file), folder: path.join(tools, judge.folder) });

function sha256(file) {
  const hash = createHash('sha256'), piece = Buffer.alloc(1 << 20), open = fs.openSync(file, 'r');
  try {
    for (let read; (read = fs.readSync(open, piece, 0, piece.length, null)) > 0;) hash.update(piece.subarray(0, read));
  } finally { fs.closeSync(open); }
  return hash.digest('hex');
}

// A script of Windows PowerShell with one file. The path goes in a variable, so a space or an accent in it changes nothing.
function powershell(script, file) {
  const run = spawnSync(path.join(process.env.SystemRoot, 'System32', 'WindowsPowerShell', 'v1.0', 'powershell.exe'),
    ['-NoProfile', '-NonInteractive', '-Command', `$ErrorActionPreference = 'Stop'; ${script}`], { cwd: os.tmpdir(), env: { ...process.env, JUDGE_FILE: file }, encoding: 'utf8' });
  if (run.status !== 0) throw new Error(`Windows PowerShell gave ${run.status}: ${run.error?.message ?? run.stderr.trim()}`);
  return run.stdout.trim();
}

// The version that the program itself gives. We know no program of MuJoCo that prints it and opens no window, so PowerShell calls the
// function of its library.
const version = {
  library: (asks, folder) => powershell(`
    Add-Type -Namespace Judge -Name Library -MemberDefinition '
      [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] public static extern IntPtr LoadLibraryEx(string file, IntPtr none, uint how);
      [DllImport("kernel32", CharSet = CharSet.Ansi)] public static extern IntPtr GetProcAddress(IntPtr library, string name);
      [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate IntPtr Text();'
    $library = [Judge.Library]::LoadLibraryEx($env:JUDGE_FILE, [IntPtr]::Zero, 8)
    if ($library -eq [IntPtr]::Zero) { throw "the library does not load" }
    $function = [Judge.Library]::GetProcAddress($library, '${asks.function}')
    if ($function -eq [IntPtr]::Zero) { throw "the library has no function ${asks.function}" }
    [Runtime.InteropServices.Marshal]::PtrToStringAnsi([Runtime.InteropServices.Marshal]::GetDelegateForFunctionPointer($function, [Judge.Library+Text]).Invoke())`,
  path.join(folder, asks.library)),

  program: (asks, folder) => {
    const run = spawnSync(path.join(folder, asks.program), asks.words, { cwd: os.tmpdir(), encoding: 'utf8', timeout: 60_000 });
    const given = new RegExp(asks.prints).exec(`${run.stdout ?? ''}${run.stderr ?? ''}`)?.[1];
    if (!given) throw new Error(`${asks.program} gave no version: ${run.error?.message ?? `exit code ${run.status}`}`);
    return given;
  },
};
const versionOf = (judge, folder) => (judge.asks.library ? version.library : version.program)(judge.asks, folder);

// The fault of an unpacked judge, or null. Its program must be the pinned one before it starts, and then it must give the pinned version.
function faultOf(judge, folder, readVersion) {
  const program = path.join(folder, judge.asks.library ?? judge.asks.program);
  if (!fs.existsSync(program)) return { state: 'wrong version', why: `no program ${program}` };
  const sum = sha256(program);
  if (sum !== judge.asks.sha256) return { state: 'wrong checksum', why: `the program ${program} has SHA-256 ${sum}, and "asks" in judges.json gives ${judge.asks.sha256 || 'none'}` };
  let given;
  try { given = readVersion(judge, folder); } catch (error) { given = error.message; }
  return given === judge.version ? null : { state: 'wrong version', why: `the program gives "${given}", and the pin gives ${judge.version}` };
}

function look(judge, tools, readVersion = versionOf) {
  if (!tools) return { state: 'absent', why: 'the setting ENGINE_JUDGE_TOOLS is empty' };
  const { file, folder } = places(judge, tools);
  if (!fs.existsSync(file)) return { state: 'absent', why: `no file ${file}` };
  if (!judge.sha256) return { state: 'absent', why: 'judges.json has no checksum of it, so nothing proves the file' };
  const sum = sha256(file);
  if (sum !== judge.sha256) return { state: 'wrong checksum', why: `the file has ${sum}` };
  if (!fs.existsSync(folder)) return { state: 'absent', why: `the file has the pinned checksum, and it is not ${judge.signer ? 'installed' : 'unpacked'}` };
  return faultOf(judge, folder, readVersion) ?? { state: 'present', why: folder };
}

const codeOf = states => states.every(state => state === 'present') ? 0 : 1;

function main(names) {
  const pins = readPins(PINS);
  const wrong = names.filter(name => !pins.some(judge => judge.name === name));
  if (wrong.length) { console.error(`no judge ${wrong.join(', ')}. The judges: ${pins.map(judge => judge.name).join(', ')}`); return 2; }
  const states = pins.filter(judge => !names.length || names.includes(judge.name)).map(judge => {
    const { state, why } = look(judge, process.env.ENGINE_JUDGE_TOOLS);
    console.log(`${judge.name} ${judge.version}: ${state} (${why})`);
    return state;
  });
  return codeOf(states);
}

module.exports = { PINS, readPins, places, sha256, powershell, versionOf, faultOf, look, codeOf };
if (require.main === module) process.exitCode = main(process.argv.slice(2));
