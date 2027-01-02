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
const frame = new Function(js + '; return { frame, dive, diveSVG, C };')();
const C = frame.C;
const screenLit = ['room', 'beam', 'title', 'on', 'play'];
let checked = 0, dark = 0, diveFrames = 0;
const E = C.dive, [cx, cy] = C.px.centroid;
const ring = [...Array(12).keys()].map(i => [cx + 40 * Math.cos(i * Math.PI / 6), cy + 40 * Math.sin(i * Math.PI / 6)]);
function inTri(D, x, y) {   // inside the play aperture at time t
  const P = E.tri.map(([px, py]) => [cx + (px - cx) * D.sA, cy + D.lift + (py - cy) * D.sA]);
  const side = (a, b) => (b[0] - a[0]) * (y - a[1]) - (b[1] - a[1]) * (x - a[0]);
  const s = [side(P[0], P[1]), side(P[1], P[2]), side(P[2], P[0])];
  return s.every(v => v >= 0) || s.every(v => v <= 0);
}
function covered(D, x, y) {  // is screen point (x, y) inside a strand that shows the app at full brightness
  if (!inTri(D, x, y)) return false;
  for (const [y0, y1, k] of E.strands) {
    if (!(D.op[k] > 0.5)) continue;
    const s = D.s[k], half = D.w / 2, Y0 = cy + D.lift + (y0 - cy) * s - half, Y1 = cy + D.lift + (y1 - cy) * s + half;
    const X0 = cx + (-E.reach_px) * s - half, X1 = cx + E.reach_px * s + half;
    if (y >= Y0 && y <= Y1 && x >= X0 && x <= X1) return true;
  }
  return false;
}
for (let t = 0; t <= C.end_ms; t++) {
  const O = frame.frame(t);
  const steady = t >= C.light_on_ms && t < 760;
  if (!steady) for (const k of screenLit) assert.equal(O[k], 0, `${k} must be dark at ${t} ms`);
  if (t < 760) for (const k of ['b1', 'b2', 'dive', 'app', 'shards', 'crack']) assert.equal(O[k] || 0, 0, `${k} must not show before the breakout, ${t} ms`);
  if (t >= 760 && t < C.usable_ms) {
    const D = frame.dive(t), lit = Math.max(D.bg, covered(D, cx, cy) ? 1 : 0);
    assert.ok(lit >= 0.2, `the centre must never be black, ${t} ms`);
    for (const [x, y] of ring) assert.ok(D.bg >= 0.2 || covered(D, x, y), `near the centre must not be black, ${t} ms`);
    dark = Math.max(dark, 1 - lit); diveFrames++;
  }
  if (t < 900) assert.equal(O.ant, 1, `the antenna light stays on, ${t} ms`);
  if (t < 900) assert.equal(O.glow, 1, `the antenna glow stays on, ${t} ms`);
  checked++;
}
// two clear flickers before the breakout, with dark between them
const flick = [...Array(760).keys()].map(t => frame.frame(t).flick);
const starts = flick.filter((v, i) => v === 1 && (i === 0 || flick[i - 1] === 0)).length;
assert.ok(starts >= 2, 'the TV flickers at least twice before the breakout');
// the last dive frame is fully covered by strands, so the switch to the app is seamless (no fade)
const last = frame.dive(C.usable_ms - 1);
for (let y = 0; y <= 900; y += 25) for (let x = 0; x <= 1600; x += 25) assert.ok(covered(last, x, y), `the strands cover the whole frame before the app takes over (${x}, ${y})`);
console.log(`ok: ${diveFrames} dive frames never black at the centre; the strands cover the frame before the app takes over`);
console.log(`ok: ${checked} frames checked, ${starts} flickers before the breakout, nothing but the antenna lit while the glass is off`);
