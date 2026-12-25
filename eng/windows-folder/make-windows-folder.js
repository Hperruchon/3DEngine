'use strict';
// Makes the folder that starts the desktop with a double click, on a PC of Windows x64 with no .NET (row P0.276, TASK-1600):
//
//   node eng/windows-folder/make-windows-folder.js            makes artifacts/3DEngine, which Git ignores
//   node eng/windows-folder/make-windows-folder.js <folder>   makes this folder
//
// The folder holds the shortcut "3DEngine" and the folder "app". A person can copy it to each place. It downloads nothing: when a
// package is not on the PC, it stops and names the package. An old folder of this program is replaced only when the new one
// passes check-windows-folder.js. The folder holds the list of its files, and a file that is not in the list stops the program
// before it changes anything. It changes no setting of Windows. If the program is stopped by force, a folder of work with the
// name "<folder>.new-..." can stay beside the folder, and the old folder can have the name "<folder>.new-...-before".
const { execFileSync, spawnSync } = require('child_process');
const fs = require('fs');
const path = require('path');
const { check, others, writeList, NAME, PROGRAM, SHORTCUT, APP } = require('./check-windows-folder.js');

const root = path.resolve(__dirname, '..', '..');

function stop(message) { throw new Error(message); }

// Windows holds a new file for a moment while it looks for a virus, so a rename gets more than one try.
function rename(from, to, inUse) {
  for (let tries = 0; ; tries++) {
    try { return fs.renameSync(from, to); } catch (error) {
      if (!['EPERM', 'EBUSY', 'EACCES'].includes(error.code)) throw error;
      if (tries === 20) stop(inUse);
      Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, 250);
    }
  }
}

function remove(folder) {
  const shortcut = path.join(folder, SHORTCUT);
  if (fs.existsSync(shortcut)) fs.chmodSync(shortcut, 0o666);
  fs.rmSync(folder, { recursive: true, force: true, maxRetries: 20, retryDelay: 250 });
}

// The one source of packages is the folder of the repository, so a package that is not on the PC is an error and no download.
const publishArguments = folder => ['publish', path.join(root, 'Client.Desktop', 'Client.Desktop.csproj'), '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true',
  `-p:RestoreSources=${path.join(root, 'nuget')}`, '-o', folder, '--nologo', '-v', 'q'];

function publish(folder) {
  const answer = spawnSync('dotnet', publishArguments(folder), { cwd: root, encoding: 'utf8', maxBuffer: 1 << 28 });
  if (answer.error) stop(`dotnet did not start: ${answer.error.message}`);
  if (answer.status === 0) return;
  const text = answer.stdout + answer.stderr;
  if (/error NU110\d/.test(text)) stop(`A package is not on this PC, and this program downloads nothing:\n${text}`);
  stop(`dotnet publish failed:\n${text}`);
}

// The full path in the shortcut is the one of the folder of work, which is gone after the rename. So Windows uses the relative
// path, and a copy of the folder starts its own program. Read-only: Windows writes a new full path into a shortcut that it can
// change.
function writeShortcut(folder) {
  const link = path.join(folder, SHORTCUT);
  const script = '$s = (New-Object -ComObject WScript.Shell).CreateShortcut($env:LINK_FILE); $s.TargetPath = $env:LINK_TARGET; $s.RelativePath = $env:LINK_FILE; $s.Save()';
  execFileSync('powershell', ['-NoProfile', '-NonInteractive', '-Command', script],
    { env: { ...process.env, LINK_FILE: link, LINK_TARGET: path.join(folder, APP, `${PROGRAM}.exe`) }, stdio: ['ignore', 'pipe', 'pipe'] });
  if (!fs.existsSync(link)) stop('Windows did not write the shortcut');
  fs.chmodSync(link, 0o444);
}

const strange = (target, name) => `${target} holds files that this program did not make, for example ${name}. Move them or give another folder.`;

// Puts the folder of work in the place of the old folder. A person can add a file while the publish runs, so the old folder is
// read again when nobody can reach it by its name. A fault gives the old folder its name again.
function replace(work, target, before) {
  const old = fs.existsSync(target);
  if (old) rename(target, before, `${target} is in use. Close 3DEngine and each window that shows this folder, then start again.`);
  try {
    const foreign = old ? others(before) : [];
    if (foreign.length > 0) stop(strange(target, foreign[0]));
    rename(work, target, `${target} did not get its name. Start again.`);
  } catch (error) {
    if (old) rename(before, target, `The old folder is now ${before}. Give it its name again.`);
    throw error;
  }
  if (old) remove(before);
}

function make(target) {
  // dotnet reads "%", ";", "," and "'" in a path as its own signs. Windows did not write a shortcut to a path with a letter that its
  // code page does not hold, so this program permits the letters of Latin-1 only, which is stricter.
  const sign = /[%;,']|[^\x20-\xff]/.exec(target);
  if (sign) stop(`The path ${target} holds "${sign[0]}", which this program cannot use. Give another folder.`);
  const foreign = fs.existsSync(target) ? others(target) : [];
  if (foreign.length > 0) stop(strange(target, foreign[0]));
  if (process.platform !== 'win32') stop('This program runs on Windows only.');
  fs.mkdirSync(path.dirname(target), { recursive: true });
  const work = fs.mkdtempSync(`${target}.new-`);
  try {
    publish(path.join(work, APP));
    writeList(path.join(work, APP));
    writeShortcut(work);
    const faults = check(work);
    if (faults.length > 0) stop(`The new folder has faults, so ${target} did not change:\n${faults.join('\n')}`);
    replace(work, target, `${work}-before`);
  } finally { remove(work); }
}

module.exports = { publishArguments, replace };

if (require.main === module) {
  const [folder = path.join(root, 'artifacts', NAME), ...rest] = process.argv.slice(2);
  try {
    if (rest.length > 0 || folder.startsWith('-')) stop('Usage: node eng/windows-folder/make-windows-folder.js [folder]');
    const target = path.resolve(folder);
    make(target);
    console.log(`Ready: ${path.join(target, SHORTCUT)}`);
  } catch (error) {
    console.error(error.message);
    process.exitCode = 1;
  }
}
