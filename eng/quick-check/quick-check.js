'use strict';
// The quick check of the PC (ADR-0290). One command before each merge:
//
//   node eng/quick-check/quick-check.js            build, then the gates and the tests that the change touches, at the same time
//   node eng/quick-check/quick-check.js --all      each test, with the slow ones
//   node eng/quick-check/quick-check.js --plan     prints the choice and runs nothing
//   node eng/quick-check/quick-check.js --files a,b  takes these files as the change (for the tests of this program)
//
// The change: each file that differs from the common ancestor with origin/main, committed or not. eng/quick-check/plan.js makes
// the choice. Exit code 0: each part passed. 1: the build or a part failed, or a part ran no test. 2: a wrong argument.
// The write-set check is a separate command, because it needs the number of the task (CLAUDE.md, section "Method").
const { execFileSync, spawn } = require('child_process');
const fs = require('fs');
const os = require('os');
const path = require('path');
const { plan } = require('./plan.js');

const GATE_PARTS = 4;
const root = path.resolve(__dirname, '..', '..');
const git = (...words) => execFileSync('git', words, { cwd: root, encoding: 'utf8', maxBuffer: 1 << 28 });

function changedFiles() {
  const base = git('merge-base', 'origin/main', 'HEAD').trim();
  const lines = text => text.split('\0').filter(Boolean);
  return [...new Set([
    ...lines(git('diff', '--name-only', '--no-renames', '-z', base)),
    ...lines(git('ls-files', '--others', '--exclude-standard', '-z')),
  ])].sort();
}

// The filters of the step "Test" of the pipeline, on Linux and on the other systems (Engine.Tests/OneSystem.cs).
const GATES = ['(FullyQualifiedName!~.Governance.|FullyQualifiedName!~GateTests.)', 'FullyQualifiedName!~.DiagnosticsRegistryGateTests.'];
const OTHER_SYSTEMS = 'FullyQualifiedName!~.Governance.&Systems!=Linux';
// These tests need files of the owner that are not in the repository, so the pipeline and this program never run them. Each other
// skipped test is a fault: a test that did not run is not evidence. QuickCheckTests compares this list with the attribute.
const PRIVATE = ['Assembly.RobotPartsProbeTests.Each_Robot_File_And_Each_Pair_Gives_Its_Measure', 'Assembly.SixpackScenarioTests.The_Sixpack_From_Start_To_End',
  'Http.AgentForkTests.The_Replay_Of_The_Sixpack_With_40_Commands_Is_Under_The_Limit', 'Scenarios.ScenarioHarnessTests.The_Sixpack_Meets_Each_Criterion']
  .map(name => `FullyQualifiedName!=Engine.Tests.${name}`);

// The pipeline fails when a project does not run the exact count of eng/test-floor.txt. It runs after the merge, so this part
// finds a wrong count before it. A picture test ([VulkanImageFact]) runs on Linux only, and --list-tests names it on each system.
function pictureTests(project) {
  const folder = path.join(root, path.dirname(project.file));
  return fs.readdirSync(folder).filter(file => file.endsWith('.cs'))
    .reduce((sum, file) => sum + (fs.readFileSync(path.join(folder, file), 'utf8').match(/^\s*\[VulkanImageFact\b/gm) ?? []).length, 0);
}
function countPart(project, system) {
  const line = fs.readFileSync(path.join(root, 'eng', 'test-floor.txt'), 'utf8').split(/\r?\n/).find(one => one.startsWith(`${project.name} `)) ?? '';
  const [, others, ...rest] = line.split(/\s+/);
  const expected = Number((system === 'linux' && rest.find(word => word.startsWith('linux='))?.slice(6)) || others);
  const filter = [...(project.name !== 'Engine.Tests' ? [] : system === 'linux' ? GATES : [OTHER_SYSTEMS]), ...PRIVATE].join('&');
  const absent = project.name === '3DEngine.ImageTests' && system !== 'linux' ? pictureTests(project) : 0;
  return {
    name: `count of ${project.name}, ${system}`, file: 'dotnet', args: ['test', project.file, '--no-build', '--nologo', '--list-tests', '--filter', filter],
    read: text => {
      const count = (text.match(/^ {4}(?:Engine|ThreeDEngine)\.\w/gm) ?? []).length - absent;
      return { count, problem: count === expected ? null : `eng/test-floor.txt gives ${expected || 'no count'} for ${project.name} (${system}), and the project has ${count}` };
    },
  };
}

// The answer of "dotnet test".
function readTests(text) {
  const number = word => Number(new RegExp(`${word}:\\s*(\\d+)`).exec(text)?.[1] ?? 0);
  const skipped = number('Skipped');
  return { count: number('Passed') + number('Failed'), problem: skipped ? `${skipped} tests did not run: ${[...text.matchAll(/^\s*(?:\[.*\]\s*)?(\S.*) \[SKIP\]/gm)].slice(0, 5).map(one => one[1]).join(', ')}` : null };
}

// The parts that run at the same time. Each one is a process of its own, so that what runs one by one inside a process, such as
// the tests of the window, does not hold the others.
function parts(choice) {
  const list = [];
  for (let i = 1; i <= GATE_PARTS; i++)
    list.push({ name: `gates ${i} of ${GATE_PARTS}`, file: 'dotnet', args: ['run', '--no-build', '--project', 'eng/repo-gates', '--', '--root', '.', '--part', `${i}/${GATE_PARTS}`], read: text => ({ count: Number(/(\d+) runs of \d+ checks/.exec(text)?.[1] ?? 0) }) });
  for (const project of choice.projects) {
    // The gates run above, so the test project does not run them a second time.
    const not = project.without.map(name => /\.[A-Z]\w*Tests$/.test(name) ? `FullyQualifiedName!~${name}.` : `FullyQualifiedName!=${name}`);
    not.push(...(project.name === 'Engine.Tests' ? GATES : []), ...PRIVATE);
    const only = (project.only ?? []).map(name => `FullyQualifiedName~${name}`);
    const cuts = project.name === '3DEngine.ImageTests' && !project.without.includes('ThreeDEngine.ImageTests.ResponsiveLayoutTests')
      ? [['a', 'FullyQualifiedName~.ResponsiveLayoutTests.'], ['b', 'FullyQualifiedName!~.ResponsiveLayoutTests.']] : [['', '']];
    for (const [cut, extra] of cuts) {
      const filter = [...(only.length ? [`(${only.join('|')})`] : []), ...not, ...(extra ? [extra] : [])].join('&');
      list.push({ name: `${project.name}${cut && ` ${cut}`}`, file: 'dotnet', args: ['test', project.file, '--no-build', '--nologo', ...(filter ? ['--filter', filter] : [])], read: readTests });
    }
  }
  for (const project of choice.counts)
    list.push(countPart(project, 'linux'), ...(['Engine.Tests', '3DEngine.ImageTests'].includes(project.name) ? [countPart(project, 'other systems')] : []));
  return list;
}

function run(part) {
  return new Promise(resolve => {
    const start = Date.now();
    let text = '';
    const child = spawn(part.file, part.args, { cwd: part.cwd ?? root, env: { ...process.env, DOTNET_CLI_UI_LANGUAGE: 'en', DOTNET_NOLOGO: '1' } });
    child.stdout.on('data', data => { text += data; });
    child.stderr.on('data', data => { text += data; });
    const end = code => {
      const { count, problem } = part.read?.(text) ?? { count: 0 };
      // An empty result is not evidence: a part that ran nothing fails.
      const fault = code !== 0 ? null : part.read && count === 0 ? 'this part ran no test: its filter is wrong' : problem;
      resolve({ name: part.name, passed: code === 0 && !fault, count, fault, seconds: (Date.now() - start) / 1000, text });
    };
    child.on('error', error => { text += String(error); end(1); });
    child.on('close', end);
  });
}

function show(result) {
  console.log(`${result.passed ? 'pass' : 'FAIL'}  ${result.name.padEnd(36)} ${String(result.count).padStart(5)} runs  ${result.seconds.toFixed(0)} s`);
  if (result.passed) return;
  if (result.fault) return console.log(`      ${result.fault}`);
  // The program of the gates prints "pass" or "FAIL" before each check, and a check can take several lines: only the failed ones.
  let failed = false;
  const blocks = result.text.split(/\r?\n/).filter(line => { if (/^(pass|FAIL)  /.test(line)) failed = line.startsWith('FAIL'); return failed; });
  const lines = blocks.length ? blocks : result.text.split(/\r?\n/).filter(line => line.trim());
  console.log(lines.slice(-60).map(line => `      ${line}`).join('\n'));
}

async function runAll(list) {
  const results = await Promise.all(list.map(part => run(part).then(result => { show(result); return result; })));
  return results.every(result => result.passed);
}

async function main(words) {
  const known = ['--all', '--plan', '--files'];
  const files = words.includes('--files') ? words[words.indexOf('--files') + 1] : null;
  if (words.some(word => !known.includes(word) && word !== files) || (words.includes('--files') && files === undefined)) {
    console.error('usage: node eng/quick-check/quick-check.js [--all] [--plan] [--files <path,path>]');
    return 2;
  }
  const start = Date.now();
  const changed = words.includes('--all') ? ['*'] : files !== null ? files.split(',').filter(Boolean) : changedFiles();
  const choice = plan(root, changed);
  if (words.includes('--plan')) { console.log(JSON.stringify({ changed, ...choice, parts: parts(choice).map(part => part.name) }, null, 1)); return 0; }

  const left = choice.projects.reduce((sum, project) => sum + project.without.length, 0);
  console.log(`${changed.length} changed files. Test projects: ${choice.projects.map(project => project.name).join(', ') || 'none, only the gates'}. Slow tests that the change does not touch: ${left}`);
  for (const note of choice.notes) console.log(`note  ${note}`);
  const build = await run({ name: 'build', file: 'dotnet', args: ['build', choice.projects.length ? '3DEngine.sln' : 'eng/repo-gates', '--nologo', '-v', 'q'] });
  show(build);
  const passed = build.passed && await runAll(parts(choice));
  console.log(`${passed ? 'PASS' : 'FAIL'}: the quick check took ${((Date.now() - start) / 1000).toFixed(0)} s on ${os.cpus().length} processors`);
  return passed ? 0 : 1;
}

module.exports = { parts, countPart, readTests, run, runAll };
if (require.main === module) main(process.argv.slice(2)).then(code => { process.exitCode = code; }, error => { console.error(error); process.exitCode = 1; });
