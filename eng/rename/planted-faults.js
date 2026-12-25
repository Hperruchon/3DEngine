// Trap 1 of docs/design/registry.md, section 2.1 (P0.286, ADR-0294): a gate that looks for a stale name finds nothing and passes. This
// script puts one fault for each gate in the working tree, runs the gate, and takes the fault out. It works with the old names and
// with the new names. It leaves the repository with rename.js.
//
//   dotnet build 3DEngine.sln && dotnet build eng/repo-gates && node eng/rename/planted-faults.js [part of a name]
const fs = require('fs');
const path = require('path');
const { spawnSync, execFileSync } = require('child_process');

const root = path.resolve(__dirname, '..', '..');
const at = file => path.join(root, file);
const renamed = fs.existsSync(at('Design.Tests'));
const D = renamed ? 'Design' : 'Engine';
const C = name => (renamed ? 'Client.' : '3DEngine.') + name;
const tests = `${D}.Tests`;

const file = (name, text) => ({ name, text });
const insert = (name, before, text) => ({ name, before, text });
const replace = (name, old, text) => ({ name, old, text });
const reference = project => `  <ItemGroup><ProjectReference Include="..\\${project}\\${project}.csproj" /></ItemGroup>\r\n`;
const end = '</Project>';
const sine = 'internal static class Planted { public static double A(double x) => System.Math.Sin(x); }';

// [what the fault is, the class and the method of the test that must fail, the change]
const FAULTS = [
  ['a code with no row', 'DiagnosticsRegistryGateTests.All_Diagnostic_Codes', file(`${D}.Cli/Planted.cs`, 'internal static class Planted { public const string A = "E-PLANTED-FAULT"; }')],
  ['a design project references the render kernel', `DependencyDirectionGateTests.No_${D}_Project_References`, insert(`${D}.Cli/${D}.Cli.csproj`, end, reference(C('Core')))],
  ['the render kernel references a design project', `DependencyDirectionGateTests.The_Render_Kernel_References_No_${D}`, insert(`${C('Core')}/${C('Core')}.csproj`, end, reference(`${D}.Contracts`))],
  ['a host with no window references the Vulkan layer', 'DependencyDirectionGateTests.Only_A_Host_That_Draws', insert(`${D}.Cli/${D}.Cli.csproj`, end, reference(C('Vulkan')))],
  ['a sine in the kernel', 'DeterminismCallGateTests', file(`${D}.Kernel/Planted.cs`, sine)],
  ['a sine in the native backend', 'DeterminismCallGateTests', file(`${D}.Geometry.Manifold/Planted.cs`, sine)],
  ['a type with a name of xUnit', 'TestAttributeGateTests', file(`${tests}/Planted.cs`, `namespace ${tests}; public class FactAttribute : System.Attribute { }`)],
  ['Dear ImGui outside its folder', 'UiLibraryGateTests', file(`${C('Vulkan')}/Planted.cs`, 'using ImGuiNET;')],
  ['a marker with no entry', 'MarkerGateTests', file(`${D}.Core/Planted.cs`, `// ${'TO' + 'DO'}: later`)],
  ['a class that reads the kept booleans outside the collection', 'KeptBooleanCollectionGateTests', file(`${tests}/Planted.cs`, 'class Planted { int N => KernelProjection.BooleanLimit; }')],
  ['a gate class with no row', 'DocumentPathGateTests', file(`${tests}/Hosting/PlantedGateTests.cs`, 'public class PlantedGateTests { }')],
  ['a write to the Document outside the bus', 'DocumentWriteGateTests', file(`${D}.Api.Http/Planted.cs`, 'class Planted { void F(Document d) { d.AddBody(null!); } }')],
  ['a host that probes the native library', 'BackendSelectionTests.Only_The_Project', file(`${D}.Cli/Planted.cs`, 'class Planted { bool A => IsNativeAvailable(); }')],
  ['a wrong checksum of a package', 'NativePackageGateTests', replace('THIRD-PARTY-NOTICES.md', /(\| `nuget\/[^`]*Manifold[^`]*` \| `)[0-9a-f]{4}/, '$10000')],
  ['a platform that no build makes', 'SupportedPlatformsGateTests', replace('docs/limits.md', /osx-arm64/g, 'osx-x64')],
  ['a gate that discards a task', 'repo-gates', insert(`${tests}/Governance/MarkerGateTests.cs`, '    private static bool IsText(string file)', '    private static void Planted() { System.Threading.Tasks.Task.Run(() => { }); }\r\n')],
  ['the judge reads no present name', 'WriteSetJudgeTests.The_Judge_Reads_Each_Name', renamed
    ? replace('eng/write-set-check/ProjectNames.cs', /"Design\.(Tests|Contracts)"\]/g, '"Absent.$1"]')
    : replace('eng/write-set-check/ProjectNames.cs', /\["Engine\.(Tests|Contracts)"/g, '["Absent.$1"'), 'build'],
  ...(renamed ? [
    ['an old name in a document', 'ProjectNamesGateTests.No_File', insert('docs/limits.md', '\n', '\nThe file Engine.Core/CommandBus.cs.')],
    ['an old name in the ledger', 'ProjectNamesGateTests.No_File', insert('docs/CURRENT-STATE.md', '\n', '\nThe class DesktopUi.')],
    ['a type BodyHelper', 'ProjectNamesGateTests.No_Type', file('Design.Core/Planted.cs', 'internal static class BodyHelper { }')],
  ] : []),
];

const env = { ...process.env, DOTNET_CLI_UI_LANGUAGE: 'en' };
const run = (command, args) => {
  const result = spawnSync(command, args, { cwd: root, env, encoding: 'utf8', maxBuffer: 1 << 28 });
  return { status: result.status, stdout: result.stdout + result.stderr };
};
let passed = 0;
for (const [what, gate, change, build] of FAULTS.filter(one => one.join(' ').includes(process.argv[2] ?? ''))) {
  const place = at(change.name);
  const before = fs.existsSync(place) ? fs.readFileSync(place) : null;
  let output = '', failed = false;
  try {
    if (before === null) { fs.writeFileSync(place, change.text + '\n'); execFileSync('git', ['add', '-N', change.name], { cwd: root, stdio: 'ignore' }); }
    else {
      const text = before.toString('utf8');
      const next = change.before ? text.replace(change.before, () => change.text + change.before) : text.replace(change.old, change.text);
      if (next === text) throw new Error(`${change.name} has no place for the fault`);
      fs.writeFileSync(place, next);
    }
    if (build) run('dotnet', ['build', tests, '-v', 'q', '--nologo']);
    if (gate === 'repo-gates') {
      const result = run('dotnet', ['run', '--no-build', '--project', 'eng/repo-gates', '--', '--root', root]);
      output = result.stdout; failed = result.status !== 0 && /FAIL +\S*MarkerGateTests\.cs/.test(output);
    } else {
      const result = run('dotnet', ['test', tests, '--no-build', '--nologo', '--filter', `FullyQualifiedName~${gate}`]);
      output = result.stdout; failed = result.status !== 0 && /^ +Failed /m.test(output);
    }
  } finally {
    if (before === null) { try { execFileSync('git', ['rm', '-q', '--cached', '-f', change.name], { cwd: root, stdio: 'ignore' }); } catch { } fs.rmSync(place, { force: true }); }
    else fs.writeFileSync(place, before);
    if (build) run('dotnet', ['build', tests, '-v', 'q', '--nologo']);
  }
  const by = [...output.matchAll(/^ +Failed ([\w.]+)/gm)].map(one => one[1].split('.').slice(-2).join('.'));
  console.log(`${failed ? 'the gate fails ' : 'NO GATE FAILS  '} ${what}: ${[...new Set(by)].join(', ') || gate}`);
  if (failed) passed++; else process.exitCode = 1;
}
console.log(`${passed} faults made a gate fail.`);
