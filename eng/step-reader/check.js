// ADR-0273 (phase P0.226, TASK-0592): node eng/step-reader/check.js <folder>
// Reads each STEP file of <folder>/samples.json with Open CASCADE Technology (occt-import-js, a WebAssembly build of
// OCCT) and fails when a file does not read, when its count of solids or of faces differs from the list, when a face has no
// triangle, or when the signed volume of the triangles of Open CASCADE is more than 0.5 % from the exact volume of the list.
// A sample with a colour fails when a solid does not have it, to 1 step of 255 (ADR-0898).
// A face on the wrong side of its loops, or a curved face that turns the wrong way, changes the volume. StepSampleFilesTests writes the folder when STEP_SAMPLES_DIR names it.
"use strict";
const fs = require("fs");
const path = require("path");

// The signed volume of the triangles of one mesh: the sum of p0 . (p1 x p2) / 6.
function Volume(mesh) {
  const p = mesh.attributes.position.array;
  const index = mesh.index.array;
  let sum = 0;
  for (let i = 0; i < index.length; i += 3) {
    const [a, b, c] = [index[i] * 3, index[i + 1] * 3, index[i + 2] * 3];
    sum += (p[a] * ((p[b + 1] * p[c + 2]) - (p[b + 2] * p[c + 1])))
      + (p[a + 1] * ((p[b + 2] * p[c]) - (p[b] * p[c + 2])))
      + (p[a + 2] * ((p[b] * p[c + 1]) - (p[b + 1] * p[c])));
  }
  return sum / 6;
}

// Open CASCADE reads the numbers of COLOUR_RGB as sRGB and gives linear values. This gives the sRGB values from 0 to 255.
function Srgb(linear) {
  return linear.map(v => Math.round(255 * (v <= 0.0031308 ? 12.92 * v : (1.055 * (v ** (1 / 2.4))) - 0.055)));
}

async function main() {
  const folder = process.argv[2];
  if (!folder) throw new Error("Give the folder of the STEP files.");
  const list = JSON.parse(fs.readFileSync(path.join(folder, "samples.json"), "utf8"));
  if (list.length === 0) throw new Error("The list of the samples is empty.");
  const occt = await require("occt-import-js")();
  const faults = [];
  for (const sample of list) {
    const content = new Uint8Array(fs.readFileSync(path.join(folder, sample.file)));
    const result = occt.ReadStepFile(content, null);
    if (!result.success) {
      faults.push(`${sample.file}: Open CASCADE did not read the file.`);
      continue;
    }

    const solids = result.meshes.length;
    const faces = result.meshes.reduce((sum, mesh) => sum + mesh.brep_faces.length, 0);
    const empty = result.meshes.reduce((sum, mesh) => sum + mesh.brep_faces.filter(face => face.last < face.first).length, 0);
    const volume = result.meshes.reduce((sum, mesh) => sum + Volume(mesh), 0);
    const line = `${sample.file}: ${solids} solids, ${faces} faces, volume ${volume.toFixed(3)}`;
    if (solids !== sample.solids || faces !== sample.faces || empty !== 0 || !(Math.abs(volume - sample.volume) <= 0.005 * sample.volume))
      faults.push(`${line}, ${empty} faces with no triangle; the list gives ${sample.solids} solids, ${sample.faces} faces, volume ${sample.volume.toFixed(3)}.`);
    else if (sample.colour && !result.meshes.every(mesh => mesh.color && Srgb(mesh.color).every((v, i) => Math.abs(v - parseInt(sample.colour.substr(1 + (2 * i), 2), 16)) <= 1)))
      faults.push(`${line}; the list gives the colour ${sample.colour}, and the reader gives ${JSON.stringify(result.meshes.map(mesh => mesh.color && Srgb(mesh.color)))}.`);
    else
      console.log(`pass  ${line}${sample.colour ? `, colour ${sample.colour}` : ""}`);
  }

  for (const fault of faults) console.log(`FAIL  ${fault}`);
  console.log(`${list.length - faults.length} of ${list.length} files read as the list gives.`);
  process.exitCode = faults.length === 0 ? 0 : 1;
}

main().catch(error => { console.error(error); process.exitCode = 1; });
