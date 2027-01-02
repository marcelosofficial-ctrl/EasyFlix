// The part around the room, with a stand-in for Cloudflare. It proves our own code, not Cloudflare's: that needs the real service.
import test from 'node:test';
import assert from 'node:assert/strict';
import { registerHooks } from 'node:module';

registerHooks({
  resolve: (name, context, next) => (name === 'cloudflare:workers'
    ? { url: 'data:text/javascript,export class DurableObject { constructor(ctx, env) { this.ctx = ctx; this.env = env; } }', shortCircuit: true }
    : next(name, context)),
});

class Socket {
  mail = []; closed = null; #tag = null;
  send(text) { this.mail.push(JSON.parse(text)); }
  close(code, why) { this.closed = why; }
  serializeAttachment(tag) { this.#tag = structuredClone(tag); }
  deserializeAttachment() { return this.#tag; }
  last(kind) { return this.mail.findLast((letter) => letter.t === kind); }
}
globalThis.WebSocketPair = class { 0 = {}; 1 = new Socket(); };
const Plain = globalThis.Response;
globalThis.Response = class extends Plain {
  constructor(body, init) { super(body, init?.status === 101 ? { status: 200 } : init); }
};
const { default: worker, Door, MovieNight } = await import('../src/worker.js');

// One namespace of Durable Objects. sleep() forgets the object but keeps storage and sockets, like hibernation does.
function space(Kind, env) {
  const all = new Map();
  const wake = (id) => {
    const cell = all.get(id) ?? all.set(id, { storage: new Map(), sockets: [], alarm: null, object: null }).get(id);
    const storage = {
      get: async (key) => structuredClone(cell.storage.get(key)),
      put: async (key, value) => { cell.storage.set(key, structuredClone(value)); },
      deleteAll: async () => cell.storage.clear(),
      setAlarm: async (at) => { cell.alarm = at; },
      deleteAlarm: async () => { cell.alarm = null; },
    };
    if (!cell.object) {
      cell.object = new Kind({
        storage,
        blockConcurrencyWhile: (work) => { cell.ready = work(); },
        waitUntil: () => {},
        acceptWebSocket: (socket) => cell.sockets.push(socket),
        getWebSockets: () => cell.sockets.filter((socket) => socket.closed === null),
      }, env);
    }
    return cell;
  };
  return {
    all, wake,
    sleep: (id) => { all.get(id).object = null; },
    idFromName: (name) => name,
    newUniqueId: () => crypto.getRandomValues(new Uint8Array(32)).reduce((text, byte) => text + byte.toString(16).padStart(2, '0'), ''),
    idFromString: (text) => { if (!all.has(text)) throw new TypeError('not one of ours'); return text; },
    get: (id) => new Proxy({}, { get: (_, method) => async (...args) => { const cell = wake(id); await cell.ready; return cell.object[method](...args); } }),
  };
}

function cloud() {
  const env = {};
  env.ROOMS = space(MovieNight, env);
  env.DOOR = space(Door, env);
  const ask = (path, init) => worker.fetch(new Request(`https://room.example${path}`, init), env);
  const open = (from = '203.0.113.7', type = 'application/json') => ask('/api/rooms', { method: 'POST', body: '{}', headers: { 'content-type': type, 'cf-connecting-ip': from } });
  const enter = async (pass, name) => {
    await ask(`/api/rooms/${pass.room}/socket`, { headers: { upgrade: 'websocket' } });
    const cell = env.ROOMS.wake(pass.room);
    await cell.ready;
    const socket = cell.sockets.at(-1);
    await cell.object.webSocketMessage(socket, JSON.stringify({ t: 'hello', v: 1, key: pass.key, host: pass.host, name, picture: 'fox' }));
    return socket;
  };
  return { env, ask, open, enter };
}

test('opening gives a room and its secrets, and the address of the visitor is not kept', async () => {
  const { env, open } = cloud();
  const pass = await (await open()).json();
  assert.deepEqual(Object.keys(pass), ['room', 'key', 'host']);
  const stored = JSON.stringify([...env.DOOR.all.get('door').storage, ...env.ROOMS.all.get(pass.room).storage]);
  for (const secret of ['203.0.113.7', pass.key, pass.host]) assert.ok(!stored.includes(secret));
});

test('the door closes for one address, not for another', async () => {
  const { open } = cloud();
  for (let i = 0; i < 20; i++) assert.equal((await open()).status, 200);
  assert.equal((await open()).status, 429);
  assert.equal((await open('198.51.100.4')).status, 200);
});

test('a page of someone else, a made-up room and other addresses get nothing, and nothing wakes up', async () => {
  const { env, ask, open } = cloud();
  assert.equal((await open('203.0.113.7', 'text/plain')).status, 415);
  const socket = { headers: { upgrade: 'websocket' } };
  assert.equal((await ask(`/api/rooms/${'a'.repeat(64)}/socket`, socket)).status, 404);
  assert.equal((await ask('/api/rooms/door/socket', socket)).status, 404);
  assert.equal((await ask('/')).status, 404);
  assert.equal(env.ROOMS.all.size + env.DOOR.all.size, 0);
});

test('asleep and awake again: same people, same film, and the room goes on', async () => {
  const { env, open, enter } = cloud();
  const pass = await (await open()).json();
  const mika = await enter(pass, 'Mika');
  const kai = await enter({ ...pass, host: null }, 'Kai');
  const say = async (socket, message) => { const cell = env.ROOMS.wake(pass.room); await cell.ready; await cell.object.webSocketMessage(socket, JSON.stringify(message)); };
  await say(mika, { t: 'film', film: { key: 'movie:1', title: 'Night Ferry', length: 5400 } });
  env.ROOMS.sleep(pass.room);
  await say(mika, { t: 'play', place: 0 });
  assert.equal(kai.last('anchor').did, 'play');
  env.ROOMS.sleep(pass.room);
  await say(kai, { t: 'pause', place: 0 });
  assert.equal(kai.last('no').why, 'right');
});

test('without the host the alarm is set, and when it rings nothing is left', async () => {
  const { env, open, enter } = cloud();
  const pass = await (await open()).json();
  const cell = env.ROOMS.all.get(pass.room);
  assert.ok(cell.alarm > Date.now());
  const mika = await enter(pass, 'Mika');
  await new Promise(setImmediate);
  assert.equal(cell.alarm, null);
  const kai = await enter({ ...pass, host: null }, 'Kai');
  cell.object.webSocketClose(mika, 1006);
  await new Promise(setImmediate);
  assert.ok(cell.alarm > Date.now() + 590_000);
  cell.storage.get('state').hostGone -= 600_000;
  env.ROOMS.sleep(pass.room);
  env.ROOMS.wake(pass.room);
  await cell.ready;
  await cell.object.alarm();
  assert.equal(kai.closed, 'ended');
  assert.equal(cell.storage.size, 0);
  assert.equal((await enter({ ...pass, host: null }, 'Rin')).closed, 'ended');
});
