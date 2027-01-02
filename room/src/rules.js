// What a room accepts and how it calculates. No Cloudflare and no state in here, so everything can be tested anywhere.

export const LIMITS = {
  people: 10,
  messageBytes: 4096,
  name: 24,
  title: 120,
  longestFilm: 24 * 60 * 60,
};

// Where the film is at this moment. `at` lies a little in the future after "play", so everyone starts together.
export function placeAt(anchor, now, length) {
  const place = anchor.place + (anchor.playing ? Math.max(0, now - anchor.at) / 1000 : 0);
  return length ? Math.min(place, length) : place;
}

// Control characters, invisible characters and the ones that turn the reading direction around.
const unseen = /[\p{Cc}\p{Cf}\p{Co}\p{Cn}\p{Cs}\p{Zl}\p{Zp}]+/gu;

export function cleanText(text, most) {
  if (typeof text !== 'string') return '';
  const plain = text.slice(0, 1000).replace(/\s+/g, ' ').replace(unseen, '').trim();
  return [...plain].slice(0, most).join('').trim();
}

const place = (v) => (typeof v === 'number' && v >= 0 && v <= LIMITS.longestFilm ? v : undefined);
const flag = (v) => (typeof v === 'boolean' ? v : undefined);
const moment = (v) => (Number.isFinite(v) ? v : undefined);
const person = (v) => (typeof v === 'string' && /^[a-z0-9]{8}$/.test(v) ? v : undefined);
const secret = (v) => (typeof v === 'string' && /^[A-Za-z0-9_-]{22}$/.test(v) ? v : undefined);
const name = (v) => cleanText(v, LIMITS.name) || undefined;
const picture = (v) => (typeof v === 'string' && /^[a-z]{2,16}$/.test(v) ? v : undefined);
const number = (v) => (v === null || v === undefined ? null : Number.isInteger(v) && v >= 0 && v < 100000 ? v : undefined);

function film(v) {
  if (v === null || typeof v !== 'object') return undefined;
  const checked = {
    // Says which title it is ("movie:tmdb:603"), never where a file is.
    key: typeof v.key === 'string' && /^[a-z0-9:._-]{3,120}$/.test(v.key) ? v.key : undefined,
    title: cleanText(v.title, LIMITS.title) || undefined,
    year: number(v.year),
    season: number(v.season),
    episode: number(v.episode),
    name: cleanText(v.name, LIMITS.title) || null,
    length: v.length === null || v.length === undefined ? null : place(v.length),
  };
  return Object.values(checked).includes(undefined) ? undefined : checked;
}

// A field that may be missing: the check only counts when something is there.
const maybe = (check) => (v) => (v === undefined || v === null ? null : check(v));

const messages = new Map(Object.entries({
  hello: { v: number, key: maybe(secret), host: maybe(secret), session: maybe(secret), name, picture },
  time: { sent: moment },
  play: { place },
  pause: { place },
  jump: { place },
  stalled: { on: flag },
  film: { film },
  next: { film },
  stay: {},
  everyone: { on: flag },
  right: { person, on: flag },
  ask: {},
  remove: { person },
  lock: { on: flag },
  profile: { name, picture },
  end: {},
}));

/** A message with only known and checked fields, or null. */
export function readMessage(text) {
  if (typeof text !== 'string' || text.length > LIMITS.messageBytes) return null;
  let raw;
  try { raw = JSON.parse(text); } catch { return null; }
  const fields = raw === null || typeof raw !== 'object' ? undefined : messages.get(raw.t);
  if (!fields) return null;
  const message = { t: raw.t };
  for (const [field, check] of Object.entries(fields)) {
    const value = check(raw[field]);
    if (value === undefined) return null;
    message[field] = value;
  }
  return message;
}
