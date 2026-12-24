'use strict';
// Downloads one of the three programs that check our numbers, checks it and unpacks it (ADR-0600;
// docs/design/sheets/faits-a-confirmer.md, section 1.3). Only on the development PC, in the folder of the setting
// ENGINE_JUDGE_TOOLS, outside each repository. No program of the app and no test needs a judge.
//
//   node eng/judges/get.js mujoco
//
// judges.json gives the address, the size and the checksum. Another file is refused, and nothing is unpacked before the two agree.
// An installer (KiCad) is downloaded and checked here, and never started: row S9.15 installs it. Exit code 0: the judge is present,
// or the installer is checked. 1: it is not, with the reason. 2: a wrong argument.
const { spawnSync } = require('child_process');
const { once } = require('events');
const fs = require('fs');
const path = require('path');
const { Readable } = require('stream');
const { pipeline } = require('stream/promises');
const { PINS, readPins, places, sha256, powershell, versionOf, faultOf, look } = require('./check.js');

// A folder of a repository holds ".git" as a folder, and a second worktree holds it as a file. A link can lead into a repository, so
// the search starts at the real place of the nearest folder that exists.
function repositoryAbove(folder) {
  let start = path.resolve(folder);
  while (!fs.existsSync(start) && path.dirname(start) !== start) start = path.dirname(start);
  for (let at = fs.existsSync(start) ? fs.realpathSync.native(start) : start; ; at = path.dirname(at)) {
    if (fs.existsSync(path.join(at, '.git'))) return at;
    if (path.dirname(at) === at) return null;
  }
}

// An address without encryption lets another computer change the file. 127.0.0.1 is the server of the cases.
const safe = address => /^https:\/\/|^http:\/\/127\.0\.0\.1[:/]/.test(address);

// A server can send the program to another address, and each address on the way must be safe.
async function open(address, left = 5) {
  if (!safe(address)) throw new Error(`the address does not start with https: ${address}`);
  const answer = await fetch(address, { redirect: 'manual' });
  const next = answer.status >= 300 && answer.status < 400 ? answer.headers.get('location') : null;
  if (next && left > 0) { await answer.body?.cancel(); return open(new URL(next, address).href, left - 1); }
  if (!answer.ok) throw new Error(`the server gave ${answer.status} at ${address}`);
  return answer;
}

async function download(judge, part) {
  const answer = await open(judge.url);
  const disk = fs.createWriteStream(part), closed = once(disk, 'close');
  let bytes = 0;
  try {
    await pipeline(Readable.fromWeb(answer.body), async function* (pieces) {
      for await (const piece of pieces) {
        bytes += piece.length;
        if (bytes > judge.bytes) throw new Error(`wrong size: more than the ${judge.bytes} bytes of the pin`);
        yield piece;
      }
    }, disk);
  } finally { await closed; } // Windows does not delete a file that is still open.
  if (bytes !== judge.bytes) throw new Error(`wrong size: ${bytes} bytes, and the pin gives ${judge.bytes}`);
}

function signature(file) {
  const [status, signer = ''] = powershell('$s = Get-AuthenticodeSignature -LiteralPath $env:JUDGE_FILE; "$($s.Status)|$($s.SignerCertificate.Subject)"', file).split('|');
  return { status, signer };
}

// The tar of Windows also opens a zip. The tar of Git, which can come first on the path, does not. It runs in the new folder and
// gets a path from there, so an accent in the name of the folder of the judges is in no argument.
function unpack(file, folder) {
  const tar = process.platform === 'win32' ? path.join(process.env.SystemRoot, 'System32', 'tar.exe') : 'tar';
  const run = spawnSync(tar, ['-xf', path.relative(folder, file)], { cwd: folder, encoding: 'utf8' });
  if (run.status !== 0) throw new Error(`tar gave ${run.status}: ${run.error?.message ?? run.stderr.trim()}`);
}

// "read" and "say" are for the cases: they give a version or a signature with no real program, and they keep the text.
async function get(name, tools, { pins = PINS, read = { version: versionOf, signature }, say = console.log } = {}) {
  const judges = readPins(pins), judge = judges.find(one => one.name === name);
  if (!judge) { say(`no judge ${name}. The judges: ${judges.map(one => one.name).join(', ')}`); return 2; }
  const stop = why => { say(`${name}: ${why}`); return 1; };
  if (!tools) return stop('the setting ENGINE_JUDGE_TOOLS is empty. It names a folder outside each repository, for example C:\\Outils-de-test');
  const repository = repositoryAbove(tools);
  if (repository) return stop(`${tools} is inside the repository ${repository}. A file of a judge never goes into a repository`);

  const now = look(judge, tools, read.version);
  if (now.state === 'present') { say(`${name}: present, version ${judge.version}. Nothing to do`); return 0; }
  const { file, folder } = places(judge, tools), part = `${file}.part`, unpacked = `${folder}.part`;
  if (fs.existsSync(folder)) return stop(`${now.state} (${now.why}), and the folder ${folder} exists. Delete this folder, then run again`);

  if (!fs.existsSync(file) || fs.statSync(file).size !== judge.bytes || (judge.sha256 && sha256(file) !== judge.sha256)) {
    fs.mkdirSync(path.dirname(file), { recursive: true });
    say(`${name}: ${judge.bytes} bytes from ${judge.url}`);
    try {
      await download(judge, part);
      const sum = sha256(part);
      if (judge.sha256 && sum !== judge.sha256) throw new Error(`wrong checksum: SHA-256 ${sum}, and the pin gives ${judge.sha256}`);
      fs.renameSync(part, file);
    } catch (error) {
      fs.rmSync(part, { force: true });
      return stop(`refused, nothing is unpacked: ${error.message}${error.cause ? ` (${error.cause.message})` : ''}`);
    }
  }
  if (!judge.sha256) {
    if (judge.sha256Origin !== 'first-download') return stop('judges.json gives no checksum, and its origin is not "first-download"');
    return stop(`the maker gives no checksum. This file has SHA-256 ${sha256(file)}. Write this value in judges.json, then run again. Nothing is unpacked`);
  }

  if (judge.signer) {
    const { status, signer } = read.signature(file);
    if (status !== 'Valid' || !signer.includes(judge.signer)) return stop(`wrong signature: ${status}, ${signer || 'no signer'}`);
    say(`${name}: the file has the pinned checksum and the signature of ${judge.signer}. It is not installed: row S9.15 does it`);
    return 0;
  }

  // A wrong program or a stopped run never gets the name of the folder.
  fs.rmSync(unpacked, { recursive: true, force: true });
  fs.mkdirSync(unpacked);
  let fault;
  try { unpack(file, unpacked); fault = faultOf(judge, unpacked, read.version); } catch (error) { fault = { state: 'not unpacked', why: error.message }; }
  if (fault) {
    fs.rmSync(unpacked, { recursive: true, force: true });
    return stop(`${fault.state}: ${fault.why}`);
  }
  fs.renameSync(unpacked, folder);
  say(`${name}: present, version ${judge.version}, in ${folder}`);
  return 0;
}

module.exports = { get, signature };
if (require.main === module) {
  const words = process.argv.slice(2);
  if (words.length !== 1) { console.error('usage: node eng/judges/get.js <mujoco|calculix|kicad>'); process.exitCode = 2; }
  else get(words[0], process.env.ENGINE_JUDGE_TOOLS).then(code => { process.exitCode = code; });
}
