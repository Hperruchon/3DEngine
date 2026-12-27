'use strict';
// Compares the test methods of the source with a run, and with those of main (ADR-0886). No number is kept by hand.
//
//   node eng/count-tests.js ran <folder of the .trx files>   each test method of the source ran, on this system of the pipeline
//   node eng/count-tests.js gone <base> [head]               each test method of the base is there, or a task file says that it left
//
// The quick check of the PC calls the same two functions. Exit code 0: correct. 1: a method is missing, by its name. 2: a wrong argument.
const { execFileSync } = require('child_process');
const fs = require('fs');
const path = require('path');
const { projects } = require('./quick-check/plan.js');

// The tests that a run may leave out, each with its reason.
// The program eng/repo-gates runs these gates in another job, and in another part of the quick check (ADR-0290).
const GATES = ['(FullyQualifiedName!~.Governance.|FullyQualifiedName!~GateTests.)', 'FullyQualifiedName!~.DiagnosticsRegistryGateTests.'];
// The files of the repository are the same on each system, so Linux alone reads them (ADR-0275, Design.Tests/OneSystem.cs).
const OTHER_SYSTEMS = ['FullyQualifiedName!~.Governance.', 'FullyQualifiedName!~.DiagnosticsRegistryGateTests.'];
// These tests need files of the owner that are not in the repository. QuickCheckTests compares this list with the attribute.
const PRIVATE = ['Assembly.RobotPartsProbeTests.Each_Robot_File_And_Each_Pair_Gives_Its_Measure', 'Assembly.SixpackScenarioTests.The_Sixpack_From_Start_To_End',
  'Http.AgentForkTests.The_Replay_Of_The_Sixpack_With_40_Commands_Is_Under_The_Limit', 'Scenarios.ScenarioHarnessTests.The_Sixpack_Meets_Each_Criterion']
  .map(name => `FullyQualifiedName!=Design.Tests.${name}`);
// The pipeline has a Vulkan driver on Linux only (ADR-0025).
const PICTURE = 'VulkanImageFact';

// The test methods of one C# text: the full name, the attribute, and the text of the method for the search of a rename.
function methodsOf(text) {
  // The comments and the strings become spaces. A string inside a hole of a string can leave a brace, so the indentation gives the class, not the braces.
  const code = text.replace(/\/\/[^\n]*|\/\*[\s\S]*?\*\/|("{3,})[\s\S]*?\1|\$?@\$?"(?:[^"]|"")*"|"(?:\\.|[^"\\\n])*"|'(?:\\[^\n']+|\\'|[^'\\\n])'/g, part => ' '.repeat(part.length));
  const found = [];
  let space = '', classes = [];
  for (const token of code.matchAll(/^namespace\s+([\w.]+)|^( *)(?:\w+ )*(?:class|struct|record) (\w+)|^( *)\[\s*(?:\w+\.)*(\w*(?:Fact|Theory))\s*[\](,]/gm)) {
    const indent = (token[2] ?? token[4] ?? '').length;
    classes = classes.filter(one => one.indent < indent);
    if (token[1]) space = token[1];
    else if (token[3]) classes.push({ indent, name: token[3] });
    else {
      const head = /\b(?:void|Task|ValueTask)\s+(\w+)\s*\(/g;
      head.lastIndex = token.index;
      const method = head.exec(code);
      if (method) found.push({ name: [space, ...classes.map(one => one.name), method[1]].join('.'), attribute: token[5], body: bodyAt(text, code, head.lastIndex - 1) });
    }
  }
  return found;
}

function bodyAt(text, code, start) {
  let depth = 0, arrow = false, end = start;
  for (; end < code.length; end++) {
    const c = code[end];
    if ('({['.includes(c)) depth++;
    else if (')}]'.includes(c)) { if (--depth === 0 && c === '}' && !arrow) break; }
    else if (depth === 0 && c === ';') break;
    else if (depth === 0 && c === '=' && code[end + 1] === '>') arrow = true;
  }
  return text.slice(start, end).replace(/\s+/g, '');
}

// The test methods of each test project in the folder, by the name of the project.
function sourceMethods(root) {
  const all = new Map();
  for (const project of [...projects(root).values()].filter(one => one.test)) {
    const folder = path.join(root, path.posix.dirname(project.name));
    const files = fs.readdirSync(folder, { recursive: true }).map(String).filter(file => file.endsWith('.cs') && !/^(bin|obj)[\\/]/.test(file));
    all.set(path.posix.basename(project.name, '.csproj'), files.flatMap(file => methodsOf(fs.readFileSync(path.join(folder, file), 'utf8'))));
  }
  return all;
}

// The answer of a filter of `dotnet test` for one name. shortcut: only the forms that these programs write; another form stops here.
function selects(filter, name) {
  return !filter || filter.split('&').every(group => group.replace(/^\(|\)$/g, '').split('|').some(term => {
    const [, sign, value] = /^FullyQualifiedName(!?[~=])(.+)$/.exec(term) ?? (() => { throw new Error(`this program does not know the filter ${term}`); })();
    const [a, b] = [name.toLowerCase(), value.toLowerCase()];
    return (sign.endsWith('~') ? a.includes(b) : a === b) !== sign.startsWith('!');
  }));
}

// The problems of a run. files: the texts of the .trx files. expected: the methods that must run, by project. known: each method of the source.
function notRun(files, expected, known, mayskip = () => false) {
  const problems = [], results = new Map(), ids = new Set();
  for (const text of files) {
    const outcomes = new Map([...text.matchAll(/<UnitTestResult\b[^>]*/g)].map(([tag]) => [/\btestId="([^"]*)"/.exec(tag)?.[1], /\boutcome="([^"]*)"/.exec(tag)?.[1]]));
    for (const [, id, body] of text.matchAll(/<UnitTest\b[^>]*\bid="([^"]*)"[^>]*>([\s\S]*?)<\/UnitTest>/g)) {
      const name = ['className', 'name'].map(word => new RegExp(`<TestMethod\\b[^>]*\\b${word}="([^"]*)"`).exec(body)?.[1]).join('.').replace(/\+/g, '.');
      if (ids.has(id)) problems.push(`two result files hold ${name}`);
      ids.add(id);
      results.set(name, (results.get(name) ?? true) && (outcomes.get(id) ?? 'NotExecuted') !== 'NotExecuted');
    }
  }
  const names = new Set(known.map(method => method.name));
  for (const name of results.keys())
    if (!names.has(name)) problems.push(`${name} is in the results, and the source of the test projects does not hold it`);
  for (const [project, methods] of expected) {
    if (methods.length === 0 || methods.every(method => !results.has(method.name))) problems.push(`${project} ran no test`);
    else for (const method of methods)
      if (!results.get(method.name) && !(results.has(method.name) && mayskip(method))) problems.push(`${method.name} did not run`);
  }
  return problems;
}

const trxTexts = folder => fs.existsSync(folder)
  ? fs.readdirSync(folder, { recursive: true }).map(String).filter(file => file.endsWith('.trx')).map(file => fs.readFileSync(path.join(folder, file), 'utf8')) : [];

// The run of the pipeline: each test project, with the reasoned lists above.
function ran(root, folder, linux = process.platform === 'linux') {
  const source = sourceMethods(root);
  const filter = [...(linux ? GATES : OTHER_SYSTEMS), ...PRIVATE].join('&');
  const expected = new Map([...source].map(([project, methods]) => [project, methods.filter(method => selects(filter, method.name))]));
  return notRun(trxTexts(folder), expected, [...source.values()].flat(), method => !linux && method.attribute === PICTURE);
}

// The deepest scope of the list that holds the name.
const scopeOf = (name, scopes) => scopes.filter(scope => name.startsWith(`${scope}.`)).sort((a, b) => b.length - a.length)[0];
const countBy = (names, scopes) => names.reduce((sums, name) => { const scope = scopeOf(name, scopes); return sums.set(scope, (sums.get(scope) ?? 0) + 1); }, new Map());

// The line of the task file: by class, and by folder when there are more than six classes.
function lineFor(names) {
  const up = scope => scope.slice(0, scope.lastIndexOf('.'));
  const depth = scope => scope.split('.').length;
  let scopes = [...new Set(names.map(up))];
  while (scopes.length > 6) {
    const deepest = Math.max(...scopes.map(depth));
    scopes = [...new Set(scopes.map(scope => depth(scope) === deepest ? up(scope) : scope))];
  }
  return `removed-tests: [${[...countBy(names, scopes)].map(([scope, count]) => `${scope} ${count}`).sort().join(', ')}]`;
}

// The field "removed-tests" of a task file: [scope, count] for each entry.
function declared(text) {
  const front = /^---\r?\n([\s\S]*?)\r?\n---/.exec(text)?.[1] ?? '';
  return [...(/^removed-tests:\s*\[(.*)\]/m.exec(front)?.[1] ?? '').matchAll(/([\w.]+)\s+(\d+)/g)].map(([, scope, count]) => [scope, Number(count)]);
}

// The problems of a change. pairs: the text of each changed file before and after. exact: a declared number must be the true one.
function vanished(pairs, exact) {
  const before = pairs.flatMap(pair => methodsOf(pair.old)), after = pairs.flatMap(pair => methodsOf(pair.new));
  const names = list => new Set(list.map(method => method.name));
  const [was, is] = [names(before), names(after)];
  const added = after.filter(method => !was.has(method.name));
  const tail = name => name.split('.').slice(-2).join('.');
  // A rename or a move is not a removal: a new method has the same text, or the same class and method in another folder.
  const gone = [...new Set(before.filter(method => {
    if (is.has(method.name)) return false;
    const twin = added.findIndex(one => one.body === method.body || tail(one.name) === tail(method.name));
    if (twin >= 0) added.splice(twin, 1);
    return twin < 0;
  }).map(method => method.name))];

  // A deleted task file takes back no declaration: its tests left in an earlier change.
  const told = new Map();
  for (const pair of pairs.filter(one => one.new))
    for (const [sign, text] of [[1, pair.new], [-1, pair.old]])
      for (const [scope, count] of declared(text)) told.set(scope, (told.get(scope) ?? 0) + sign * count);
  const found = countBy(gone, [...told.keys()]);
  const wrong = [...new Set([...told.keys(), ...found.keys()])].filter(scope => {
    const [real, said] = [found.get(scope) ?? 0, told.get(scope) ?? 0];
    return real > said || (exact && real < said);
  });
  if (wrong.length === 0) return [];
  return [
    ...gone.filter(name => wrong.includes(scopeOf(name, [...told.keys()]))).map(name => `${name} disappeared`),
    gone.length ? `If this is a decision, put this line in the front matter of the task file: ${lineFor(gone)}` : 'No test disappeared: remove the field removed-tests of the task file',
  ];
}

// The change from the base to the head, or to the files of the folder. One diff with the whole context gives both texts of each file.
function gone(root, base, head) {
  const git = (...words) => execFileSync('git', words, { cwd: root, encoding: 'utf8', maxBuffer: 1 << 30 });
  const diff = git('diff', '--no-renames', '--no-ext-diff', '--no-textconv', '--no-color', '-U9999999', base, ...(head ? [head] : []), '--', '*.cs', 'tasks/*.md');
  const pairs = diff.split(/^diff --git .*\n/m).slice(1).map(file => {
    const lines = file.slice(file.search(/^@@/m)).split('\n').slice(1);
    const side = sign => lines.filter(line => line[0] === ' ' || line[0] === sign).map(line => line.slice(1)).join('\n');
    return { old: side('-'), new: side('+') };
  });
  if (!head)
    for (const file of git('ls-files', '--others', '--exclude-standard', '-z', '--', '*.cs', 'tasks/*.md').split('\0').filter(Boolean))
      pairs.push({ old: '', new: fs.readFileSync(path.join(root, file), 'utf8') });
  return vanished(pairs, !head);
}

// At most 20 names: a class that is not discovered can hold hundreds.
const short = problems => problems.length > 21 ? [...problems.slice(0, 20), `and ${problems.length - 21} more`, problems.at(-1)] : problems;

module.exports = { GATES, PRIVATE, methodsOf, sourceMethods, selects, notRun, trxTexts, vanished, gone, short };
if (require.main === module) {
  const [what, first, second] = process.argv.slice(2);
  const root = process.cwd();
  if (!first || !['ran', 'gone'].includes(what)) {
    console.error('usage: node eng/count-tests.js ran <folder of the .trx files> | gone <base> [head]');
    process.exitCode = 2;
  } else {
    const problems = what === 'ran' ? ran(root, first) : gone(root, first, second);
    for (const problem of short(problems)) console.log(`::error title=Tests::${problem}`);
    if (problems.length === 0) console.log(what === 'ran' ? 'Each test method of the source ran.' : 'No test method disappeared without a word in a task file.');
    process.exitCode = problems.length ? 1 : 0;
  }
}
