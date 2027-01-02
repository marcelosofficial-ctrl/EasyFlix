// node rig.test.mjs : the web rig must give the same joints as the Python rig (rig.json) in every pose.
import { readFileSync } from 'node:fs';
import assert from 'node:assert/strict';
import { pose, POSES, mix } from './rig.js';
const ref = JSON.parse(readFileSync(new URL('../logo/final-crt-crab/rig.json', import.meta.url)));
for (const [name, p] of Object.entries(POSES)) {
  assert.deepEqual(p, ref.poses[name], name);
  const got = pose(p);
  for (const k of ['hips', 'knees', 'feet'])
    got[k].forEach((pt, i) => pt.forEach((v, j) => assert.ok(Math.abs(v - ref.points[name][k][i][j]) < 1e-9, `${name} ${k}`)));
}
assert.equal(mix({ crouch: 0 }, { crouch: 1, tilt: 4 }, 0.5).tilt, 2);
console.log('ok', Object.keys(POSES).length, 'poses match rig.json');
