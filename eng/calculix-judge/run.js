'use strict';
// CalculiX judges our strength of a solid part (ADR-0600, row S8.13). A person runs it on the PC:
//
//   node eng/calculix-judge/run.js            each part, then it writes eng/judges/cases/solid/results.json. The tests compare our code with it.
//   node eng/calculix-judge/run.js SOL-32     prints the parts with this name, and writes nothing.
//
// The variable ENGINE_JUDGE_TOOLS names the folder of the judges. Without it, the folder is C:\Outils-de-test. When CalculiX is absent, is not the one of the
// pin, or gives a doubtful run, the program says "not run" and gives the exit code 3. It never says that something is good: the tests compare.
//
// Each part has three grids, each one cut in two for the next, with two elements: C3D20R (`reduced`) and C3D20 (`full`). The parts of the cases SOL and STR have the sizes of
// Design.Tests/Mechanics/Cases. The grooves and the round inside corner have their sizes in the results, and the test builds our part from them.
const fs = require('fs');
const os = require('os');
const path = require('path');
const { PINS, readPins, sha256 } = require('../judges/check.js');
const { Mesh, deck, start, read } = require('./solver.js');

const RESULTS = path.join(__dirname, '..', 'judges', 'cases', 'solid', 'results.json');
const flat = (us, vs, keep) => ({ us, vs, keep, place: (u, v) => [u, v] });
const mirrored = (lines, all) => [...lines, ...lines.map(line => all - line).reverse()].filter((line, at, list) => at === 0 || line - list[at - 1] > 1e-9);

// The lines of the flat bricks beside the end of a ring, from the first number to the last one.
const beside = (from, to, vs) => vs.map(v => from + (to - from) * v);

// The bricks between a line of the flat part and a round one. Each corner is [x, y, angle on the circle in degrees]. The flat bricks around have the lines xs and ys.
function ring([x, y], radius, turns, vs, xs, ys) {
  const corners = turns.flatMap((from, at) => {
    const to = turns[at + 1] ?? from, part = (line, axis) => (line - from[axis]) / (to[axis] - from[axis]);
    const cuts = [...xs.map(line => part(line, 0)), ...ys.map(line => part(line, 1))].filter(cut => cut > 1e-9 && cut < 1 - 1e-9).sort((a, b) => a - b);
    return [0, ...cuts].map(cut => from.map((one, axis) => one + (to[axis] - one) * cut));
  });
  return { us: corners.map((_, at) => at), vs, place: (u, v) => {
    const at = Math.min(Math.floor(u), corners.length - 2), part = u - at;
    const [px, py, turn] = corners[at].map((one, axis) => one + (corners[at + 1][axis] - one) * part), angle = turn * Math.PI / 180;
    return [px + (x + radius * Math.cos(angle) - px) * v, py + (y + radius * Math.sin(angle) - py) * v];
  } };
}

// The pulls without shear of a stress or a strain.
function principal([xx, yy, zz, xy, yz, zx]) {
  const mean = (xx + yy + zz) / 3, [a, b, c] = [xx - mean, yy - mean, zz - mean];
  const size = Math.sqrt((a * a + b * b + c * c + 2 * (xy * xy + yz * yz + zx * zx)) / 6) || 1e-300;
  const third = Math.acos(Math.max(-1, Math.min(1, (a * b * c + 2 * xy * yz * zx - a * yz * yz - b * zx * zx - c * xy * xy) / (2 * size ** 3)))) / 3;
  return [0, 2, 4].map(turn => mean + 2 * size * Math.cos(third + turn * Math.PI / 3));
}
const largest = strain => Math.max(...principal(strain).map(Math.abs));
const sizeOf = ([xx, yy, zz, xy, yz, zx]) => Math.sqrt(xx * xx + yy * yy + zz * zz + 2 * (xy * xy + yz * yz + zx * zx));
const near = (one, other) => Math.abs(one - other) < 1e-6;
const plane = (mesh, axis, value) => mesh.where(place => near(place[axis], value)).map(node => [node, axis]);

const parts = [];
// `of(times)` gives the part with its grid, and `read` gives one number for each name.
const part = (name, names, of, given) => parts.push({ name, names, of, given });

// The two first runs: their answers are formulas (JUD-9).
part('STR-17', ['steel: longer by'], times => {
  const mesh = new Mesh([flat([0, 250, 500, 1000], [0, 10])], [0, 10], times);
  return { mesh, E: 210000, poisson: 0.3, held: [0, 1, 2].flatMap(axis => plane(mesh, axis, 0)), push: ([x]) => near(x, 1000) && [10, 0, 0],
    read: ({ move }) => [mesh.mean(mesh.faces(([x]) => near(x, 1000)), node => move(node, 0))] };
});
part('SOL-31', ['hoop stress inside', 'hoop stress outside', 'growth of the inside radius', 'growth of the outside radius'], times => {
  const mesh = new Mesh([{ us: [0, 22.5, 45, 67.5, 90], vs: [100, 120, 150, 200], place: (u, v) => [v * Math.cos(u * Math.PI / 180), v * Math.sin(u * Math.PI / 180)] }], [0, 50, 100], times);
  const ends = [100, 200].map(radius => mesh.where(([x, y]) => near(x, 0) && near(y, radius)));
  return { mesh, E: 200000, poisson: 0.3, held: [0, 1, 2].flatMap(axis => plane(mesh, axis, 0)),
    push: ([x, y], [a, b]) => Math.hypot(x, y) < 101 && Math.abs(a) + Math.abs(b) > 0.5 && x * a + y * b < -90 && [-60 * a, -60 * b, 0],
    read: ({ move, stress }) => [...ends.map(nodes => Math.max(...nodes.map(node => stress[node][0]))), ...ends.map(nodes => move(nodes[0], 1))] };
});

// STR-20: a bar of 10 x 1 from x 0, its body behind it, 20 thick and held at its back. The bar bends, so half of it is enough. With no radius the corner is sharp.
for (const [length, radius] of [[50, 0], [100, 0], [200, 0], [100, 5], [400, 5], [100, 10], [400, 10]])
  part('STR-20', [radius ? `factor of the stretch, radius ${radius === 5 ? '0.5 h' : 'h'}` : 'extra length that the law uses'], times => {
    const [r, end] = [radius || 5, length === 400 ? [200, 300, 400] : length === 200 ? [100, 200] : [length]];
    const vs = [0, 0.4, 0.75, 0.92, 1];
    const xs = [-20, ...r === 10 ? [] : [-10], ...radius ? beside(-r, 0, vs) : [-r, -2, -0.7, 0, 0.7, 2], r, ...r === 10 ? [] : [10], 20, 35, ...end], ys = [0, ...radius ? beside(2.5, 5, vs) : [2.5, 4.3, 5, 5.7, 7], 5 + r, 22, 35];
    const inRing = (x, y) => radius && x > -r && x < r && y > 2.5 && y < 5 + r;
    const corners = [[r, 2.5, 270], [-r, 2.5, 225], [-r, 5 + r, 180]];
    const mesh = new Mesh([flat(xs, ys, (x, y) => (x < 0 || y < 5) && !inRing(x, y)), ...radius ? [ring([r, 5 + r], r, corners, vs, xs, ys)] : []], [0, 1], times);
    return { mesh, E: 2000, poisson: 0, held: [...plane(mesh, 0, -20), ...mesh.where(([x]) => near(x, -20)).map(node => [node, 1]), ...mesh.where(([x, y]) => near(y, 0) && !near(x, -20)).map(node => [node, 0]), ...plane(mesh, 2, 0)],
      push: ([x]) => near(x, length) && [0, 0.1, 0],
      read: ({ move, strain }) => {
        const deflection = mesh.mean(mesh.faces(([x]) => near(x, length)), node => move(node, 1));
        const onArc = radius ? mesh.where(([x, y]) => near(Math.hypot(x - r, y - 5 - r), r)) : [];
        return [radius ? Math.max(...onArc.map(node => largest(strain[node]))) / (15 * deflection / length ** 2) : (Math.cbrt(deflection * 2000 * 1000 / 4) - length) / 10];
      } };
  }, { lengthOverHeight: length / 10 });

// SOL-26 and SOL-27: half of the plate with its tongue. Behind the hole, `held` 68.2 holds the lower face up to there.
for (const held of [0, 68.2])
  part(held ? 'SOL-27' : 'SOL-26', held ? ['peak factor, held 1 mm behind the root'] : ['softness against the clamp formula', 'peak factor, free lid'], times => {
    const xs = [0, 20, 40, 56, 64, 68.2, 71.2, 74.2, 79, 90, 104.8], ys = [0, 5, 9.5, 12, 12.5, 13, 15.5, 20, 26, 29.835, 31.435], cut = Math.asin(0.25) * 180 / Math.PI;
    const corners = [[74.2, 12, -cut], [74.2, 9.5, -45], [68.2, 9.5, -135], [68.2, 15.5, -225], [74.2, 15.5, -315], [74.2, 13, cut - 360]];
    const mesh = new Mesh([flat(xs, ys, (x, y) => !(x > 71.2 && y > 12 && y < 13) && !(x > 68.2 && x < 74.2 && y > 9.5 && y < 15.5)), ring([71.2, 12.5], 2, corners, [0, 0.45, 0.8, 1], xs, ys)], [0, 1.2, 2.4], times);
    const glued = mesh.where(([x, y, z]) => near(z, 0) && (held ? x < held + 1e-6 : y > 29.835 - 1e-6));
    return { mesh, E: 2000, poisson: 0.35, held: [...plane(mesh, 1, 0).filter(([node]) => !glued.includes(node)), ...glued.flatMap(node => [0, 1, 2].map(axis => [node, axis]))],
      push: ([x, y]) => near(x, 104.8) && y < 12 && [0, 0, 1 / 57.6],
      read: ({ move, strain }) => {
        const deflection = mesh.mean(mesh.faces(([x, y]) => near(x, 104.8) && y < 12), node => move(node, 2));
        const rim = mesh.where(([x, y, z]) => near(Math.hypot(x - 71.2, y - 12.5), 2) && (near(z, 0) || near(z, 2.4)));
        const peak = Math.max(...rim.map(node => largest(strain[node]))) / (3.6 * deflection / 35.6 ** 2);
        return held ? [peak] : [deflection / (4 * 35.6 ** 3 / (2000 * 24 * 2.4 ** 3)), peak];
      } };
  });

// SOL-32: one eighth of the strip. The flat one is 0.1 mm thick.
for (const [heights, names] of [[[0, 0.05], ['peak, flat strip']], [[0, 2.5, 4, 5], ['peak, thick strip, middle', 'peak, thick strip, face']]])
  part('SOL-32', names, times => {
    const xs = [0, 8, 16, 30, 60, 100], ys = [0, 8, 16, 25];
    const mesh = new Mesh([flat(xs, ys, (x, y) => x > 16 || y > 16), ring([0, 0], 10, [[16, 0, 0], [16, 16, 45], [0, 16, 90]], [0, 0.45, 0.8, 1], xs, ys)], heights, times);
    return { mesh, E: 2000, poisson: 0.3, held: [0, 1, 2].flatMap(axis => plane(mesh, axis, 0)), push: ([x]) => near(x, 100) && [20, 0, 0],
      read: ({ stress }) => names.map((_, at) => stress[mesh.where(([x, y, z]) => near(x, 0) && near(y, 10) && near(z, at ? 5 : 0))[0]][0]) };
  });

part('SOL-36', ['movement with no grid error'], times => {
  const [xs, ys, zs] = [[0, 1.6, 3.2, 10, 25, 43.2, 53.2, 63.2, 81.4, 96.4, 103.2, 106.4], mirrored([0, 1.6, 3.2, 10, 20, 33.2], 66.4), [0, 2.4, 6, 13, 20, 28, 32.4, 34.92, 37.32]];
  const box = (x, y, z) => !(x > 3.2 && x < 103.2 && y > 3.2 && y < 63.2 && z > 2.4 && z < 32.4) && !(x > 1.6 && y > 1.6 && y < 64.8 && z > 32.4 && z < 34.92) && !(x > 3.2 && y > 3.2 && y < 63.2 && z > 34.92);
  const mesh = new Mesh([flat(xs, ys, box)], zs, times);
  return { mesh, E: 2060, poisson: 0.35, held: mesh.where(place => near(place[2], 0)).flatMap(node => [0, 1, 2].map(axis => [node, axis])),
    push: ([x, y, z]) => near(y, 0) && x > 43.2 && x < 63.2 && z > 20 && [0, 10 / (20 * 17.32), 0],
    read: ({ move }) => [move(mesh.where(([x, y, z]) => near(x, 53.2) && near(y, 0) && near(z, 37.32))[0], 1)] };
});

// SOL-41 as a solid part, 2.4 thick: the upper half of its thickness.
for (const isRound of [true, false])
  part('SOL-41', [`softness, ${isRound ? 'round' : 'square'} end`], times => {
    const xs = [1.6, 3.6, 6.8, 16, 28, 40, 49, 53, ...isRound ? [58.6] : [57, 59.8, 61.4, 63], 64.2, 75, 90, 106.4], vs = [0, 0.45, 0.8, 1], ys = [1.765, 3.165, ...isRound ? beside(4.565, 7.365, vs) : [4.565, 6.4, 7.365], 8.965, 10.165, 15.765, 24, 33.2];
    const [x, y, cut] = [58.6, 10.165, 180 + Math.asin(1.2 / 2.8) * 180 / Math.PI];
    const corners = [[x, 4.565, -90], [64.2, 4.565, -45], [64.2, 15.765, 45], [53, 15.765, 135], [53, 8.965, cut]];
    const mesh = new Mesh([flat(xs, ys, (u, v) => !(u > 3.6 && u < 6.8 && v < 3.165) && !(u < 61.4 && v > 7.365 && v < 8.965) && !(isRound && u > 53 && u < 64.2 && v > 4.565 && v < 15.765 && !(u < x && v < 7.365))),
      ...isRound ? [ring([x, y], 2.8, corners, vs, xs, ys)] : []], [0, 1.2], times);
    return { mesh, E: 2000, poisson: 0.35, held: [...plane(mesh, 1, 33.2), ...plane(mesh, 2, 0), ...mesh.where(place => near(place[0], 106.4) && near(place[1], 33.2)).map(node => [node, 0])],
      push: place => near(place[0], 1.6) && [0, 1 / (5.6 * 2.4), 0],
      read: ({ move }) => [mesh.mean(mesh.faces(place => near(place[0], 1.6) && place[1] < 7.365), node => move(node, 1)) / (4 * 55 ** 3 / (2000 * 2.4 * 5.6 ** 3))] };
  });

// A free bar with a fine groove across its upper side. Its ends have the pull 10 + bend x ((2 y / height - 1)^2 - 1/3) in MPa, so nothing holds it. `groove` is the right half of
// the groove from the middle of the bar: how far, and how deep. One eighth of the bar.
for (const [turn, bend, groove] of [[8, -2, [[0, 0.017132], [0.005003, 0.017044], [0.01, 0.016782], [0.25, 0]]], [10, -4, [[0, 0.042861], [0.005, 0.042769], [0.01, 0.042494], [0.5, 0]]]]) {
  const size = [12, 6, 4], [length, height, width] = size;
  part(`groove of ${turn} degrees`, ['highest stress'], times => {
    const depth = x => { const at = groove.findIndex(([to]) => x < to); return at < 0 ? 0 : groove[at - 1][1] + (groove[at][1] - groove[at - 1][1]) * (x - groove[at - 1][0]) / (groove[at][0] - groove[at - 1][0]); };
    const xs = [0, 0.0025, groove[1][0], 0.0075, 0.01, 0.02, 0.05, 0.12, groove[3][0], 0.8, 1.6, 3, length / 2], ys = [height, 4, 2, 1, 0.5, 0.2, 0.07, 0.03, 0.015, 0.007, 0.003, 0].map(under => height - under);
    const mesh = new Mesh([{ us: xs, vs: ys, place: (x, y) => [x, y * (1 - depth(x) / height)] }], [0, 1.5, width / 2], times);
    return { mesh, E: 2000, poisson: 0.3, held: [...plane(mesh, 0, 0), ...plane(mesh, 2, 0), [mesh.where(([x, y, z]) => near(x, 0) && near(y, 0) && near(z, 0))[0], 1]],
      push: ([x, y]) => near(x, length / 2) && [10 + bend * ((2 * y / height - 1) ** 2 - 1 / 3), 0, 0],
      read: ({ stress }) => [Math.max(...stress.map(sizeOf))] };
  }, { size, bend, groove });
}

// A free bent plate of 60 x 60 x 10 with arms of 30 and a round inside corner. One end has 1 MPa, and the other one the push and the turn that balance it.
part('round inside corner', ['highest stress'], times => {
  const corners = [[40, 20, 270], [20, 20, 225], [20, 40, 180]];
  const vs = [0, 0.4, 0.75, 1], lines = [0, 10, ...beside(20, 30, vs), 40, 50, 60];
  const mesh = new Mesh([flat(lines, lines, (x, y) => (x < 30 || y < 30) && !(x > 20 && x < 40 && y > 20 && y < 40)), ring([40, 40], 10, corners, vs, lines, lines)], [0, 2.5, 5], times);
  const at = (x, y) => mesh.where(place => near(place[0], x) && near(place[1], y) && near(place[2], 0))[0];
  return { mesh, E: 2000, poisson: 0.3, held: [...plane(mesh, 2, 0), [at(0, 0), 0], [at(0, 0), 1], [at(60, 0), 1]],
    push: ([x, y]) => near(x, 60) ? [1, 0, 0] : near(x, 0) && [-(0.5 - 0.025 * (y - 30)), 0, 0],
    read: ({ stress }) => [Math.max(...stress.map(sizeOf))] };
}, { size: [60, 30, 10], radius: 10 });

function main(only) {
  const judge = readPins(PINS).find(({ name }) => name === 'calculix');
  const program = path.join(process.env.ENGINE_JUDGE_TOOLS ?? 'C:\\Outils-de-test', judge.folder, judge.asks.program);
  if (!fs.existsSync(program) || sha256(program) !== judge.asks.sha256) throw new Error('not run: CalculiX is absent, or it is not the program of the pin');
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'calculix-judge-'));
  try {
    const results = [];
    for (const { name, names, of, given } of parts.filter(one => !only || one.name.startsWith(only))) {
      const numbers = { C3D20R: [], C3D20: [] };
      for (const times of [0, 1, 2]) {
        const model = of(times);
        for (const type of Object.keys(numbers)) {
          const from = Date.now();
          numbers[type].push(model.read(read(start([program], deck(model, type), folder), model.mesh.nodes.length)));
          console.log(`${name} ${type} ${model.mesh.nodes.length} nodes: ${numbers[type].at(-1).map(one => one.toPrecision(6)).join(' ')} (${((Date.now() - from) / 1000).toFixed(1)} s)`);
        }
      }
      names.forEach((answer, at) => {
        const [reduced, full] = Object.values(numbers).map(grids => grids.map(one => Number(one[at].toPrecision(6))));
        results.push({ case: answer.startsWith('peak factor') ? 'SOL-27' : name, answer, ...given, reduced, full });
      });
    }
    if (!only)
      fs.writeFileSync(RESULTS, `{\n  "program": "CalculiX", "version": "${judge.version}", "sha256": "${judge.asks.sha256}", "date": "${new Date().toISOString().slice(0, 10)}",\n  "results": [\n${results.map(one => `    ${JSON.stringify(one)}`).join(',\n')}\n  ]\n}\n`);
  } finally { fs.rmSync(folder, { recursive: true, force: true }); }
}

try { main(process.argv[2]); } catch (stop) { console.error(stop.message); process.exitCode = 3; }
