'use strict';
// A part made of bricks with 20 nodes, its input file for CalculiX, and the answer that CalculiX gives (ADR-0600, row S8.13). Units: N, mm, MPa.
const { spawnSync } = require('child_process');
const fs = require('fs');
const path = require('path');

const FACES = [[0, 3, 2, 1, 11, 10, 9, 8], [4, 5, 6, 7, 12, 13, 14, 15], [0, 1, 5, 4, 8, 17, 12, 16], [1, 2, 6, 5, 9, 18, 13, 17], [2, 3, 7, 6, 10, 19, 14, 18], [3, 0, 4, 7, 11, 16, 15, 19]];
const GAUSS = [[-Math.sqrt(0.6), 5 / 9], [0, 8 / 9], [Math.sqrt(0.6), 5 / 9]];
const halved = lines => lines.flatMap((line, at) => at ? [(lines[at - 1] + line) / 2, line] : [line]);
const minus = (a, b) => a.map((one, at) => one - b[at]);
const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];

// The shapes of a face with 8 nodes, with their slopes along r and s.
function shapes(r, s) {
  const corners = [[-1, -1], [1, -1], [1, 1], [-1, 1]].map(([a, b]) => [(1 + a * r) * (1 + b * s) * (a * r + b * s - 1) / 4,
    a * (1 + b * s) * (2 * a * r + b * s) / 4, b * (1 + a * r) * (a * r + 2 * b * s) / 4]);
  const middles = [[(1 - r * r) * (1 - s) / 2, -r * (1 - s), -(1 - r * r) / 2], [(1 + r) * (1 - s * s) / 2, (1 - s * s) / 2, -s * (1 + r)],
    [(1 - r * r) * (1 + s) / 2, -r * (1 + s), (1 - r * r) / 2], [(1 - r) * (1 - s * s) / 2, -(1 - s * s) / 2, -s * (1 - r)]];
  return [...corners, ...middles];
}

// Each patch has lines along u and v, and a place for each (u, v). The patches meet where their nodes have the same place. Heights are the lines along z.
class Mesh {
  constructor(patches, heights, times) {
    const lines = one => Array.from({ length: times }).reduce(halved, one);
    const ids = new Map();
    this.nodes = [];
    this.bricks = [];
    const zs = lines(heights);
    for (const { us, vs, place, keep } of patches) {
      const [u, v] = [lines(us), lines(vs)];
      const node = (i, j, k) => {
        const middle = (all, at) => (all[at >> 1] + all[(at + 1) >> 1]) / 2;
        const at = [...place(middle(u, i), middle(v, j)), middle(zs, k)];
        const key = at.map(one => Math.round(one * 1e7 + 0.123)).join();
        if (!ids.has(key)) ids.set(key, this.nodes.push(at) - 1);
        return ids.get(key);
      };
      for (let k = 0; k + 1 < zs.length; k++) for (let j = 0; j + 1 < v.length; j++) for (let i = 0; i + 1 < u.length; i++) {
        if (keep && !keep((u[i] + u[i + 1]) / 2, (v[j] + v[j + 1]) / 2, (zs[k] + zs[k + 1]) / 2)) continue;
        let ring = [[0, 0], [2, 0], [2, 2], [0, 2], [1, 0], [2, 1], [1, 2], [0, 1]];
        const [a, b, c] = ring.map(([p, q]) => place(u[i + p / 2] ?? (u[i] + u[i + 1]) / 2, v[j + q / 2] ?? (v[j] + v[j + 1]) / 2));
        if ((b[0] - a[0]) * (c[1] - a[1]) < (b[1] - a[1]) * (c[0] - a[0])) ring = [0, 3, 2, 1, 7, 6, 5, 4].map(at => ring[at]);
        const level = (from, up) => ring.slice(from, from + 4).map(([p, q]) => node(2 * i + p, 2 * j + q, 2 * k + up));
        this.bricks.push([...level(0, 0), ...level(0, 2), ...level(4, 0), ...level(4, 2), ...level(0, 1)]);
      }
    }
    // A face that one brick has alone is a face of the part.
    const faces = new Map();
    for (const brick of this.bricks) for (const face of FACES) {
      const nodes = face.map(at => brick[at]), key = nodes.slice(0, 4).sort((a, b) => a - b).join();
      faces.set(key, faces.has(key) ? null : nodes);
    }
    if (times === 0) this.meets(faces);
    this.skin = [...faces.values()].filter(face => face).map(nodes => ({ nodes, points: GAUSS.flatMap(([r, p]) => GAUSS.map(([s, q]) => {
      const parts = shapes(r, s), sum = at => [0, 1, 2].map(axis => nodes.reduce((all, node, one) => all + parts[one][at] * this.nodes[node][axis], 0));
      const normal = cross(sum(1), sum(2)), size = Math.hypot(...normal);
      return { place: sum(0), outward: normal.map(one => one / size), area: size * p * q, parts: parts.map(part => part[0]) };
    })) }));
  }

  // Two patches that meet have the same nodes there: no node is on an edge of a brick that does not have it.
  meets(faces) {
    for (const face of faces.values()) for (let side = 0; face && side < 4; side++) {
      const [from, to] = [face[side], face[(side + 1) % 4]].map(node => this.nodes[node]), length = Math.hypot(...minus(to, from));
      this.nodes.forEach((place, node) => {
        const along = Math.hypot(...minus(place, from)) + Math.hypot(...minus(place, to));
        if (!face.includes(node) && along < length + 1e-9 * length) throw new Error(`not run: two patches do not meet at ${place}`);
      });
    }
  }

  // The faces of the part whose middle is where the function says.
  faces(where) { return this.skin.filter(({ points }) => where(points[4].place, points[4].outward)); }

  where(at) { return this.nodes.flatMap((place, node) => at(place) ? [node] : []); }

  // The mean over the faces of a number of each node.
  mean(faces, of) {
    let [sum, all] = [0, 0];
    for (const { nodes, points } of faces) for (const { area, parts } of points) {
      all += area;
      nodes.forEach((node, at) => { sum += area * parts[at] * of(node); });
    }
    return sum / all;
  }
}

// CalculiX reads 20 characters of a number.
const short = number => number.toExponential(12);

// `held` is a list of [node, axis]. `push` gives the push in MPa at a place of the skin with its outward direction, or nothing.
function deck({ mesh, E, poisson, held, push }, type) {
  const loads = new Float64Array(3 * mesh.nodes.length);
  for (const { nodes, points } of mesh.skin) for (const { place, outward, area, parts } of points) {
    const pull = push(place, outward);
    if (pull) nodes.forEach((node, at) => pull.forEach((one, axis) => { loads[3 * node + axis] += area * parts[at] * one; }));
  }
  const bricks = mesh.bricks.map((brick, at) => {
    const words = [at + 1, ...brick.map(node => node + 1)];
    return `${words.slice(0, 11).join()},\n${words.slice(11).join()}`;
  });
  return ['*NODE,NSET=ALL', ...mesh.nodes.map((place, at) => `${at + 1},${place.map(short).join()}`), `*ELEMENT,TYPE=${type},ELSET=PART`, ...bricks,
    '*MATERIAL,NAME=ONE', '*ELASTIC', `${E},${poisson}`, '*SOLID SECTION,ELSET=PART,MATERIAL=ONE',
    '*BOUNDARY', ...held.map(([node, axis]) => `${node + 1},${axis + 1}`), '*STEP', '*STATIC',
    '*CLOAD', ...[...loads].flatMap((load, at) => load ? [`${Math.floor(at / 3) + 1},${at % 3 + 1},${short(load)}`] : []),
    '*NODE PRINT,NSET=ALL', 'U', '*EL FILE', 'S,E', '*END STEP', ''].join('\n');
}

// The exit code alone is not an answer: the source of CalculiX has errors that end with the code 0. A run with a doubt is "not run".
function start([program, ...words], input, folder) {
  const no = why => { throw new Error(`not run: ${why}`); };
  // The author corrected these two together after the file of Windows.
  if (/^\*SECTION\s*PRINT/im.test(input) && /^\*ORIENTATION/im.test(input)) no('the input has *SECTION PRINT and *ORIENTATION');
  const [dat, frd] = ['dat', 'frd'].map(end => path.join(folder, `job.${end}`));
  for (const old of [dat, frd]) fs.rmSync(old, { force: true });
  fs.writeFileSync(path.join(folder, 'job.inp'), input);
  const run = spawnSync(program, [...words, '-i', 'job'], { cwd: folder, encoding: 'utf8', maxBuffer: 1 << 28, env: { ...process.env, OMP_NUM_THREADS: '1' } });
  if (run.status !== 0) no(`the program gave ${run.status ?? run.error?.message} ${/\*ERROR.*/.exec(run.stdout ?? '')?.[0] ?? ''}`);
  if (/^\s*\*ERROR/m.test(run.stdout)) no(/\*ERROR.*/.exec(run.stdout)[0]);
  for (const file of [dat, frd]) if (!fs.existsSync(file) || !fs.statSync(file).size) no(`${path.basename(file)} is absent or empty`);
  return { dat: fs.readFileSync(dat, 'latin1'), frd: fs.readFileSync(frd, 'latin1') };
}

// The movement of each node, and its stress and strain: xx, yy, zz, xy, yz, zx.
function read({ dat, frd }, count) {
  const moves = new Float64Array(3 * count).fill(NaN);
  for (const line of dat.split('\n')) {
    const words = line.trim().split(/\s+/);
    if (words.length === 4 && /^\d+$/.test(words[0])) words.slice(1).forEach((word, axis) => { moves[3 * (words[0] - 1) + axis] = Number(word); });
  }
  const tables = { STRESS: [], TOSTRAIN: [] };
  let table = null;
  for (const line of frd.split('\n')) {
    if (line.startsWith(' -4')) table = tables[line.slice(3).trim().split(/\s+/)[0]] ?? null;
    else if (line.startsWith(' -3')) table = null;
    else if (table && line.startsWith(' -1')) table[Number(line.slice(3, 13)) - 1] = Array.from({ length: 6 }, (_, at) => Number(line.slice(13 + 12 * at, 25 + 12 * at)));
  }
  if (moves.some(Number.isNaN)) throw new Error('not run: a node has no movement');
  return { move: (node, axis) => moves[3 * node + axis], stress: tables.STRESS, strain: tables.TOSTRAIN };
}

module.exports = { Mesh, deck, start, read };
