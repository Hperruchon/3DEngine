'use strict';
// The cases JUD-1 to JUD-5 of docs/design/sheets/faits-a-confirmer.md: the download and the check of a judge (ADR-0600).
//
//   node eng/judges/cases/get-and-check.js          each case
//   node eng/judges/cases/get-and-check.js JUD-2    the cases whose name starts with this word
//
// Each case has a small file of its own, a server of its own on 127.0.0.1 and a folder of its own, so no case downloads or starts
// a real judge. Exit code 0: each case passed. 1: one failed. 2: no case has this name.
const assert = require('assert/strict');
const { spawnSync } = require('child_process');
const { createHash } = require('crypto');
const fs = require('fs');
const http = require('http');
const os = require('os');
const path = require('path');
const { get, signature } = require('../get.js');
const { PINS, readPins, look, places, versionOf } = require('../check.js');

// An archive with one file, in the form that each tar reads: a head of 512 bytes, then the text, filled up to 512 bytes.
function archive(name, text) {
  const head = Buffer.alloc(512);
  head.write(name, 0);
  head.write('0000644\0', 100); head.write('0000000\0', 108); head.write('0000000\0', 116);
  head.write(`${text.length.toString(8).padStart(11, '0')}\0`, 124);
  head.write('00000000000\0', 136); head.write('        0', 148); head.write('ustar\x0000', 257);
  head.write(`${head.reduce((sum, byte) => sum + byte, 0).toString(8).padStart(6, '0')}\0 `, 148);
  const body = Buffer.alloc(Math.ceil(text.length / 512) * 512);
  body.write(text);
  return Buffer.concat([head, body, Buffer.alloc(1024)]);
}
const FILE = archive('version.txt', '1.2.3');
const sum = bytes => createHash('sha256').update(bytes).digest('hex');

// The version of the small judge is the text of its only file.
const readVersion = (judge, folder) => fs.readFileSync(path.join(folder, 'version.txt'), 'utf8');

// One judge, one server that gives "sends", and an empty folder with a space and an accent. "run" starts get.js on it.
async function scene(change, sends, work) {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'judges-')), tools = path.join(root, 'Outils vérifiés'), pins = path.join(root, 'judges.json');
  const it = { root, tools, pins, sends, asked: 0, signature: { status: 'Valid', signer: 'CN=THE MAKER, O=THE MAKER' } };
  const server = http.createServer((question, answer) => {
    it.asked++;
    if (it.sends === 'moved' && question.url !== '/moved') { answer.writeHead(302, { Location: `http://localhost:${server.address().port}/moved` }); answer.end(); return; }
    if (it.sends === 'moved') { answer.end(FILE); return; }
    if (it.sends === 'cut') { answer.writeHead(200, { 'Content-Length': FILE.length }); answer.write(FILE.subarray(0, 700), () => answer.destroy()); return; }
    if (it.sends === 'none') { answer.writeHead(404); answer.end(); return; }
    answer.end(it.sends);
  });
  await new Promise(done => server.listen(0, '127.0.0.1', done));
  const judge = {
    name: 'small', version: '1.2.3', url: `http://127.0.0.1:${server.address().port}/small.tar`, file: 'small.tar',
    bytes: FILE.length, sha256: sum(FILE), sha256Origin: 'maker', folder: 'small-1.2.3', ...change,
  };
  it.pin = more => { Object.assign(judge, more); fs.writeFileSync(pins, JSON.stringify([judge])); };
  it.pin({});
  it.run = async (folder = tools) => {
    const lines = [], before = it.asked;
    const code = await get('small', folder, { pins, read: { version: readVersion, signature: () => it.signature }, say: line => lines.push(line) });
    return { code, text: lines.join('\n'), asked: it.asked - before };
  };
  it.look = () => look(judge, tools, readVersion).state;
  it.places = places(judge, tools);
  it.holds = () => fs.existsSync(tools) ? fs.readdirSync(tools, { recursive: true }).map(file => file.replace(/\\/g, '/')).sort() : [];
  try { await work(it); } finally {
    await new Promise(done => { server.close(done); server.closeAllConnections(); });
    fs.rmSync(root, { recursive: true, force: true, maxRetries: 5 });
  }
}

const UNPACKED = ['downloads', 'downloads/small.tar', 'small-1.2.3', 'small-1.2.3/version.txt'];
// The run stopped with this reason, and it left no part of a file, no file and no folder of the judge.
function refused(run, it, reason, left = ['downloads']) {
  assert.equal(run.code, 1, run.text);
  assert.match(run.text, reason);
  assert.deepEqual(it.holds(), left);
  assert.notEqual(it.look(), 'present');
}

const CASES = {
  'JUD-1 the pinned file is accepted, and a second run does nothing': () => scene({}, FILE, async it => {
    const first = await it.run();
    assert.equal(first.code, 0, first.text);
    assert.match(first.text, /present, version 1\.2\.3/);
    assert.deepEqual(it.holds(), UNPACKED);
    assert.equal(it.look(), 'present');
    const second = await it.run();
    assert.deepEqual([second.code, second.asked], [0, 0], second.text);
  }),
  'JUD-1 another last character of the checksum is refused': () => scene({}, FILE, async it => {
    const right = sum(FILE);
    it.pin({ sha256: right.slice(0, -1) + (right.endsWith('0') ? '1' : '0') });
    refused(await it.run(), it, /wrong checksum: SHA-256 [0-9a-f]{64}/);
  }),
  'JUD-1 another file of the same size is refused, and it does not stop the next run': () => scene({}, Buffer.alloc(FILE.length), async it => {
    refused(await it.run(), it, /wrong checksum/);
    it.sends = FILE;
    assert.equal((await it.run()).code, 0);
    // A file that changed on the disk after its check.
    fs.appendFileSync(it.places.file, 'x');
    assert.equal(it.look(), 'wrong checksum');
    refused(await it.run(), it, /wrong checksum .*Delete this folder/s, UNPACKED);
  }),
  'JUD-2 one byte less, one byte more, a stopped download and no server': () => scene({}, FILE.subarray(0, -1), async it => {
    const less = await it.run();
    refused(less, it, /wrong size: \d+ bytes/);
    // The size comes before the checksum, so the text does not speak of it.
    assert.doesNotMatch(less.text, /SHA-256/);
    it.sends = Buffer.concat([FILE, Buffer.from('x')]);
    refused(await it.run(), it, /wrong size: more than/);
    it.sends = 'cut';
    refused(await it.run(), it, /refused, nothing is unpacked/);
    it.sends = 'none';
    refused(await it.run(), it, /the server gave 404/);
    it.pin({ url: 'http://127.0.0.1:1/small.tar' });
    refused(await it.run(), it, /refused, nothing is unpacked/);
  }),
  'JUD-3 with no published checksum the first run prints the value and stops': () => scene({ sha256: '', sha256Origin: 'first-download' }, FILE, async it => {
    const pins = fs.readFileSync(it.pins, 'utf8');
    const first = await it.run();
    refused(first, it, /the maker gives no checksum/, ['downloads', 'downloads/small.tar']);
    assert.ok(first.text.includes(sum(FILE)), first.text);
    assert.equal(fs.readFileSync(it.pins, 'utf8'), pins);
    // It stops again while nobody writes the value.
    refused(await it.run(), it, /the maker gives no checksum/, ['downloads', 'downloads/small.tar']);
    it.pin({ sha256: sum(FILE) });
    const second = await it.run();
    assert.deepEqual([second.code, second.asked], [0, 0], second.text);
    assert.deepEqual(it.holds(), UNPACKED);
  }),
  'JUD-3 a pin that lost its checksum is refused': () => scene({ sha256: '' }, FILE, async it => {
    refused(await it.run(), it, /its origin is not "first-download"/, ['downloads', 'downloads/small.tar']);
  }),
  'JUD-4 with no folder of the judges each one is absent, and absent is not a pass': () => {
    const folder = path.resolve(__dirname, '..');
    const state = () => fs.readdirSync(folder, { recursive: true }).map(file => [file, fs.statSync(path.join(folder, file)).mtimeMs]);
    const before = state();
    const run = (tools, ...words) => spawnSync(process.execPath, [path.join(folder, 'check.js'), ...words], { env: { ...process.env, ENGINE_JUDGE_TOOLS: tools }, encoding: 'utf8' });
    for (const tools of ['', path.join(os.tmpdir(), 'no folder of the judges')]) {
      const { status, stdout } = run(tools);
      assert.equal(status, 1, stdout);
      assert.deepEqual(stdout.trim().split(/\r?\n/).map(line => /^(\w+) \S+: (absent|present|wrong \w+) /.exec(line)?.slice(1)), [['mujoco', 'absent'], ['calculix', 'absent'], ['kicad', 'absent']]);
    }
    assert.equal(run('', 'kicad').stdout.trim().split(/\r?\n/).length, 1);
    assert.equal(run('', 'nobody').status, 2);
    assert.deepEqual(state(), before);
  },
  'JUD-5 a folder inside a repository is refused, also deep and in a second worktree': () => scene({}, FILE, async it => {
    const repository = path.join(it.root, 'repository'), worktree = path.join(it.root, 'worktree');
    fs.mkdirSync(path.join(repository, '.git'), { recursive: true });
    fs.mkdirSync(worktree);
    fs.writeFileSync(path.join(worktree, '.git'), 'gitdir: elsewhere');
    for (const folder of [repository, path.join(repository, 'a', 'b', 'tools'), path.join(worktree, 'tools')]) {
      const { code, text, asked } = await it.run(folder);
      assert.deepEqual([code, asked], [1, 0], text);
      assert.match(text, /is inside the repository/);
    }
    assert.deepEqual([fs.readdirSync(repository), fs.readdirSync(worktree)], [['.git'], ['.git']]);
    const empty = await it.run('');
    assert.deepEqual([empty.code, empty.asked], [1, 0], empty.text);
    assert.match(empty.text, /ENGINE_JUDGE_TOOLS is empty/);
    assert.equal(await get('nobody', it.tools, { pins: it.pins, say: () => { } }), 2);
  }),

  'pins: the three programs that the owner permitted on 2026-12-24, and no other': () => {
    // docs/design/order.md, section 3, line "Downloads for tests". Another version needs his permission (ADR-0600 item 2).
    const pins = readPins(PINS);
    assert.deepEqual(pins.map(judge => `${judge.name} ${judge.version}`), ['mujoco 4.2.0', 'calculix 2.24', 'kicad 10.0.9']);
    assert.equal(pins.reduce((all, judge) => all + judge.bytes, 0), 1_042_345_243);
    for (const judge of pins) {
      assert.match(judge.url, /^https:\/\/(github\.com|www\.dhondt\.de)\//);
      assert.ok(judge.url.endsWith(`/${judge.file}`), judge.url);
      assert.match(judge.sha256, /^[0-9a-f]{64}$/);
      assert.ok(['maker', 'release-page', 'first-download'].includes(judge.sha256Origin), judge.name);
      assert.equal(judge.folder, `${judge.name}-${judge.version}`);
      assert.ok(judge.licence && judge.date, judge.name);
    }
  },
  'version: another version, and an archive that does not open, never get the name of the folder': () => scene({ version: '1.2.4', folder: 'small-1.2.4' }, FILE, async it => {
    refused(await it.run(), it, /the program gives "1\.2\.3", and the pin gives 1\.2\.4/, ['downloads', 'downloads/small.tar']);
    fs.mkdirSync(it.places.folder);
    fs.writeFileSync(path.join(it.places.folder, 'version.txt'), '1.2.3');
    assert.equal(it.look(), 'wrong version');
    refused(await it.run(), it, /wrong version .*Delete this folder/s, ['downloads', 'downloads/small.tar', 'small-1.2.4', 'small-1.2.4/version.txt']);
    fs.rmSync(it.places.folder, { recursive: true });
    const noArchive = Buffer.alloc(2048, 'x');
    it.sends = noArchive;
    it.pin({ bytes: noArchive.length, sha256: sum(noArchive) });
    refused(await it.run(), it, /tar gave/, ['downloads', 'downloads/small.tar']);
  }),
  'program: the version is what the program itself gives': () => {
    // Node.js itself takes the place of a judge.
    const folder = path.dirname(process.execPath), asks = { program: path.basename(process.execPath), words: ['--version'], prints: 'v(\\S+)' };
    assert.equal(versionOf({ asks }, folder), process.version.slice(1));
    assert.throws(() => versionOf({ asks: { ...asks, prints: 'Version (\\S+)' } }, folder), /gave no version: exit code 0/);
    assert.throws(() => versionOf({ asks: { ...asks, program: 'no-such-program.exe' } }, folder), /gave no version: .*ENOENT/);
  },
  'windows: the version of a library and the signature of a file, read by PowerShell': () => {
    // The judges run on Windows only, so the other systems have nothing to read here.
    if (process.platform !== 'win32') return;
    const system = path.join(process.env.SystemRoot, 'System32'), library = name => versionOf({ asks: { library: 'kernel32.dll', function: name } }, system);
    assert.match(library('GetCommandLineA'), /powershell/i);
    assert.throws(() => library('NoSuchFunction'), /has no function NoSuchFunction/);
    const signed = signature(path.join(system, 'WindowsPowerShell', 'v1.0', 'powershell.exe'));
    assert.deepEqual([signed.status, /Microsoft/.test(signed.signer)], ['Valid', true]);
    assert.notEqual(signature(PINS).status, 'Valid');
  },
  'installer: it needs the signature of its maker, and it is never unpacked or started': () => scene({ signer: 'THE MAKER' }, FILE, async it => {
    const checked = await it.run();
    assert.equal(checked.code, 0, checked.text);
    assert.match(checked.text, /It is not installed/);
    assert.deepEqual(it.holds(), ['downloads', 'downloads/small.tar']);
    assert.equal(it.look(), 'absent');
    for (const signature of [{ status: 'NotSigned', signer: '' }, { status: 'HashMismatch', signer: 'CN=THE MAKER' }, { status: 'Valid', signer: 'CN=ANOTHER' }]) {
      it.signature = signature;
      refused(await it.run(), it, /wrong signature/, ['downloads', 'downloads/small.tar']);
    }
  }),
  'address: an address with no encryption is refused, also when the server sends the program there': () => scene({}, 'moved', async it => {
    refused(await it.run(), it, /the server gave 200 at http:\/\/localhost/);
    it.pin({ url: 'http://example.invalid/small.tar' });
    refused(await it.run(), it, /does not start with https/);
  }),
};

async function main(words) {
  const names = Object.keys(CASES).filter(name => !words.length || words.some(word => name.split(/[ :]/)[0] === word));
  if (!names.length) { console.error(`no case ${words.join(' ')}`); return 2; }
  let failed = 0;
  for (const name of names) {
    try { await CASES[name](); console.log(`pass  ${name}`); } catch (error) { failed++; console.log(`FAIL  ${name}\n${error.stack}`); }
  }
  console.log(`${names.length - failed} of ${names.length} cases passed`);
  return failed ? 1 : 0;
}

main(process.argv.slice(2)).then(code => { process.exitCode = code; });
