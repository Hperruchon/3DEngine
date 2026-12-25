// Writes the closing lines of a row in all its documents (P0.507, TASK-1222).
//   node eng/lane/close.js <row> <TASK-nnnn> <text file>
// The text file has: the title of the ledger entry, one sentence for the roadmap, optionally one line "| name | state |" for the
// table of docs/fr/ou-on-en-est.md, then the text of the entry. Run it again after a rebase: it replaces its own lines and gives
// the new version. Nothing is written when a place is missing. A test sets LANE_FOLDER, LANE_MAIN and LANE_DATA (see store.js).
'use strict';
const fs = require('fs');
const path = require('path');
const { execFileSync } = require('child_process');

const root = process.env.LANE_FOLDER || path.resolve(__dirname, '..', '..');
const data = process.env.LANE_DATA || path.join(root, 'docs', 'design', 'lane');
const stop = text => { console.error(text); process.exit(1); };
const need = (value, what) => value || stop(`Missing: ${what}. No file is changed.`);
const literal = text => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

const [row, task, textFile] = process.argv.slice(2);
if (!/^[A-Z]\d+\.\d+$/.test(row) || !/^TASK-\d{4}$/.test(task) || !textFile) stop('Use: node eng/lane/close.js <row> <TASK-nnnn> <text file>');

const lines = fs.readFileSync(textFile, 'utf8').replace(/^\uFEFF/, '').replace(/\r\n/g, '\n').trim().split('\n');
const next = () => { while (lines.length && !lines[0].trim()) lines.shift(); return lines.shift(); };
const title = need(next(), 'the title in the text file');
const sentence = need(next(), 'the sentence for the roadmap in the text file').trim().replace(/\.?$/, '.');
while (lines.length && !lines[0].trim()) lines.shift();
const french = lines[0]?.startsWith('|') ? lines.shift() : undefined;
const body = need(lines.join('\n').trim(), 'the text of the entry in the text file');

// Each file is changed with the line end LF, and gets its own line end again.
const changes = [];
function change(file, edit) {
  const full = path.join(root, file);
  need(fs.existsSync(full), file);
  const old = fs.readFileSync(full, 'utf8');
  need(!/^(<<<<<<<|>>>>>>>) /m.test(old), `a solved conflict in ${file}`);
  const text = edit(old.replace(/\r\n/g, '\n'));
  changes.push([full, old.includes('\r\n') ? text.replace(/\n/g, '\r\n') : text]);
}
function replace(text, pattern, by, what) {
  need(pattern.test(text), what);
  return text.replace(pattern, by);
}

const ledgerFile = 'docs/CURRENT-STATE.md';
const main = (process.env.LANE_MAIN
  ? fs.readFileSync(path.join(process.env.LANE_MAIN, 'CURRENT-STATE.md'), 'utf8')
  : execFileSync('git', ['show', `origin/main:${ledgerFile}`], { cwd: root, encoding: 'utf8', maxBuffer: 1 << 28 })).replace(/\r\n/g, '\n');
const onMain = main.match(/^## v\d+\.\d+\b.*$/gm) || [];
const last = need(/^## v(\d+)\.(\d+)/.exec(onMain[onMain.length - 1] || ''), 'an entry in the ledger of origin/main');
const version = `v${last[1]}.${Number(last[2]) + 1}`;

change(ledgerFile, text => {
  // An entry of this task that main does not hold comes from an earlier run.
  const own = new RegExp(`[( ]${task}\\)$`);
  const kept = text.split(/^(?=## v\d)/m).filter(entry => {
    const heading = entry.split('\n')[0];
    return !own.test(heading) || onMain.includes(heading);
  });
  return `${kept.join('').trimEnd()}\n\n## ${version} — ${title} (${row}, ${task})\n\n${body}\n`;
});

change('docs/roadmap.md', text => {
  const parts = text.split(/^(?=## )/m);
  const at = parts.findIndex(part => part.startsWith('## Shipped\n'));
  need(at >= 0, 'the section "Shipped" of docs/roadmap.md');
  const shipped = parts[at].replace(new RegExp(`^- ${literal(row)} — .*\\b${task}\\b.*\n`, 'gm'), '').trimEnd();
  parts[at] = `${shipped}\n- ${row} — ${sentence} ${version}, ${task}.\n\n`;
  let result = parts.join('');
  const mark = `Done at ${version} (${task}).`;
  const cells = new RegExp(`^(\\| ${literal(row)} \\|.*?)(?: Done at v\\d+\\.\\d+ \\(${task}\\)\\.)? (\\|[^|\n]*\\|)$`, 'm');
  // A repair has no line in the plan: its line goes after the last repair of Track 0.
  if (!cells.test(result) && row.startsWith('P0.'))
    result = replace(result, /^## Track 0 (?:(?!^## )[\s\S])*^\| P0\.\d+ \|.*\n/m, found => `${found}| ${row} | ${sentence} Track 0. | 1 |\n`, 'the table of Track 0 in docs/roadmap.md');
  return replace(result, cells, (_, start, end) => `${start} ${mark} ${end}`, `the row ${row} in a table of docs/roadmap.md`);
});

change('docs/fr/ou-on-en-est.md', text => {
  let result = replace(text, /(à la version )v\d+\.\d+/, `$1${version}`, 'the version line of docs/fr/ou-on-en-est.md');
  if (!french) return result;
  const name = new RegExp(`^${literal(french.slice(0, french.indexOf('|', 1) + 1))}.*$`, 'm');
  return name.test(result)
    ? result.replace(name, () => french)
    : replace(result, /^\| Préparation \|.*\n(?:\|.*\n)+/m, table => `${table}${french}\n`, 'the table of docs/fr/ou-on-en-est.md');
});

const taskName = need(fs.readdirSync(path.join(root, 'tasks')).find(name => name.startsWith(`${task}-`)), `the file of ${task} in tasks`);
change(`tasks/${taskName}`, text => {
  const done = replace(text, /^status: .*$/m, 'status: Done', `"status:" in ${taskName}`);
  return replace(done, /(^## Outcome\n+)Status: .*$/m, `$1Status: Done · the commit that closes this task · ${version}`, `"Status:" under "Outcome" in ${taskName}`);
});

// A row of the plan also goes into done.json. lane.js does it, before the other files: if it fails, they do not change.
const planned = ['b', 's'].some(list => {
  const file = path.join(data, `packages-${list}.js`);
  return fs.existsSync(file) && fs.readFileSync(file, 'utf8').includes(`["${row}",`);
});
if (planned) execFileSync('node', [path.join(__dirname, 'lane.js'), 'done', row], { stdio: 'inherit' });
for (const [file, text] of changes) fs.writeFileSync(file, text);
console.log(version);
