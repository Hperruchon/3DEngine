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
const { PINS, readPins, look, places, versionOf, codeOf } = require('../check.js');
const { start } = require('../../calculix-judge/solver.js');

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

// The version of the small judge is the text of its only file. No unpacked judge has its last name before its check.
const readVersion = (judge, folder) => fs.readFileSync(path.join(folder, 'version.txt'), 'utf8');
// The program get.js itself, with an empty setting or an argument that it refuses, so it reaches no server.
const program = (...words) => spawnSync(process.execPath, [path.join(__dirname, '..', 'get.js'), ...words], { env: { ...process.env, ENGINE_JUDGE_TOOLS: '' }, encoding: 'utf8' }).status;

// One judge, one server that gives "sends", and an empty folder with a space and an accent. "run" starts get.js on it.
async function scene(change, sends, work) {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'judges-')), tools = path.join(root, 'Outils vérifiés'), pins = path.join(root, 'judges.json');
  const it = { root, tools, pins, sends, asked: 0, signature: { status: 'Valid', signer: 'CN=THE MAKER, O=THE MAKER' } };
  const server = http.createServer((question, answer) => {
    it.asked++;
    if (it.sends === 'moved' && question.url !== '/moved') { answer.writeHead(302, { Location: `http://localhost:${server.address().port}/moved` }); answer.end(); return; }
    if (it.sends === 'near' && question.url !== '/near') { answer.writeHead(302, { Location: '/near' }); answer.end(); return; }
    if (it.sends === 'loop') { answer.writeHead(302, { Location: '/again' }); answer.end(); return; }
    if (it.sends === 'moved' || it.sends === 'near') { answer.end(FILE); return; }
    if (it.sends === 'cut') { answer.writeHead(200, { 'Content-Length': FILE.length }); answer.write(FILE.subarray(0, 700), () => answer.destroy()); return; }
    if (it.sends === 'none') { answer.writeHead(404); answer.end(); return; }
    answer.end(it.sends);
  });
  await new Promise(done => server.listen(0, '127.0.0.1', done));
  const judge = {
    name: 'small', version: '1.2.3', url: `http://127.0.0.1:${server.address().port}/small.tar`, file: 'small.tar',
    bytes: FILE.length, sha256: sum(FILE), sha256Origin: 'maker', folder: 'small-1.2.3', asks: { program: 'version.txt', sha256: sum('1.2.3') }, ...change,
  };
  it.pin = more => { Object.assign(judge, more); fs.writeFileSync(pins, JSON.stringify([judge])); };
  it.pin({});
  it.run = async (folder = tools) => {
    const lines = [], before = it.asked;
    const code = await get('small', folder, {
      pins, say: line => lines.push(line), read: {
        signature: () => it.signature,
        version: (one, at) => { if (at.endsWith('.part')) assert.ok(!fs.existsSync(path.join(folder, one.folder))); else assert.equal(at, path.join(folder, one.folder)); it.readAt = at; return readVersion(one, at); },
      },
    });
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

// CalculiX with a small script in its place. An old result is in the folder: it is not an answer.
function solver(script, input = '*STEP\n') {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'judge-case-'));
  try {
    for (const old of ['job.dat', 'job.frd']) fs.writeFileSync(path.join(folder, old), 'old');
    return start([process.execPath, '-e', script, '--'], input, folder);
  } finally { fs.rmSync(folder, { recursive: true, force: true }); }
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
  'JUD-1 a run that stopped in the middle leaves nothing in the next one': () => scene({}, FILE, async it => {
    fs.mkdirSync(`${it.places.folder}.part`, { recursive: true });
    fs.writeFileSync(path.join(`${it.places.folder}.part`, 'old.txt'), 'old');
    const { code, text } = await it.run();
    assert.equal(code, 0, text);
    // The version was read before the folder got its last name.
    assert.equal(it.readAt, `${it.places.folder}.part`);
    assert.deepEqual(it.holds(), UNPACKED);
  }),
  'JUD-1 a program that is not the pinned one is refused': () => scene({}, FILE, async it => {
    assert.equal((await it.run()).code, 0);
    fs.writeFileSync(path.join(it.places.folder, 'version.txt'), '1.2.3 ');
    it.readAt = 'not started';
    assert.equal(it.look(), 'wrong checksum');
    assert.equal((await it.run()).code, 1);
    assert.equal(it.readAt, 'not started');
    fs.rmSync(path.join(it.places.folder, 'version.txt'));
    assert.equal(it.look(), 'wrong version');
    fs.rmSync(it.places.folder, { recursive: true });
    it.pin({ asks: { program: 'version.txt', sha256: '' } });
    refused(await it.run(), it, /wrong checksum: the program .* has SHA-256 [0-9a-f]{64}/, ['downloads', 'downloads/small.tar']);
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
    const gone = http.createServer();
    await new Promise(done => gone.listen(0, '127.0.0.1', done));
    const { port } = gone.address();
    await new Promise(done => gone.close(done));
    it.pin({ url: `http://127.0.0.1:${port}/small.tar` });
    refused(await it.run(), it, /refused, nothing is unpacked/);
  }),
  'JUD-3 with no published checksum the first run prints the value and stops': () => scene({ sha256: '', sha256Origin: 'first-download' }, FILE, async it => {
    const pins = fs.readFileSync(it.pins, 'utf8');
    // A file of another size, already on the disk, is not the file that the person pins.
    fs.mkdirSync(path.dirname(it.places.file), { recursive: true });
    fs.writeFileSync(it.places.file, 'short');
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
    assert.deepEqual([codeOf(['present', 'present']), codeOf(['present', 'absent']), codeOf(['wrong version', 'present'])], [0, 1, 1]);
    assert.deepEqual(state(), before);
  },
  'JUD-5 a folder inside a repository is refused, also deep and in a second worktree': () => scene({}, FILE, async it => {
    const repository = path.join(it.root, 'repository'), worktree = path.join(it.root, 'worktree');
    fs.mkdirSync(path.join(repository, '.git'), { recursive: true });
    fs.mkdirSync(worktree);
    fs.writeFileSync(path.join(worktree, '.git'), 'gitdir: elsewhere');
    const link = path.join(it.root, 'link');
    const deep = path.join(repository, 'src', 'deep');
    fs.mkdirSync(deep, { recursive: true });
    fs.symlinkSync(deep, link, 'junction');
    for (const folder of [repository, path.join(repository, 'a', 'b', 'tools'), path.join(worktree, 'tools'), deep, link, path.join(link, 'tools')]) {
      const { code, text, asked } = await it.run(folder);
      assert.deepEqual([code, asked], [1, 0], text);
      assert.match(text, /is inside the repository/);
    }
    assert.deepEqual([fs.readdirSync(repository), fs.readdirSync(deep), fs.readdirSync(worktree)], [['.git', 'src'], [], ['.git']]);
    const empty = await it.run('');
    assert.deepEqual([empty.code, empty.asked], [1, 0], empty.text);
    assert.match(empty.text, /ENGINE_JUDGE_TOOLS is empty/);
    assert.equal(await get('nobody', it.tools, { pins: it.pins, say: () => { } }), 2);
    assert.deepEqual([program(), program('mujoco', 'kicad'), program('nobody'), program('mujoco')], [2, 2, 2, 1]);
  }),

  'JUD-10 a run of CalculiX with the exit code 0 and no result is not a run': () => {
    assert.equal(solver('fs.writeFileSync("job.dat", "1"); fs.writeFileSync("job.frd", "2");').frd, '2');
    for (const lost of ['fs.writeFileSync("job.frd", "2");', 'fs.writeFileSync("job.dat", "1"); fs.writeFileSync("job.frd", "");', '', 'fs.writeFileSync("job.dat", "1"); fs.writeFileSync("job.frd", "2"); console.log(" *ERROR in e_c3d");'])
      assert.throws(() => solver(lost), /^Error: not run: /, lost);
  },
  'JUD-11 a run of CalculiX with the exit code 201 is not a run': () =>
    assert.throws(() => solver('fs.writeFileSync("job.dat", "1"); fs.writeFileSync("job.frd", "2"); process.exitCode = 201;'), /^Error: not run: the program gave 201/),
  'JUD-12 an input with *SECTION PRINT and *ORIENTATION does not start CalculiX': () =>
    assert.throws(() => solver('fs.writeFileSync("job.dat", "started");', '*ORIENTATION,NAME=A\n*STEP\n*SECTION PRINT,NAME=B,SURFACE=C\n'), /^Error: not run: the input has/),

  'pins: the three programs that the owner permitted on 2026-12-24, and no other': () => {
    // docs/design/order.md, section 3, line "Downloads for tests". Another version needs his permission (ADR-0600 item 2).
    const pins = readPins(PINS);
    assert.deepEqual(pins.map(judge => `${judge.name} ${judge.version}`), ['mujoco 4.2.0', 'calculix 2.24', 'kicad 10.0.9']);
    assert.equal(pins.reduce((all, judge) => all + judge.bytes, 0), 1_042_345_243);
    // The pins a second time, so that a change of one place only is seen. KiCad has no installed program before S9.15.
    assert.deepEqual(pins.map(judge => [judge.url, judge.bytes, judge.sha256, judge.sha256Origin, judge.signer, judge.asks.library ?? judge.asks.program, judge.asks.sha256]), [
      ['https://github.com/google-deepmind/mujoco/releases/download/4.2.0/mujoco-4.2.0-windows-x86_64.zip', 21825434, '3e423ba77687a34cdca54d25db443542708c746a46373e7e0673006c699872ff',
        'maker', undefined, 'bin/mujoco.dll', '33fddeef0d84783c146b66d1405af27e92a2e7417577eaa9ea9bf9f2c6167ff8'],
      ['https://www.dhondt.de/calculix_2.24_4win.zip', 46507937, '8c22c627a2e134b988121a9028a4b0c20fa9aa834448c94040c5cefadee49905',
        'first-download', undefined, 'calculix_2.24_4win/ccx_i4_static.exe', '169fd8aa08231db949e8e68ab7cbf84c3b6d477638bf154593ab085936270f71'],
      ['https://github.com/KiCad/kicad-source-mirror/releases/download/10.0.9/kicad-10.0.9-x86_64.exe', 974011872, '57fbbddd41a2a5b9d12d7c650bb159033d508396088582be2e79ac9c1286130a',
        'release-page', 'KICAD SERVICES CORPORATION', 'bin/kicad-cli.exe', ''],
    ]);
    for (const judge of pins) {
      assert.ok(judge.url.endsWith(`/${judge.file}`), judge.url);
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
  'windows: on Windows only, a library gives its version, a file its signature, and a zip opens': async () => {
    // The judges run on Windows only, so the other systems have nothing to read here.
    if (process.platform !== 'win32') return;
    const system = path.join(process.env.SystemRoot, 'System32'), library = name => versionOf({ asks: { library: 'kernel32.dll', function: name } }, system);
    assert.match(library('GetCommandLineA'), /powershell/i);
    assert.throws(() => library('NoSuchFunction'), /has no function NoSuchFunction/);
    const signed = signature(path.join(system, 'WindowsPowerShell', 'v1.0', 'powershell.exe'));
    assert.deepEqual([signed.status, /Microsoft/.test(signed.signer)], ['Valid', true]);
    assert.notEqual(signature(PINS).status, 'Valid');
    // The files of the makers are zip files, and the tar of Git does not open one.
    const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'judges-'));
    fs.writeFileSync(path.join(folder, 'version.txt'), '1.2.3');
    assert.equal(spawnSync(path.join(system, 'tar.exe'), ['-a', '-cf', 'small.zip', 'version.txt'], { cwd: folder }).status, 0);
    const zip = fs.readFileSync(path.join(folder, 'small.zip'));
    fs.rmSync(folder, { recursive: true });
    assert.equal(zip.toString('latin1', 0, 2), 'PK');
    await scene({ file: 'small.zip', bytes: zip.length, sha256: sum(zip) }, zip, async it => assert.equal((await it.run()).code, 0));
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
    refused(await it.run(), it, /does not start with https: http:\/\/localhost/);
    it.sends = 'loop';
    const loop = await it.run();
    refused(loop, it, /the server gave 302/);
    assert.equal(loop.asked, 6);
    const { url } = readPins(it.pins)[0];
    it.pin({ url: 'http://example.invalid/small.tar' });
    refused(await it.run(), it, /does not start with https/);
    // GitHub sends each download to another address: a safe one is followed.
    it.pin({ url });
    it.sends = 'near';
    const near = await it.run();
    assert.deepEqual([near.code, near.asked], [0, 2], near.text);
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
