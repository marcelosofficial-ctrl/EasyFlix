// EasyFlix crab-leg rig for the web intro. Same numbers and maths as logo/final-crt-crab/rig.json
// (tools/make_crab.py), so the browser legs match the Windows app. Units: the 100x100 mark box, y down.
export const RIG = {
  body: { x: 14, y: 16, w: 72, h: 58 },
  hips: [[19, 72], [81, 72]], thigh: 12, shin: 20,
  tips: [[4, 90], [96, 90]], floor: 90.5, drop: 8,
};

export const POSES = {
  rest: { crouch: 0.7 }, stand: { crouch: 0 }, nod: { crouch: 0.15, tilt: -6 },
  anticipate: { crouch: 1, squash: 0.4, spread: 1.5 }, jump: { lift: 8, feet_lift: 3, tilt: 4 },
  land: { crouch: 0.85, squash: 0.7, spread: 2 },
};

// side -1 = left leg, +1 = right leg; the knee folds outward and up.
function ik(hip, tip, side) {
  const dx = tip[0] - hip[0], dy = tip[1] - hip[1];
  const d = Math.min(Math.hypot(dx, dy), RIG.thigh + RIG.shin - 1e-3);
  const c = (RIG.thigh ** 2 + d * d - RIG.shin ** 2) / (2 * RIG.thigh * d);
  const a = Math.atan2(dy, dx) - side * Math.acos(Math.max(-1, Math.min(1, c)));
  return [hip[0] + RIG.thigh * Math.cos(a), hip[1] + RIG.thigh * Math.sin(a)];
}

// Returns the body transform and the joint points for one pose. Blend two poses by blending their params.
export function pose({ crouch = 0, lift = 0, tilt = 0, squash = 0, feet_lift = 0, spread = 0 } = {}) {
  const { x, y, w, h } = RIG.body, cx = x + w / 2, cy = y + h / 2, dy = crouch * RIG.drop - lift;
  const th = tilt * Math.PI / 180, cos = Math.cos(th), sin = Math.sin(th);
  const bodyPt = ([px, py]) => {
    const bx = (px - cx) * (1 + 0.06 * squash), by = (py - cy) * (1 - 0.12 * squash);
    return [cx + bx * cos - by * sin, cy + bx * sin + by * cos + dy];
  };
  const hips = RIG.hips.map(bodyPt), up = lift * 0.75 + feet_lift;
  const feet = [[RIG.tips[0][0] - spread, RIG.tips[0][1] - up], [RIG.tips[1][0] + spread, RIG.tips[1][1] - up]];
  const knees = [ik(hips[0], feet[0], -1), ik(hips[1], feet[1], 1)];
  const bodyTransform = `translate(${cx} ${cy + dy}) rotate(${tilt}) scale(${1 + 0.06 * squash} ${1 - 0.12 * squash}) translate(${-cx} ${-cy})`;
  return { hips, knees, feet, bodyTransform };
}

export const mix = (a, b, t) => Object.fromEntries(
  [...new Set([...Object.keys(a), ...Object.keys(b)])].map(k => [k, (a[k] ?? 0) + ((b[k] ?? 0) - (a[k] ?? 0)) * t]));
