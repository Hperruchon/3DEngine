// The rename of the row P0.286 (ADR-0294, TASK-0654; docs/design/registry.md, section 2.1 gives the names). It leaves the
// repository in the last merge of the row. A second run changes nothing.
//
//   node eng/rename/rename.js              renames: moves the files, then changes the names in each text file of Git
//   node eng/rename/rename.js --check      lists each old name that stays outside the permitted places; exit code 1 when one stays
//   node eng/rename/rename.js --writes     prints the gate files of the write set, with the old and the new path of each one
//   node eng/rename/rename.js --binaries   after the build: compares the NuGet cache and the built folders with nuget/ and THIRD-PARTY-NOTICES.md
//   node eng/rename/rename.js --same <commit>   shows that each file is equal to the file of the commit after the change of the names
//
// The rename needs the two new native packages in nuget/. When one is absent, the script stops before the first change and
// gives the commands.
const fs = require('fs');
const path = require('path');
const zlib = require('zlib');
const crypto = require('crypto');
const { execFileSync } = require('child_process');

const root = path.resolve(__dirname, '..', '..');
const git = (...args) => execFileSync('git', ['-c', 'core.quotepath=off', ...args], { cwd: root, encoding: 'utf8', maxBuffer: 1 << 29 });
const at = file => path.join(root, file);
const list = () => git('ls-files', '-z').split('\0').filter(file => file && fs.existsSync(at(file)));

// ---- The names -------------------------------------------------------------------------------------------------------------

const PROJECTS = {
  '3DEngine.ImageTests': 'Client.App.Tests',
  '3DEngine.VisionTests': 'Client.OpenCv.Tests',
  '3DEngine.Tests': 'Client.Core.Tests',
  '3DEngine.Core': 'Client.Core',
  '3DEngine.Vulkan': 'Client.Vulkan',
  '3DEngine.App': 'Client.App',
  '3DEngine.Android': 'Client.Android',
};
const NAMESPACES = {
  'ThreeDEngine.ImageTests': 'Client.App.Tests',
  'ThreeDEngine.VisionTests': 'Client.OpenCv.Tests',
  'ThreeDEngine.Tests': 'Client.Core.Tests',
  'ThreeDEngine.Core': 'Client.Core',
  'ThreeDEngine.Vulkan': 'Client.Vulkan',
  'ThreeDEngine.Android': 'Client.Android',
};
// A part of a longer name changes too: EngineHostStopTests, AddEngineSurface. The longer name comes first.
const TYPES = [
  ['NativeThreeDEngine', 'SessionScreen'],
  ['DesktopEngineHost', 'DesktopHost'],
  ['DesktopUi', 'WindowUi'],
  ['ServerEngine', 'ServerDesign'],
  ['EngineWait', 'ScreenWait'],
  ['EngineHosting', 'DesignHosting'],
  ['EngineHost', 'DesignHost'],
  ['EngineKit', 'DesignKit'],
  ['EngineSurface', 'DesignSurface'],
  ['EngineDebtTests', 'DesignDebtTests'],
  ['EngineSourceProjects', 'DesignSourceProjects'],
  ['EnumerateEngineSources', 'EnumerateDesignSources'],
  ['EngineProjects', 'DesignProjects'],
  ['HeadlessClients', 'HeadlessHosts'],
];

const escape = text => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
const L = '(?<![A-Za-z0-9_])';       // no letter before the name
const R = '(?![A-Za-z0-9_])';        // no letter after the name
const alternatives = table => Object.keys(table).map(escape).join('|');

// The native packages. A name with a version is the name of a file that existed: it is history, and it stays.
const VERSION = '(?!\\.[0-9])';
// The package of Manifold keeps its old name until GitHub has built it with the new name (TASK-0654). The namespace has the same
// text, with a semicolon or a type after it, and it changes.
const WAITS = 'Geometry\\.Manifold\\.Native(?![;A-Za-z0-9_]|\\.[A-Za-z])';

const RULES = [
  [new RegExp(`${L}Engine\\.Native\\.DearImGui${VERSION}`, 'g'), 'Client.Native.DearImGui'],
  [new RegExp(`(?:${L}|(?<=\\\\[nrt0]|%0A))Engine(\\\\*\\.)(?!${WAITS}|Native\\.DearImGui\\.[0-9])(?=[A-Z*(])`, 'g'), 'Design$1'],
  [/(?<=["'`])Engine\.(?=["'`])/g, 'Design.'],
  [/(?<=namespace )Engine(?=;)/g, 'Design'],
  [/(?<![A-Za-z0-9_])engine\.tests(?![A-Za-z0-9_])/g, 'design.tests'],
  [new RegExp(`${L}Engine_(?=(?:Core|Contracts|Tests)(?:_|\\b))`, 'g'), 'Design_'],
  [/(?<=_)Engine_(?=(?:Core|Contracts|Tests|Project|Source|Sources|Assembly)(?:_|\b))/g, 'Design_'],

  [new RegExp(`${L}(${alternatives(PROJECTS)})${R}`, 'g'), (all, name) => PROJECTS[name]],
  [/(?<![A-Za-z0-9_])3dengine\.tests(?![A-Za-z0-9_])/g, 'client.core.tests'],
  [new RegExp(`${L}3DEngine(\\\\\\.|%2E)(Core|Vulkan|App|Android)${R}`, 'g'), 'Client$1$2'],
  [new RegExp(`${L}3DEngine\\.\\*`, 'g'), 'Client.*'],
  [/3DEngine\.Vulka\?/g, 'Client.Vulka?'],
  [/(?<=["'`])3DEngine\.(?=["'`])/g, 'Client.'],
  // The project of the desktop: its files, its folder and its built program.
  [new RegExp(`${L}3DEngine\\.(csproj|dll|exe|pdb|deps\\.json|runtimeconfig\\.json)${R}`, 'g'), 'Client.Desktop.$1'],
  [/(?<![A-Za-z0-9_/\\>)-])3DEngine(?=[/\\](?!assets|unsaved|projects|[0-9]))/g, 'Client.Desktop'],
  [/(?<=(?:^|[^A-Za-z0-9_.])\.\.?[/\\]|\]\()3DEngine(?=[/\\])/gm, 'Client.Desktop'],
  [/(?<=--project )3DEngine(?![A-Za-z0-9_.])/g, 'Client.Desktop'],
  [/(?<=")3DEngine(?=\/1\.0\.0")/g, 'Client.Desktop'],
  // The name of the project in a sentence. The name of the app has no accents of code, except the name of the shortcut.
  [/(?<=`)(?<!shortcut `)3DEngine(?=`(?! devient))/g, 'Client.Desktop'],
  [/(?<=\bhost )3DEngine(?![A-Za-z0-9_.:])/g, 'Client.Desktop'],
  // In a list of projects, and as a command.
  [/(?<=(?:Engine|Design|Client)\.[A-Za-z.]+, )3DEngine(?![A-Za-z0-9_.:\/\\])/g, 'Client.Desktop'],
  [/(?<![A-Za-z0-9_.\/\\])3DEngine(?=, (?:3DEngine|Engine|Design|Client)\.[A-Z])/g, 'Client.Desktop'],
  [/(?<![A-Za-z0-9_.\/\\])3DEngine(?= --[a-z])/g, 'Client.Desktop'],

  [new RegExp(`${L}(${alternatives(NAMESPACES)})${R}`, 'g'), (all, name) => NAMESPACES[name]],
  [new RegExp(`${L}ThreeDEngine(?=\\.\\*|\\.[A-Z])(?!\\.Desktop)`, 'g'), 'Client'],
  [/(?<=namespace )ThreeDEngine(?=;)/g, 'Client'],
  [new RegExp(`${L}ThreeDEngine_Core(?=_)`, 'g'), 'Client_Core'],
  [/(?<=["'`])ThreeDEngine\.(?=["'`])/g, 'Client.'],

  // In a text that is not code. The function desktopNamespace changes the code.
  [/ThreeDEngine\.Desktop(?:\.(\w+))?/g, (all, name) => name ? `${typesOfTheHost().has(name) ? 'Client.Desktop' : 'Client.App'}.${name}` : 'Client.App'],

  ...TYPES.map(([old, name]) => [new RegExp(old, 'g'), name]),

  // The programs.
  [/(?:(?<![A-Za-z0-9_])|(?<=\\n))engine-api-http/g, 'design-api-http'],
  [/(?<![A-Za-z0-9_])engine\.(?=dll|exe)/g, 'design.'],
  [/(?<=(?:^|["'`>$(]|  |\): ) *)engine (?=(?:apply|query|asset|export|help|step)(?![A-Za-z]))/g, 'design '],
  // The command goes on in the next line.
  [/(?<=`)engine(?=\r?$)/g, 'design'],
  [/<AssemblyName>engine<\/AssemblyName>/g, '<AssemblyName>design</AssemblyName>'],

  // The settings.
  [/(?<![A-Za-z0-9_])Engine:(?=AssetFolder|DocumentFolder)/g, 'Design:'],
];

// ---- The permitted places --------------------------------------------------------------------------------------------------

// Files that hold an old name for a reason. The gate "no old name" (ProjectNamesGateTests) has the same list.
const PERMITTED = [
  /^eng\/rename\//,
  /^eng\/write-set-check\/ProjectNames\.cs$/,                    // the two names, until the last merge
  /\/Governance\/ProjectNamesGateTests\.cs$/,                    // the patterns of the gate
  /^docs\/adr\/0294-/,                                          // the decision
  /^tasks\/TASK-0654-/,                                         // the task
  /^testdata\//, /^nuget\//,                                    // the old projects of a person, and the packages
];
// The table of the names in the plan, and each line of the plan on the row itself.
function permittedLines(file, lines) {
  const kept = new Set();
  if (!file.startsWith('docs/design/') && file !== 'docs/roadmap.md') return kept;
  let table = false;
  lines.forEach((line, i) => {
    if (file === 'docs/design/registry.md' && line.startsWith('#')) table = line.startsWith('### 2.1 ');
    // The review of the plan quotes the names of today in its remarks on the rename.
    if (file === 'docs/design/review-2026-12-24.md' && line.startsWith('#')) table = /P0\.286|[Ss]ection 2\.1|trap 1/.test(line);
    if (table || line.includes('P0.286')) kept.add(i);
  });
  return kept;
}

const DECISION = 'docs/adr/0294-names-that-say-what-is-done.md';
const isPermitted = file => PERMITTED.some(rule => rule.test(file));
const isText = bytes => !bytes.subarray(0, 8000).includes(0);

// ---- The move of a path ----------------------------------------------------------------------------------------------------

const FILES = { '3DEngine.Vulkan/Utils.cs': 'Client.Vulkan/SwapChainSupport.cs' };
function movedPath(file) {
  if (FILES[file]) return FILES[file];
  if (isPermitted(file) || file.startsWith('docs/') || file.startsWith('tasks/')) return file;
  const parts = file.split('/').map((part, i, all) => {
    if (i === 0 && all.length > 1 && part === '3DEngine') return 'Client.Desktop';
    if (part === '3DEngine.csproj') return 'Client.Desktop.csproj';
    if (part === '3DEngine.sln') return part;
    let name = part;
    for (const [old, next] of Object.entries(PROJECTS)) if (name === old || name.startsWith(old + '.')) return next + name.slice(old.length);
    if (name.startsWith('Engine.')) name = 'Design.' + name.slice(7);
    for (const [old, next] of TYPES) name = name.split(old).join(next);
    return name;
  });
  return parts.join('/');
}

// ---- The change of a text --------------------------------------------------------------------------------------------------

const HOST = 'Client.Desktop/';
const APP = 'Client.App/';
let hostTypes = null;
function typesOfTheHost() {
  if (hostTypes) return hostTypes;
  hostTypes = new Set();
  for (const file of list().filter(one => /^(3DEngine|Client\.Desktop)\/[^/]*\.cs$/.test(one)))
    for (const [, name] of fs.readFileSync(at(file), 'utf8').matchAll(/^\s*(?:public |internal |sealed |static |partial |abstract )*(?:class|record|struct|enum|interface) (\w+)/gm)) hostTypes.add(name);
  // The name of today of a type that has its new name already, for --same.
  for (const name of [...hostTypes]) hostTypes.add(TYPES.reduce((out, [old, next]) => out.split(next).join(old), name));
  return hostTypes;
}

// The namespace ThreeDEngine.Desktop had the types of two projects. The place of a type gives its new namespace.
function desktopNamespace(file, text) {
  const eol = text.includes('\r\n') ? '\r\n' : '\n';
  if (!text.includes('ThreeDEngine.Desktop')) return text;
  if (file.startsWith(HOST)) {
    const first = !/^using Client\.App;/m.test(text) && /^namespace ThreeDEngine\.Desktop;/m.test(text);
    text = text.replace(/ThreeDEngine\.Desktop\.Ui/g, 'Client.App.Ui').replace(/(?<![\w./"])Ui\.(?=[A-Z]\w*\.)/g, 'Client.App.Ui.');
    if (first) {
      text = /^using /m.test(text)
        ? text.replace(/^using /m, `using Client.App;${eol}using `)
        : text.replace(/^namespace ThreeDEngine\.Desktop;/m, `using Client.App;${eol}${eol}namespace ThreeDEngine.Desktop;`);
    }
    return text.replace(/using ThreeDEngine\.Desktop;/g, 'using Client.App;').replace(/ThreeDEngine\.Desktop/g, 'Client.Desktop');
  }
  const types = [...typesOfTheHost()].flatMap(name => [name, TYPES.reduce((out, [old, next]) => out.split(old).join(next), name)]);
  const usesHost = !file.startsWith(APP) && !file.startsWith('Client.Android/') && file.endsWith('.cs') && new RegExp(`\\b(?:${types.join('|')})\\b`).test(text);
  text = text.replace(/ThreeDEngine\.Desktop\.(\w+)/g, (all, name) => `${!file.startsWith(APP) && types.includes(name) ? 'Client.Desktop' : 'Client.App'}.${name}`);
  return text
    .replace(/using ThreeDEngine\.Desktop;/g, usesHost ? `using Client.App;${eol}using Client.Desktop;` : 'using Client.App;')
    .replace(/ThreeDEngine\.Desktop/g, 'Client.App');
}

function rename(file, text) {
  if (/\.(cs|csproj)$/.test(file)) text = desktopNamespace(file, text);
  if (/^(Client|3DEngine)\.Vulkan\/|^THIRD-PARTY-NOTICES\.md$/.test(file)) text = text.replace(/\bUtils\b/g, 'SwapChainSupport');
  const lines = text.split('\n');
  const kept = permittedLines(file, lines);
  // Each rule reads one line, so a permitted line stays as it is.
  return lines.map((line, i) => kept.has(i) ? line : RULES.reduce((out, [rule, next]) => out.replace(rule, next), line)).join('\n');
}

// ---- The changes that are not a name ---------------------------------------------------------------------------------------

// [file, old text, new text]. The new text already there is no error, so a second run changes nothing.
const EDITS = [
  ['Client.App/Client.App.csproj', '<InternalsVisibleTo Include="3DEngine" />', '<InternalsVisibleTo Include="Client.Desktop" />'],
  ['3DEngine.sln', '= "3DEngine", "Client.Desktop', '= "Client.Desktop", "Client.Desktop'],
  ['Design.Tests/Governance/DependencyDirectionGateTests.cs', 'HostsThatDraw = ["3DEngine", ', 'HostsThatDraw = ["Client.Desktop", '],
  ['Design.Tests/Governance/DependencyDirectionGateTests.cs', '<AssemblyName>engine</AssemblyName>', '<AssemblyName>design</AssemblyName>'],
  ['Design.Tests/Hosting/DispatchSurfaceGateTests.cs', '["3DEngine", "Client.Android", "BookcaseCompare", "Design.Api.Http", "Design.Api.Http.Server", "Design.Cli", "ScenarioRun"]',
    '["BookcaseCompare", "Client.Android", "Client.Desktop", "Design.Api.Http", "Design.Api.Http.Server", "Design.Cli", "ScenarioRun"]'],
  ['Design.Tests/EventSinkContractTests.cs', '["3DEngine"] = ', '["Client.Desktop"] = '],
  ['Design.Tests/EventSinkContractTests.cs', '.Name == "engine"', '.Name == "design"'],
  ['Design.Tests/Pipeline/WindowsFolderTests.cs', 'Path("3DEngine", "Client.Desktop.csproj")', 'Path("Client.Desktop", "Client.Desktop.csproj")'],
  ['Client.App.Tests/BuildOutputRuntimeTests.cs', 'Path.Combine(root, "3DEngine", relative)', 'Path.Combine(root, "Client.Desktop", relative)'],
  ['eng/windows-folder/make-windows-folder.js', "path.join(root, '3DEngine', 'Client.Desktop.csproj')", "path.join(root, 'Client.Desktop', 'Client.Desktop.csproj')"],
  ['eng/quick-check/readers.txt', '| 3DEngine Client.Android', '| Client.Desktop Client.Android'],
  ['eng/quick-check/readers.txt', 'BuildOutputRuntimeTests | 3DEngine', 'BuildOutputRuntimeTests | Client.Desktop'],
  ['eng/quick-check/slow-tests.txt', 'Client.App 3DEngine Client.Core', 'Client.App Client.Desktop Client.Core'],
  ['eng/quick-check/quick-check.js', '(?:Engine|ThreeDEngine)\\.', '(?:Design|Client)\\.'],
  [DECISION, 'enforced-by: Design.Tests/Governance/WriteSetJudgeTests.cs', 'enforced-by: Design.Tests/Governance/ProjectNamesGateTests.cs'],
  // The windows folder: the shortcut and the folder have the name of the app, and the program has the name of its project.
  ['eng/windows-folder/check-windows-folder.js', "const PROGRAM = '3DEngine';", "const NAME = '3DEngine';\nconst PROGRAM = 'Client.Desktop';"],
  ['eng/windows-folder/check-windows-folder.js', 'const SHORTCUT = `${PROGRAM}.lnk`;', 'const SHORTCUT = `${NAME}.lnk`;'],
  ['eng/windows-folder/check-windows-folder.js', 'const LIST = `${PROGRAM}.files.json`;', 'const LIST = `${NAME}.files.json`;'],
  ['eng/windows-folder/check-windows-folder.js', 'writeList, PROGRAM, SHORTCUT', 'writeList, NAME, PROGRAM, SHORTCUT'],
  ['eng/windows-folder/make-windows-folder.js', 'writeList, PROGRAM, SHORTCUT', 'writeList, NAME, PROGRAM, SHORTCUT'],
  ['eng/windows-folder/make-windows-folder.js', "path.join(root, 'artifacts', PROGRAM)", "path.join(root, 'artifacts', NAME)"],
  ['docs/INDEX.md', 'Manifold 3.5.2.2 and the native cimgui of Android 1.91.6.1', 'Manifold 3.5.2.2 and the native cimgui of Android 1.91.6.2'],
  // One word for one thing: a program that listens to the events is a subscriber.
  ['Design.Api.Http/DesignHost.cs', 'the count of the clients that listen to the event stream of the surface now.', 'the count of the subscribers to the event stream of the surface now.'],
  ['Design.Api.Http/DesignHost.cs', 'A subscription of Subscribe is not a client, so', 'A subscription of Subscribe is not in the count, so'],
  ['Client.App/ISessionHost.cs', 'the count of the clients that listen to the event stream of the surface now', 'the count of the subscribers to the event stream of the surface now'],
  ['Design.Tests/Governance/DependencyDirectionGateTests.cs', 'so it is a headless client with the rules of a client.', 'so it is a headless host with the rules of a host.'],
  ['docs/glossary.md', 'The code, the folders and the documents keep "3DEngine" until the owner orders the change.', 'The window, the data folders and the exported files keep "3DEngine" until the owner orders the change. The projects have no name of the app (ADR-0294).'],
  ['docs/glossary.md', '| **the two kernels** |', '| **client** | A program or a window that a person or an agent uses to read and to change the Document. | ADR-0294 |\n| **host** | A program that owns a document session. A headless host has no window. | ADR-0019, ADR-0294 |\n| **subscriber** | A program that listens to the stream of the events, for example an agent. | `Design.Api.Http/WebSockets/Subscriber.cs` · ADR-0294 |\n| **the two kernels** |'],
  // The namespace Client.App holds the namespace of its tests, so a test sees each type of it.
  ['Design.Tests/Governance/TestAttributeGateTests.cs', '[InlineData("namespace Client.App;\\npublic class Record { }", false)]', '[InlineData("namespace Client.Vulkan;\\npublic class Record { }", false)]'],
  ['docs/templates.md', '| `AdrEnforcementExistsGateTests` |', '| `ProjectNamesGateTests` | the path and the text of each tracked file, except the places that its lists name | a file holds an old name of a project or a type of ADR-0294, or a type has a name that ends with Helper, Manager, Utils, Common or Misc |\n| `AdrEnforcementExistsGateTests` |'],
  ['docs/fr/charte.md', ' ; dans le code, elle s’appelle encore 3DEngine.', '.'],
];

const said = [];
function edit() {
  for (const [file, old, next] of EDITS.map(one => fs.existsSync(at(one[0])) && fs.readFileSync(at(one[0]), 'utf8').includes('\r\n') ? [one[0], one[1], one[2].replace(/\n/g, '\r\n')] : one)) {
    if (!fs.existsSync(at(file))) { said.push(`EDIT  ${file} is absent: ${old}`); continue; }
    const text = fs.readFileSync(at(file), 'utf8');
    if (text.includes(old) && !(next.includes(old) && text.includes(next))) fs.writeFileSync(at(file), text.split(old).join(next));
    else if (!text.includes(next)) said.push(`EDIT  ${file} has not the text: ${old}`);
  }
}

// ---- The native packages ---------------------------------------------------------------------------------------------------

const PACKAGES = [
  // The version of the package in the code: the pin has the version of the build that waits.
  { old: 'Engine.Geometry.Manifold.Native', name: 'Engine.Geometry.Manifold.Native', version: '3.5.2.2', prefix: '' },
  { old: 'Engine.Native.DearImGui', name: 'Client.Native.DearImGui', pin: 'eng/cimgui-native/cimgui-ref.txt', branch: 'native-package-cimgui', user: 'Client.Android/Client.Android.csproj', prefix: 'Client.Native.DearImGui/' },
];
const sha = bytes => crypto.createHash('sha256').update(bytes).digest('hex');
const version = one => one.version ?? fs.readFileSync(at(one.pin), 'utf8').match(/^package_version=([0-9.]+)/m)[1];
const nupkg = one => `nuget/${one.name}.${version(one)}.nupkg`;

// The files of a ZIP: its central directory, then each entry (stored or deflated).
function entries(file) {
  const zip = fs.readFileSync(at(file));
  let end = zip.length - 22;
  while (zip.readUInt32LE(end) !== 0x06054b50) end--;
  const found = new Map();
  for (let i = 0, p = zip.readUInt32LE(end + 16); i < zip.readUInt16LE(end + 10); i++) {
    const [method, size, name, extra, note, start] = [zip.readUInt16LE(p + 10), zip.readUInt32LE(p + 20), zip.readUInt16LE(p + 28), zip.readUInt16LE(p + 30), zip.readUInt16LE(p + 32), zip.readUInt32LE(p + 42)];
    const data = start + 30 + zip.readUInt16LE(start + 26) + zip.readUInt16LE(start + 28);
    const bytes = zip.subarray(data, data + size);
    found.set(zip.toString('utf8', p + 46, p + 46 + name), method === 0 ? bytes : zlib.inflateRawSync(bytes));
    p += 46 + name + extra + note;
  }
  return found;
}

function missingPackages() {
  return PACKAGES.filter(one => !fs.existsSync(at(nupkg(one)))).flatMap(one => [
    `git fetch origin ${one.branch}/${version(one)}`,
    `git show FETCH_HEAD:${path.basename(nupkg(one))} > ${nupkg(one)}`]);
}

function packages() {
  const notices = 'THIRD-PARTY-NOTICES.md';
  let text = fs.readFileSync(at(notices), 'utf8');
  for (const one of PACKAGES) {
    const file = nupkg(one);
    git('add', file);
    const old = list().find(other => other.startsWith(`nuget/${one.old}.`));
    if (old && old !== file) {
      text = text.split(old).join(file);
      const gate = 'Design.Tests/Governance/NativePackageGateTests.cs';
      fs.writeFileSync(at(gate), fs.readFileSync(at(gate), 'utf8').split(old).join(file));
      const user = fs.readFileSync(at(one.user), 'utf8');
      fs.writeFileSync(at(one.user), user.replace(new RegExp(`(Include="${escape(one.name)}" Version=")[0-9.]+"`), `$1${version(one)}"`));
      git('rm', '-q', '--cached', old);
      fs.unlinkSync(at(old));
    }
    const row = (key, value) => {
      const rule = new RegExp(`(\\| \`${escape(key)}\` \\| \`)[0-9a-f]{64}\``);
      if (!rule.test(text)) said.push(`NOTICE  ${notices} has no row for ${key}`);
      text = text.replace(rule, `$1${value}\``);
    };
    row(file, sha(fs.readFileSync(at(file))));
    for (const [name, bytes] of entries(file)) {
      if (!name.startsWith('runtimes/') || bytes.length === 0) continue;
      if (new RegExp(`\\| \`${escape(one.prefix + name)}\` \\|`).test(text)) row(one.prefix + name, sha(bytes));
      else if (!text.includes(sha(bytes))) said.push(`NOTICE  no row and no checksum for ${one.prefix + name} (${sha(bytes)})`);
    }
  }
  fs.writeFileSync(at(notices), text);
}

// NuGet never reads a package again when its cache holds the same version, so a trial package can stay there and enter the build.
function binaries() {
  const cache = process.env.NUGET_PACKAGES ?? path.join(require('os').homedir(), '.nuget', 'packages');
  const text = fs.readFileSync(at('THIRD-PARTY-NOTICES.md'), 'utf8');
  const bad = [];
  let count = 0;
  const compare = (file, wanted) => { count++; if (!fs.existsSync(file)) bad.push(`${file}: absent`); else if (sha(fs.readFileSync(file)) !== wanted) bad.push(`${file}: other bytes`); };
  for (const one of PACKAGES) {
    const [id, number] = [one.name.toLowerCase(), version(one)];
    if (!text.includes(sha(fs.readFileSync(at(nupkg(one)))))) bad.push(`${nupkg(one)}: its checksum is not in THIRD-PARTY-NOTICES.md`);
    compare(path.join(cache, id, number, `${id}.${number}.nupkg`), sha(fs.readFileSync(at(nupkg(one)))));
    for (const [name, bytes] of entries(nupkg(one))) {
      if (!name.startsWith('runtimes/') || bytes.length === 0) continue;
      if (!text.includes(sha(bytes))) bad.push(`${name}: its checksum is not in THIRD-PARTY-NOTICES.md`);
      compare(path.join(cache, id, number, name), sha(bytes));
      // The build of the tests copies each file of Manifold. The package of the phone goes into the APK, which check-apk.sh reads.
      if (one.prefix === '') compare(at(`Design.Tests/bin/Debug/net10.0/${name}`), sha(bytes));
    }
  }
  for (const line of bad) console.log(line);
  console.log(`${count} files compared, ${bad.length} faults.`);
  process.exitCode = bad.length ? 1 : 0;
}

// ---- The gate of the names -------------------------------------------------------------------------------------------------

function gate() {
  const [from, to] = ['eng/rename/ProjectNamesGateTests.cs.txt', 'Design.Tests/Governance/ProjectNamesGateTests.cs'];
  if (!fs.existsSync(at(from))) return;
  git('mv', from, to);
  // The step "Test" leaves the gates to the program repo-gates, so eng/test-floor.txt does not change.
}

// ---- The commands ----------------------------------------------------------------------------------------------------------

function run() {
  const missing = missingPackages();
  if (missing.length) {
    console.error(`The new native packages are absent. After the two runs on main:\n  ${missing.join('\n  ')}`);
    process.exit(1);
  }
  let moved = 0;
  typesOfTheHost();
  const files = list();
  const folders = [...new Set(files.filter(file => file.includes('/')).map(file => file.split('/')[0]))].filter(folder => movedPath(folder + '/x') !== folder + '/x');
  for (const folder of folders) {
    const next = movedPath(folder + '/x').split('/')[0];
    for (const built of ['bin', 'obj']) fs.rmSync(at(`${folder}/${built}`), { recursive: true, force: true });
    if (fs.existsSync(at(next))) throw new Error(`${next} exists already, beside ${folder}. Delete the one that Git does not know.`);
    git('mv', folder, next);
  }
  for (const file of files) {
    const next = movedPath(file);
    const now = folders.includes(file.split('/')[0]) && file.includes('/') ? movedPath(file.split('/')[0] + '/x').split('/')[0] + file.slice(file.indexOf('/')) : file;
    if (next !== file) moved++;
    if (now !== next) git('mv', now, next);
  }
  let changed = 0;
  for (const file of list().filter(one => !isPermitted(one) || one === DECISION)) {
    const bytes = fs.readFileSync(at(file));
    if (!isText(bytes)) continue;
    const text = bytes.toString('utf8');
    // The decision gives the old names in its text. The paths of its head follow the files.
    const end = file === DECISION ? text.indexOf('\n---', 4) : text.length;
    const next = rename(file, text.slice(0, end)) + text.slice(end);
    if (next !== text) { fs.writeFileSync(at(file), next); changed++; }
  }
  edit();
  packages();
  gate();
  git('add', '-A', '--', '.');
  console.log(`${moved} files moved, ${changed} files changed.`);
  for (const line of said) console.log(line);
  process.exitCode = said.length ? 1 : 0;
}

// An old name, in a wider form than the rules, so that a form that no rule knows is in the list.
const OLD = [
  /(?:(?<![A-Za-z0-9_])|(?<=\\[nrt0]|%0A))Engine(?:\\*\.|%2E)(?=[A-Z*({"'`$])(?!Geometry\.Manifold\.Native(?![;A-Za-z0-9_]|\.[A-Za-z])|Native\.DearImGui\.[0-9])/,
  /ThreeDEngine/,
  /(?<![A-Za-z0-9_])3DEngine(?:\\*\.|%2E)(?=[A-Za-z*({"'`$])(?!sln|lnk|files\.)/,
  /(?<![A-Za-z0-9_])3dengine\.(?!sln)[a-z]/,
  /(?<![A-Za-z0-9_/\\>)-])3DEngine[/\\](?!assets|unsaved|projects)/,
  /--project 3DEngine(?![A-Za-z0-9_])/,
  /(?<=(?:Design|Client)\.[A-Za-z.]+`?, `?)3DEngine(?![A-Za-z0-9_.:\/\\])/,
  /(?<![A-Za-z0-9_.\/\\])3DEngine(?=`?, `?(?:Design|Client)\.[A-Z]| --[a-z])/,
  /engine-api-http/,
  /(?<![A-Za-z0-9_])engine\.(?:dll|exe|tests)/,
  /[`"' ]engine (?:apply|query(?= [A-Z<]|`)|asset (?:put|get)|export (?:stl|step|svg|dxf|pdf|print|urdf)|step (?:read|import))(?![A-Za-z])/,
  /(?<![A-Za-z0-9_])Engine:(?:Asset|Document)Folder/,
  /Engine_(?:Core|Contracts|Tests|Kernel)/,
  new RegExp(TYPES.map(([old]) => old).join('|')),
];
// The interface left the code before this row (TASK-0648), so it has no new name. Its name is in the records only.
const GONE = /\bIThreeDEngine\b/g;

function check() {
  let count = 0;
  for (const file of list().filter(one => !isPermitted(one))) {
    if (movedPath(file) !== file) { console.log(`${file}: the path`); count++; }
    const bytes = fs.readFileSync(at(file));
    if (!isText(bytes)) continue;
    const lines = bytes.toString('utf8').split('\n');
    const kept = permittedLines(file, lines);
    lines.forEach((line, i) => {
      if (kept.has(i)) return;
      const found = OLD.map(rule => line.replace(GONE, '').match(rule)).find(Boolean);
      if (found) { console.log(`${file}:${i + 1}: ${line.slice(Math.max(0, found.index - 30), found.index + 60).trim()}`); count++; }
    });
  }
  console.log(`${count} old names outside the permitted places.`);
  process.exitCode = count ? 1 : 0;
}

// The gate files, as eng/write-set-check/Judge.cs finds them: the task names each one exactly, with its old and its new path.
function isGateFile(file) {
  const name = file.slice(file.lastIndexOf('/') + 1);
  return /^(Engine|Design)\.Tests\/(Governance|Diagnostics)\//.test(file)
    || /^(Engine|Design)\.Tests\/.*GateTests\.cs$/.test(file)
    || /^(Engine\.Tests\/Engine\.Tests|Design\.Tests\/Design\.Tests|3DEngine\.Tests\/3DEngine\.Tests|3DEngine\.ImageTests\/3DEngine\.ImageTests|Client\.Core\.Tests\/Client\.Core\.Tests|Client\.App\.Tests\/Client\.App\.Tests)\.csproj$/.test(file)
    || /^(global\.json|nuget\.config|Directory\.Packages\.props|Directory\.(Build|Solution)\..*|.*\.(sln|slnx|slnf|sln\.targets|user))$/i.test(name)
    || file.startsWith('nuget/')
    || ['eng/write-set-cutoff.txt', 'eng/count-tests.js', 'eng/test-floor.txt', 'eng/compare-determinism.js', 'eng/android/smoke-emulator.sh'].includes(file)
    || /^(eng\/write-set-check|eng\/repo-gates|\.github\/workflows)\//.test(file);
}
function writes() {
  const names = new Set(['Design.Tests/Governance/ProjectNamesGateTests.cs', 'nuget/Design.Geometry.Manifold.Native.3.5.2.3.nupkg', ...PACKAGES.map(nupkg)]);
  for (const file of list().filter(isGateFile)) names.add(file).add(movedPath(file));
  console.log([...names].sort().map(file => `    - ${file}`).join('\n'));
}

// Trap 2: each file of the index is the file of the commit after the change of the names, or it is in the list that this prints.
function same(commit) {
  const other = [];
  let equal = 0;
  const now = new Set(list());
  for (const file of git('ls-tree', '-r', '-z', '--name-only', commit).split('\0').filter(Boolean)) {
    const next = movedPath(file);
    if (!now.has(next)) { other.push(`${file}: absent`); continue; }
    now.delete(next);
    const old = execFileSync('git', ['show', `${commit}:${file}`], { cwd: root, maxBuffer: 1 << 29 });
    const text = isText(old) && !isPermitted(file) ? rename(next, old.toString('utf8').replace(/\r\n/g, '\n')) : null;
    const bytes = fs.readFileSync(at(next));
    if (text === null ? sha(bytes) === sha(old) || bytes.toString('utf8').replace(/\r\n/g, '\n') === old.toString('utf8').replace(/\r\n/g, '\n') : bytes.toString('utf8').replace(/\r\n/g, '\n') === text) equal++;
    else other.push(`${next}: not only the names`);
  }
  console.log(`${equal} files are equal after the change of the names.\n${[...other, ...[...now].map(file => `${file}: new`)].join('\n')}`);
}

const [command, value] = process.argv.slice(2);
if (command === '--check') check();
else if (command === '--writes') writes();
else if (command === '--binaries') binaries();
else if (command === '--same') same(value ?? 'HEAD');
else if (command) { console.error(`The option ${command} does not exist.`); process.exitCode = 1; }
else run();
