'use strict';
// The choice of the quick check (ADR-0290): which checks does a set of changed files need on the PC before a merge?
//
// - A changed file of a project runs each test project that references this project, directly or through another project.
// - A test of the list slow-tests.txt runs only when the change touches one of its paths, or its own source file.
// - A change of documents only runs the gates of the repository only.
// - A file that no rule knows runs each test, with the slow ones. A doubt never removes a test.
//
// GitHub runs each test after each merge, so a wrong choice here is found there.
const fs = require('fs');
const path = require('path');

// The text files that no test project reads, except a test of the list. The gates of the repository read them.
const DOCUMENTS = [/^docs\//, /^tasks\//, /^[^/]+\.md$/, /^\.claude\//, /^LICENSE/, /^\.ignore$/, /^\.gitignore$/];
// The scripts and the pipeline: the tests of the folder Pipeline read them.
const SCRIPTS = [/^eng\//, /^scripts\//, /^\.github\//];

const slashes = text => text.replace(/\\/g, '/');

function projects(root) {
  const found = new Map();
  (function walk(folder) {
    for (const entry of fs.readdirSync(path.join(root, folder), { withFileTypes: true })) {
      const name = folder ? `${folder}/${entry.name}` : entry.name;
      if (entry.isDirectory()) {
        if (!/^(bin|obj|node_modules|\.git|\.claude|\.vs)$/.test(entry.name)) walk(name);
      } else if (entry.name.endsWith('.csproj')) {
        const text = fs.readFileSync(path.join(root, name), 'utf8');
        const near = [...text.matchAll(/<(ProjectReference|Compile|Content|None|EmbeddedResource)\s[^>]*Include="([^"]+)"/g)]
          .map(m => ({ kind: m[1], to: path.posix.normalize(`${folder || '.'}/${slashes(m[2])}`) }));
        found.set(name, {
          name, folder,
          references: near.filter(n => n.kind === 'ProjectReference').map(n => n.to),
          // A file of another folder that this project compiles or copies: a change of it changes this project too.
          links: near.filter(n => n.kind !== 'ProjectReference' && n.to.replace(/^\.\//, '').split('/')[0] !== folder.split('/')[0])
            .map(n => n.to.replace(/^\.\//, '')),
          test: /Microsoft\.NET\.Test\.Sdk/.test(text),
        });
      }
    }
  })('');
  return found;
}

function matches(pattern, file) {
  if (!pattern.includes('*')) return pattern === file;
  const expression = pattern.split('**').map(part => part.split('*')
    .map(text => text.replace(/[.+?^${}()|[\]\\]/g, '\\$&')).join('[^/]*')).join('.*');
  return new RegExp(`^${expression}$`).test(file);
}

function slowTests(root) {
  const groups = {}, tests = [];
  for (const raw of fs.readFileSync(path.join(root, 'eng/quick-check/slow-tests.txt'), 'utf8').split(/\r?\n/)) {
    const line = raw.replace(/#.*$/, '').trim();
    if (!line) continue;
    const [name, paths] = line.split('|').map(part => part.trim());
    if (!paths) throw new Error(`slow-tests.txt: no path in "${line}"`);
    const list = paths.split(/\s+/).flatMap(one => {
      if (!one.startsWith('@')) return [one];
      if (!groups[one]) throw new Error(`slow-tests.txt: the group ${one} is not written before its use`);
      return groups[one];
    });
    if (name.startsWith('@')) groups[name] = list;
    else tests.push({ name, paths: list, project: name.startsWith('ThreeDEngine.ImageTests.') ? '3DEngine.ImageTests' : 'Engine.Tests' });
  }
  return tests;
}

// "changed" holds paths from the root, with "/". The result: { all, projects: [{ name, without: [test] }], notes }.
function plan(root, changed) {
  const graph = projects(root), notes = [];
  const byFolder = [...graph.values()].filter(p => p.folder).sort((a, b) => b.folder.length - a.folder.length);
  const touched = new Set(), code = [];
  let all = false, scripts = false;
  for (const file of changed) {
    const own = byFolder.find(p => file.startsWith(`${p.folder}/`));
    const linked = byFolder.filter(p => p !== own && p.links.some(link => matches(link, file)));
    for (const project of linked) touched.add(project.name);
    if (own) { touched.add(own.name); code.push(file); }
    else if (DOCUMENTS.some(rule => rule.test(file))) continue;
    else if (SCRIPTS.some(rule => rule.test(file))) scripts = true;
    else { all = true; if (file !== '*') notes.push(`${file}: no rule knows this file, so each test runs`); }
  }

  for (let grew = true; grew;) {
    grew = false;
    for (const project of graph.values())
      if (!touched.has(project.name) && project.references.some(reference => touched.has(reference))) { touched.add(project.name); grew = true; }
  }

  const slow = slowTests(root);
  const near = test => all || changed.some(file => test.paths.some(one => file === one || file.startsWith(one.endsWith('/') ? one : `${one}/`))
    || file.endsWith(`/${test.name.split('.').slice(-2).find(part => part.endsWith('Tests'))}.cs`));
  const chosen = [];
  for (const project of [...graph.values()].filter(p => p.test).sort((a, b) => a.name.localeCompare(b.name))) {
    const name = path.posix.basename(project.name, '.csproj');
    const mine = slow.filter(test => test.project === name);
    const needed = mine.filter(near).map(test => test.name);
    if (all || touched.has(project.name)) chosen.push({ name, file: project.name, without: mine.filter(test => !near(test)).map(test => test.name), with: needed });
    // No code of the project changed: only the tests that read the changed scripts or documents.
    else if (name === 'Engine.Tests' && (scripts || needed.length))
      chosen.push({ name, file: project.name, only: [...(scripts ? ['Engine.Tests.Pipeline.'] : []), ...needed], without: mine.filter(test => !near(test)).map(test => test.name), with: needed });
  }

  const phone = code.filter(file => /^3DEngine\.Android\//.test(file));
  if (phone.length) notes.push('the change touches the phone, and no test of the PC covers it: read the job "Start the APK on the emulator" after the merge');
  return { all, projects: chosen, notes };
}

module.exports = { plan, projects, slowTests, matches };
