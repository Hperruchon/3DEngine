'use strict';
// The check of the folder that starts the desktop with a double click (row P0.276, TASK-1600):
//
//   node eng/windows-folder/check-windows-folder.js <folder>
//
// It starts no program. Exit code 0: the folder is correct. 1: each fault is on one line. make-windows-folder.js runs it before
// it gives the folder its name.
const fs = require('fs');
const path = require('path');

const NAME = '3DEngine';
const PROGRAM = 'Client.Desktop';
const SHORTCUT = `${NAME}.lnk`;
const APP = 'app';
// Windows reads this path from the folder of the shortcut, so a copy of the folder starts its own program.
const RELATIVE = `.\\${APP}\\${PROGRAM}.exe`;

// The names of the files that make-windows-folder.js put into "app". A file with no line in this list belongs to a person.
const LIST = `${NAME}.files.json`;

const X64 = 0x8664, I386 = 0x14c;
const SUBSYSTEM_WINDOW = 2;
const IL_ONLY = 1, NEEDS_32_BITS = 2;

// The header of a program or a library of Windows, or null for a file of another kind. "neutral" is a library of .NET with no
// machine code: its header names the 32-bit machine, and it runs as 64-bit code in a 64-bit program. A file that was cut has no header here.
function readHeader(bytes) { try { return parseHeader(bytes); } catch (error) { if (error instanceof RangeError) return null; throw error; } }

function parseHeader(bytes) {
  if (bytes.length < 64 || bytes.toString('latin1', 0, 2) !== 'MZ') return null;
  const start = bytes.readUInt32LE(0x3c);
  if (start + 24 > bytes.length || bytes.toString('latin1', start, start + 4) !== 'PE\0\0') return null;
  const machine = bytes.readUInt16LE(start + 4), sections = bytes.readUInt16LE(start + 6);
  const optional = start + 24, wide = bytes.readUInt16LE(optional) === 0x20b;
  const directories = optional + (wide ? 112 : 96);
  const net = bytes.readUInt32LE(directories - 4) > 14 ? bytes.readUInt32LE(directories + 14 * 8) : 0;
  let flags = 0;
  for (let i = 0; i < sections; i++) {
    const section = optional + bytes.readUInt16LE(start + 20) + i * 40;
    const address = bytes.readUInt32LE(section + 12), size = bytes.readUInt32LE(section + 16), place = bytes.readUInt32LE(section + 20);
    if (place + size > bytes.length) return null;
    if (net !== 0 && net >= address && net < address + size) flags = bytes.readUInt32LE(place + net - address + 16);
  }
  const neutral = machine === I386 && (flags & IL_ONLY) !== 0 && (flags & NEEDS_32_BITS) === 0;
  return { machine, neutral, subsystem: bytes.readUInt16LE(optional + 68) };
}

// Each file and each folder in a folder, as paths from it with "/".
const inside = folder => (fs.existsSync(folder) ? fs.readdirSync(folder, { recursive: true }).map(name => name.replaceAll('\\', '/')).sort() : []);

const writeList = app => fs.writeFileSync(path.join(app, LIST), JSON.stringify([...inside(app), LIST], null, 1));

// The files and the folders that make-windows-folder.js did not bring. With no list, that is each one.
function others(folder) {
  let list = [];
  try { list = JSON.parse(fs.readFileSync(path.join(folder, APP, LIST), 'utf8')); } catch { /* This program did not make the folder. */ }
  const known = new Set(Array.isArray(list) && list.length > 0 ? [SHORTCUT, APP, ...list.map(name => `${APP}/${name}`)] : []);
  return inside(folder).filter(name => !known.has(name));
}

function check(folder) {
  const app = path.join(folder, APP), faults = fs.existsSync(folder) ? others(folder).map(name => `${name} does not belong to the program`) : [];
  const read = name => { try { return fs.readFileSync(path.join(app, name)); } catch { faults.push(`${APP}/${name} is absent`); return null; } };
  const json = name => { const bytes = read(name); try { return bytes && JSON.parse(bytes.toString('utf8')); } catch { faults.push(`${APP}/${name} is not JSON`); return null; } };

  const files = inside(app).filter(name => fs.statSync(path.join(app, name)).isFile());
  for (const name of files) {
    const shown = `${APP}/${name}`, header = readHeader(fs.readFileSync(path.join(app, name)));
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
  const list = json(`${PROGRAM}.deps.json`), names = new Set(files.map(name => path.posix.basename(name).toLowerCase()));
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

module.exports = { check, others, writeList, NAME, PROGRAM, SHORTCUT, APP };

if (require.main === module) {
  const [folder, ...rest] = process.argv.slice(2);
  if (!folder || rest.length > 0) { console.error('Usage: node eng/windows-folder/check-windows-folder.js <folder>'); process.exit(2); }
  const faults = check(path.resolve(folder));
  for (const fault of faults) console.log(`FAIL ${fault}`);
  if (faults.length === 0) console.log(`The folder is correct: ${path.resolve(folder)}`);
  process.exitCode = faults.length === 0 ? 0 : 1;
}
