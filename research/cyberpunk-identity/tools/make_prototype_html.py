"""Writes ../prototype/index.html: the playable round-7 concept of the EasyFlix opening, driven by cue-sheet.json
(inlined, so it also works from a file). Concept only: the EasyFlix Claude Code chat builds the real one."""
import json, os

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'prototype')
CUES = json.load(open(os.path.join(OUT, 'cue-sheet.json')))

HTML = r"""<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>EasyFlix opening: playable concept</title>
<style>
  :root { color-scheme: dark; --t:#F8FAFF; --t2:#8E9AAD; --bg:#05060A; --line:#1A1D26; --violet:#7B6CFF; }
  * { box-sizing: border-box; }
  body { margin:0; background:var(--bg); color:var(--t); font:15px/1.5 system-ui, "Segoe UI", sans-serif; }
  main { max-width:1100px; margin:0 auto; padding:28px 20px 48px; }
  h1 { font-size:22px; font-weight:620; letter-spacing:-0.01em; margin:0 0 6px; }
  p { color:var(--t2); margin:0 0 14px; }
  .wrap { position:relative; width:100%; aspect-ratio:16/9; background:#000; border:1px solid var(--line); overflow:hidden; cursor:pointer; }
  #stage { position:absolute; left:0; top:0; width:1600px; height:900px; transform-origin:0 0; background:#000; }
  #stage img { position:absolute; left:0; top:0; width:1600px; height:900px; opacity:0; pointer-events:none; will-change:opacity, transform; }
  #stage img.add { mix-blend-mode:screen; }
  .bar { display:flex; flex-wrap:wrap; gap:10px; align-items:center; margin:14px 0 6px; }
  button { font:inherit; color:var(--t); background:#12141B; border:1px solid #2A2F3B; padding:8px 14px; cursor:pointer; }
  button.primary { background:var(--violet); border-color:var(--violet); color:#fff; }
  button:active { transform:scale(.97); }
  label { color:var(--t2); display:flex; gap:6px; align-items:center; }
  #clock { color:var(--t2); font:13px ui-monospace, monospace; margin-left:auto; }
  table { border-collapse:collapse; width:100%; margin-top:18px; font-size:13.5px; }
  td, th { border-bottom:1px solid var(--line); padding:6px 8px; text-align:left; vertical-align:top; }
  th { color:var(--t2); font-weight:500; }
</style>
</head>
<body>
<main>
  <h1>EasyFlix opening: playable concept (version A)</h1>
  <p>A reference for your Claude Code chat, which makes its own version so you can compare both. Click the picture to skip, as in the app.</p>
  <div class="wrap" id="wrap"><div id="stage"></div></div>
  <div class="bar">
    <button class="primary" id="playSound">Play with sound</button>
    <button id="playSilent">Play without sound</button>
    <label><input type="checkbox" id="cold"> Slow first start (about 3 s)</label>
    <label><input type="checkbox" id="slow"> Slow motion (4×)</label>
    <span id="clock">0 ms</span>
  </div>
  <p id="note"></p>
  <table id="beats"><tr><th>ms</th><th>What happens</th></tr></table>
</main>
<script>
const C = __CUES__;
const stage = document.getElementById('stage'), wrap = document.getElementById('wrap');
const fit = () => { stage.style.transform = `scale(${wrap.clientWidth / 1600})`; };
addEventListener('resize', fit); fit();

const L = {};
for (const l of C.layers) {
  const im = new Image(); im.src = 'layers/' + l.file; im.alt = '';
  if (l.blend === 'screen') im.className = 'add';
  stage.appendChild(im); L[l.id] = im;
}
const clamp = (v, a = 0, b = 1) => Math.min(b, Math.max(a, v));
const lerp = (k, t) => {                       // piecewise linear over [[t, v], ...]
  if (t <= k[0][0]) return k[0][1];
  for (let i = 1; i < k.length; i++) if (t <= k[i][0]) {
    const [t0, v0] = k[i - 1], [t1, v1] = k[i];
    return t1 === t0 ? v1 : v0 + (v1 - v0) * (t - t0) / (t1 - t0);
  }
  return k[k.length - 1][1];
};
const on = id => C.layers.find(l => l.id === id).on;
const spring = (t, f, z) => t < 0 ? 0 : Math.exp(-z * t) * Math.cos(2 * Math.PI * f * t);   // damped, t in s
const flick = t => (t >= 60 && t < 110) || (t >= 150 && t < 190);
const [pvx, pvy] = C.px.tv_pivot, [ty0, ty1] = C.px.title_y, [px0, px1] = C.px.play_x;
const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;

function frame(t, hold) {                       // t = scene ms
  const b = lerp(C.brightness, t), light = t >= 230 ? b : 0;
  let tilt = 0, bob = 0;
  if (t < 230) tilt = (t >= 60 && t < 110 ? 1.5 : 0) + (t >= 150 && t < 190 ? -1.2 : 0);
  if (t >= 660) { const s = (t - 660) / 1000; tilt = -4 * spring(s, 3.2, 9); bob = 1.4 * 3 * spring(s, 3.2, 9); }
  const tv = `translateY(${-bob}px) rotate(${tilt}deg)`;
  const tvFade = t < 660 ? 1 : clamp(1 - (t - 660) / 140);
  for (const id of ['tv-off', 'tv-flicker', 'tv-on', 'play', 'antenna-glow']) L[id].style.transformOrigin = `${pvx}px ${pvy}px`, L[id].style.transform = tv;
  L['antenna-glow'].style.opacity = t < 900 ? 1 : clamp(1 - (t - 900) / 150);
  L['tv-off'].style.opacity = tvFade;
  L['tv-flicker'].style.opacity = flick(t) ? 1 : 0;
  L['tv-on'].style.opacity = clamp((light - 0.3) / 0.6) * tvFade;
  L['room'].style.opacity = t < 800 ? light * 0.9 : 0;
  const beamOn = t >= 330 && t < 660 ? b : 0;
  L['beam'].style.opacity = beamOn;
  L['title'].style.opacity = beamOn;
  const rv = clamp((t - 330) / 120), yCut = ty0 + (ty1 - ty0) * rv;
  L['title'].style.clipPath = `inset(0 0 ${900 - yCut}px 0)`;
  L['beam'].style.clipPath = `inset(0 0 ${900 - yCut}px 0)`;
  const pl = clamp((t - 450) / 110), xCut = px0 + (px1 - px0) * pl;
  L['play'].style.opacity = t >= 450 && t < 660 ? clamp(light * 1.2) : 0;
  L['play'].style.clipPath = `inset(0 ${1600 - xCut}px 0 0)`;
  for (const id of ['title-broken-1', 'title-broken-2']) {
    const o = lerp(on(id), t) * (t < 760 ? 1 : 0);
    L[id].style.opacity = o;
    L[id].style.transform = o ? `translate(${(Math.random() - .5) * 26}px, ${(Math.random() - .5) * 8}px)` : 'none';
  }
  const bs = clamp((t - 660) / 140);
  L['burst'].style.opacity = t >= 660 ? clamp(1 - (t - 700) / 100) : 0;
  L['burst'].style.transform = `scale(${1 + 0.35 * bs})`; L['burst'].style.transformOrigin = '800px 420px';
  L['dive'].style.opacity = lerp(on('dive'), t);
  L['dive'].style.transform = `scale(${1 + 1.2 * clamp((t - 740) / 180)})`; L['dive'].style.transformOrigin = '800px 450px';
  L['storm'].style.opacity = t >= 1170 ? clamp(1 - (t - 1170) / 40) : lerp(on('storm'), t);
  L['storm'].style.transform = `translateX(${-((hold || 0) + Math.max(0, t - 880)) * 0.25}px) scale(1.2)`;
  L['overwhelm'].style.opacity = lerp(on('overwhelm'), t);
  L['reveal'].style.opacity = lerp(on('reveal'), t);
  L['app'].style.opacity = lerp(on('app'), t);
  L['app'].style.transform = `scale(${1.02 - 0.02 * clamp((t - 1170) / 180)})`;
}

let ctx, buffers = {}, playing = false, holdLoop = null;
async function loadSound() {
  ctx = ctx || new AudioContext();
  await Promise.all(C.sound.cues.map(async c => {
    if (buffers[c.file]) return;
    const r = await fetch('sound/' + c.file); buffers[c.file] = await ctx.decodeAudioData(await r.arrayBuffer());
  }));
}
function playCue(file, gain, rate, loop) {
  const s = ctx.createBufferSource(), g = ctx.createGain();
  s.buffer = buffers[file]; s.playbackRate.value = rate; s.loop = !!loop; g.gain.value = gain;
  s.connect(g).connect(ctx.destination); s.start(); return { s, g };
}

async function run(withSound) {
  if (playing) return;
  playing = true;
  const slow = document.getElementById('slow').checked ? 4 : 1;
  const readyAt = document.getElementById('cold').checked ? 3100 : 1150;   // measured warm 1.0-1.2 s, cold ~3.1 s
  document.getElementById('note').textContent = withSound ? 'Playing with sound.' : 'Playing without sound.';
  if (withSound) { try { await loadSound(); await ctx.resume(); } catch (e) { withSound = false; document.getElementById('note').textContent = 'Sound could not load here, so this plays without sound.'; } }
  const fired = new Set();
  let skip = false; wrap.onclick = () => { skip = true; };
  if (reduced) { frame(560); await new Promise(r => setTimeout(r, readyAt)); frame(1400); playing = false; return; }
  const t0 = performance.now();
  let holdStart = null, holdMs = 0;
  const step = now => {
    const real = (now - t0) / slow;               // real ms since launch
    let t = real - holdMs;
    if (skip) { t = Math.max(t, real >= readyAt ? 1170 : 1000); }
    if (t >= C.gate_ms && real < readyAt) {        // app still loading: hold in the storm
      if (holdStart === null) { holdStart = real; if (withSound) holdLoop = playCue('hold-loop.wav', 0.4, 1, true); }
      holdMs = real - C.gate_ms; t = C.gate_ms;
    } else if (holdStart !== null && holdLoop) { holdLoop.g.gain.setTargetAtTime(0, ctx.currentTime, 0.07); holdLoop = null; }
    if (withSound) for (const c of C.sound.cues) if (typeof c.t === 'number' && !fired.has(c) && t >= c.t && !skip) { fired.add(c); playCue(c.file, c.gain, 1 / slow); }
    frame(t, holdMs);
    document.getElementById('clock').textContent = `${Math.round(t)} ms scene · ${Math.round(real)} ms since launch${holdStart !== null && real < readyAt ? ' · holding (still loading)' : ''}`;
    if (t < C.end_ms) requestAnimationFrame(step); else { playing = false; wrap.onclick = null; }
  };
  requestAnimationFrame(step);
}
document.getElementById('playSound').onclick = () => run(true);
document.getElementById('playSilent').onclick = () => run(false);
frame(0);
const beats = [[0, 'Dark; only the antenna light glows. CRT cold-start sound.'], [60, 'The glass flickers like an old bulb. The room stays dark.'],
  [230, 'It catches; the room and the stand light up.'], [330, 'The beam leaves the whole glass; EASYFLIX scans onto the floor.'],
  [450, 'The prism play lines draw in.'], [660, 'The play explodes out: glass break and electric burst. The TV kicks back.'],
  [660, 'The title glitches like a broken projector.'], [740, 'The dive into the light lines: swell and wind.'],
  [1000, 'Gate: holds here only while the app is still loading.'], [1170, 'The app appears inside the storm.'], [1300, 'Usable.']];
const tb = document.getElementById('beats');
for (const [ms, w] of beats) tb.insertAdjacentHTML('beforeend', `<tr><td>${ms}</td><td>${w}</td></tr>`);
</script>
</body>
</html>
"""

open(os.path.join(OUT, 'index.html'), 'w').write(HTML.replace('__CUES__', json.dumps(CUES)))
print('ok prototype html')
