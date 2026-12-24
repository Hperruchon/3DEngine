'use strict';
// The check of the folder that starts the desktop with a double click (row P0.276, TASK-1600):
//
//   node eng/windows-folder/check-windows-folder.js <folder>
//
// It starts no program. Exit code 0: the folder is correct. 1: each fault is on one line. make-windows-folder.js runs it before
// it gives the folder its name.
const fs = require('fs');
const path = require('path');

const PROGRAM = '3DEngine';
const SHORTCUT = `${PROGRAM}.lnk`;
const APP = 'app';
// Windows reads this path from the folder of the shortcut, so a copy of the folder starts its own program.
const RELATIVE = `.\\${APP}\\${PROGRAM}.exe`;

// The kinds of the files of the program. A file of another kind in "app" belongs to a person or to a new package.
const KINDS = ['.dll', '.exe', '.json', '.pdb', '.xml'];

const X64 = 0x8664, I386 = 0x14c;
const SUBSYSTEM_WINDOW = 2;
const IL_ONLY = 1, NEEDS_32_BITS = 2;

// The header of a program or a library of Windows, or null for a file of another kind. "neutral" is a library of .NET with no
// machine code: its header names the 32-bit machine, and it runs as 64-bit code in a 64-bit program.
function readHeader(bytes) {
  if (bytes.length < 64 || bytes.toString('latin1', 0, 2) !== 'MZ') return null;
  const start = bytes.readUInt32LE(0x3c);
  if (start + 24 > bytes.length || bytes.toString('latin1', start, start + 4) !== 'PE\0\0') return null;
  const machine = bytes.readUInt16LE(start + 4), sections = bytes.readUInt16LE(start + 6);
  const optional = start + 24, wide = bytes.readUInt16LE(optional) === 0x20b;
  const directories = optional + (wide ? 112 : 96);
  const net = bytes.readUInt32LE(directories - 4) > 14 ? bytes.readUInt32LE(directories + 14 * 8) : 0;
  let flags = 0;
  for (let i = 0; net !== 0 && i < sections; i++) {
    const section = optional + bytes.readUInt16LE(start + 20) + i * 40;
    const address = bytes.readUInt32LE(section + 12), size = bytes.readUInt32LE(section + 16);
    if (net >= address && net < address + size) flags = bytes.readUInt32LE(bytes.readUInt32LE(section + 20) + net - address + 16);
  }
  const neutral = machine === I386 && (flags & IL_ONLY) !== 0 && (flags & NEEDS_32_BITS) === 0;
  return { machine, neutral, subsystem: bytes.readUInt16LE(optional + 68) };
}

const filesOf = folder => (fs.existsSync(folder) ? fs.readdirSync(folder, { recursive: true, withFileTypes: true }).filter(entry => entry.isFile()) : []);

// The files that the program of this folder did not bring: beside "app" and the shortcut, or of another kind in "app".
function others(folder) {
  const beside = fs.readdirSync(folder).filter(name => name !== APP && name !== SHORTCUT);
  return [...beside, ...filesOf(path.join(folder, APP)).filter(file => !KINDS.includes(path.extname(file.name).toLowerCase())).map(file => `${APP}/${file.name}`)];
}

function check(folder) {
  const app = path.join(folder, APP), faults = fs.existsSync(folder) ? others(folder).map(name => `${name} does not belong to the program`) : [];
  const read = name => { try { return fs.readFileSync(path.join(app, name)); } catch { faults.push(`${APP}/${name} is absent`); return null; } };
  const json = name => { const bytes = read(name); try { return bytes && JSON.parse(bytes.toString('utf8')); } catch { faults.push(`${APP}/${name} is not JSON`); return null; } };

  const files = filesOf(app);
  for (const file of files) {
    const name = path.join(file.parentPath, file.name), shown = path.relative(folder, name).replaceAll('\\', '/');
    const bytes = fs.readFileSync(name), header = readHeader(bytes);
    if (header === null) {
      if (/\.(dll|exe)$/i.test(name)) faults.push(`${shown} is no program or library of Windows`);
    } else if (header.machine !== X64 && !header.neutral) faults.push(`${shown} is not for a 64-bit PC (machine 0x${header.machine.toString(16)})`);
  }

  const program = read(`${PROGRAM}.exe`), header = program && readHeader(program);
  if (header && header.subsystem !== SUBSYSTEM_WINDOW) faults.push(`${APP}/${PROGRAM}.exe opens a console`);

  // A program that needs an installed .NET names "framework" or "frameworks". A complete one names "includedFrameworks".
  const runtime = json(`${PROGRAM}.runtimeconfig.json`)?.runtimeOptions;
  if (runtime && (!runtime.includedFrameworks?.length || runtime.framework || runtime.frameworks)) faults.push('the program needs an installed .NET');

  // Each file that the program loads by its list. The names in the list have a folder of a package before them.
  const list = json(`${PROGRAM}.deps.json`), names = new Set(files.map(file => file.name.toLowerCase()));
  const needed = Object.values(list?.targets?.[list.runtimeTarget?.name] ?? {}).flatMap(one => [...Object.keys(one.runtime ?? {}), ...Object.keys(one.native ?? {})]);
  if (list && needed.length === 0) faults.push(`${APP}/${PROGRAM}.deps.json names no file`);
  for (const name of needed) if (!names.has(path.posix.basename(name).toLowerCase())) faults.push(`${APP}/${path.posix.basename(name)} is absent`);

  const shortcut = path.join(folder, SHORTCUT);
  if (!fs.existsSync(shortcut)) faults.push(`${SHORTCUT} is absent`);
  else {
    if (!fs.readFileSync(shortcut).includes(Buffer.from(RELATIVE, 'utf16le'))) faults.push(`${SHORTCUT} does not hold the path ${RELATIVE}`);
    // Windows writes the full path into a shortcut that it can change, and then a copy of the folder starts the first program.
    if (fs.statSync(shortcut).mode & 0o200) faults.push(`${SHORTCUT} is not read-only`);
  }
  return faults;
}

module.exports = { check, others, PROGRAM, SHORTCUT, APP };

if (require.main === module) {
  const [folder, ...rest] = process.argv.slice(2);
  if (!folder || rest.length > 0) { console.error('Usage: node eng/windows-folder/check-windows-folder.js <folder>'); process.exit(2); }
  const faults = check(path.resolve(folder));
  for (const fault of faults) console.log(`FAIL ${fault}`);
  if (faults.length === 0) console.log(`The folder is correct: ${path.resolve(folder)}`);
  process.exitCode = faults.length === 0 ? 0 : 1;
}
