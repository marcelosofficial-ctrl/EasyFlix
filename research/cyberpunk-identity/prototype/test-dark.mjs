// node test-dark.mjs : runs the opening's frame code for every millisecond and checks the light rules.
import { readFileSync } from 'node:fs';
import assert from 'node:assert/strict';
const html = readFileSync(new URL('./index.html', import.meta.url), 'utf8');
let js = html.slice(html.indexOf('<script>') + 8, html.indexOf('let ctx, buffers'));
const el = () => ({ style: {}, appendChild() {}, setAttribute() {}, insertAdjacentHTML() {}, set src(v) {}, set alt(v) {}, className: '', clientWidth: 1100 });
globalThis.document = { getElementById: () => el(), createElement: () => el(), createElementNS: () => el() };
globalThis.Image = function () { return el(); };
globalThis.addEventListener = () => {};
globalThis.matchMedia = () => ({ matches: false });
const frame = new Function(js + '; return { frame, C };')();
const C = frame.C;
const screenLit = ['room', 'beam', 'title', 'on', 'play'];
let checked = 0;
for (let t = 0; t <= C.end_ms; t++) {
  const O = frame.frame(t);
  const steady = t >= C.light_on_ms && t < 760;
  if (!steady) for (const k of screenLit) assert.equal(O[k], 0, `${k} must be dark at ${t} ms`);
  if (t < 760) for (const k of ['b1', 'b2', 'fly', 'win', 'app', 'shards', 'crack', 'streak', 'storm']) assert.equal(O[k] || 0, 0, `${k} must not show before the breakout, ${t} ms`);
  if (t < 900) assert.equal(O.ant, 1, `the antenna light stays on, ${t} ms`);
  if (t < 900) assert.equal(O.glow, 1, `the antenna glow stays on, ${t} ms`);
  checked++;
}
// two clear flickers before the breakout, with dark between them
const flick = [...Array(760).keys()].map(t => frame.frame(t).flick);
const starts = flick.filter((v, i) => v === 1 && (i === 0 || flick[i - 1] === 0)).length;
assert.ok(starts >= 2, 'the TV flickers at least twice before the breakout');
console.log(`ok: ${checked} frames checked, ${starts} flickers before the breakout, nothing but the antenna lit while the glass is off`);
