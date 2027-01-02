import test from 'node:test';
import assert from 'node:assert/strict';
import { Room, openRoom } from '../src/room.js';

const START = 1_800_000_000_000;
const film = { key: 'movie:tmdb:1', title: 'Night Ferry', year: 2026, season: null, episode: null, name: null, length: 5400 };
const part = (episode) => ({ key: `show:tmdb:7:1:${episode}`, title: 'Harbor Lights', year: 2024, season: 1, episode, name: `Part ${episode}`, length: 2400 });

// A room with a clock that only moves when the test says so, and friends whose letters are kept.
async function setUp() {
  const { secrets, state } = await openRoom(START);
  const world = { now: START, saved: 0 };
  const room = new Room(state, { now: () => world.now, save: () => { world.saved++; } });
  const enter = async (hello = {}) => {
    const line = { mail: [], closed: null, send: (text) => line.mail.push(JSON.parse(text)), close: (code, why) => { line.closed = why; } };
    room.connect(line);
    await room.receive(line, JSON.stringify({ t: 'hello', v: 1, key: secrets.key, name: 'Kai', picture: 'otter', ...hello }));
    line.say = (message) => room.receive(line, JSON.stringify(message));
    line.last = (kind) => line.mail.findLast((letter) => letter.t === kind);
    line.count = (kind) => line.mail.filter((letter) => letter.t === kind).length;
    line.me = line.last('welcome')?.you;
    line.session = line.last('welcome')?.session;
    return line;
  };
  const host = await enter({ host: secrets.host, name: 'Mika', picture: 'fox' });
  return { secrets, state, room, world, enter, host };
}

test('the secrets are long, and the room only keeps their fingerprints', async () => {
  const { secrets, state } = await openRoom(START);
  for (const secret of Object.values(secrets)) {
    assert.match(secret, /^[A-Za-z0-9_-]{22}$/);
    assert.ok(!JSON.stringify(state).includes(secret));
  }
  assert.notEqual(secrets.key, secrets.host);
});

test('a friend with the link is in at once, and everyone sees it', async () => {
  const { host, enter } = await setUp();
  await host.say({ t: 'film', film });
  const kai = await enter();
  const welcome = kai.last('welcome');
  assert.deepEqual(welcome.people.map((p) => [p.name, p.picture, p.host, p.control]), [['Mika', 'fox', true, true], ['Kai', 'otter', false, false]]);
  assert.deepEqual(welcome.film, film);
  assert.equal(welcome.anchor.playing, false);
  assert.equal(host.last('people').people.length, 2);
  assert.ok(!JSON.stringify(host.mail).includes(kai.session), 'nobody sees the session of someone else');
});

test('a wrong key, a wrong version and a first word that is not hello stay outside', async () => {
  const { enter, room, host } = await setUp();
  assert.equal((await enter({ key: 'A'.repeat(22) })).closed, 'link');
  assert.equal((await enter({ key: null })).closed, 'link');
  assert.equal((await enter({ host: 'A'.repeat(22), key: null })).closed, 'link');
  assert.equal((await enter({ v: 2 })).closed, 'version');
  const rude = { mail: [], send() {}, close: (code, why) => { rude.closed = why; } };
  room.connect(rude);
  await room.receive(rude, JSON.stringify({ t: 'play', place: 0 }));
  assert.equal(rude.closed, 'link');
  assert.equal(host.count('people'), 1);
});

test('ten people fit, the eleventh hears that the room is full', async () => {
  const { enter } = await setUp();
  for (let i = 2; i <= 10; i++) assert.equal((await enter({ name: `Friend ${i}` })).closed, null);
  assert.equal((await enter()).closed, 'full');
});

test('play starts a moment later for everyone at the same room time', async () => {
  const { host, enter, world } = await setUp();
  await host.say({ t: 'film', film });
  const kai = await enter();
  await host.say({ t: 'play', place: 0 });
  const anchor = kai.last('anchor').anchor;
  assert.deepEqual(host.last('anchor').anchor, anchor);
  assert.equal(anchor.playing, true);
  assert.ok(anchor.at > world.now && anchor.at <= world.now + 500);
  assert.equal(kai.last('anchor').by, host.me);
  assert.equal(kai.last('anchor').did, 'play');
});

test('pause stops where the person is, but only within one second of the room', async () => {
  const { host, world } = await setUp();
  await host.say({ t: 'film', film });
  await host.say({ t: 'play', place: 0 });
  world.now = host.last('anchor').anchor.at + 60_000;
  await host.say({ t: 'pause', place: 59.9 });
  assert.equal(host.last('anchor').anchor.place, 59.9);
  await host.say({ t: 'play', place: 59.9 });
  world.now = host.last('anchor').anchor.at + 10_000;
  await host.say({ t: 'pause', place: 12 });
  assert.equal(host.last('anchor').anchor.place, 69.9);
});

test('a jump keeps playing, and not past the end', async () => {
  const { host } = await setUp();
  await host.say({ t: 'film', film });
  await host.say({ t: 'play', place: 0 });
  await host.say({ t: 'jump', place: 9000 });
  assert.deepEqual([host.last('anchor').anchor.playing, host.last('anchor').anchor.place], [true, 5400]);
});

test('without the right nothing changes, and the person hears why', async () => {
  const { host, enter } = await setUp();
  await host.say({ t: 'film', film });
  const kai = await enter();
  const before = host.mail.length;
  for (const message of [{ t: 'play', place: 0 }, { t: 'pause', place: 0 }, { t: 'jump', place: 3 }, { t: 'film', film: part(1) }, { t: 'next', film: part(1) },
    { t: 'everyone', on: true }, { t: 'right', person: kai.me, on: true }, { t: 'remove', person: host.me }, { t: 'lock', on: true }, { t: 'end' }])
    await kai.say(message);
  assert.equal(host.mail.length, before);
  assert.equal(kai.count('no'), 10);
  assert.equal(kai.last('no').why, 'right');
  assert.ok(kai.last('no').anchor, 'the answer says where the film really is');
});

test('the switch for everyone, and a single right', async () => {
  const { host, enter } = await setUp();
  await host.say({ t: 'film', film });
  const kai = await enter();
  await host.say({ t: 'everyone', on: true });
  await kai.say({ t: 'play', place: 0 });
  assert.equal(host.last('anchor').by, kai.me);
  await host.say({ t: 'everyone', on: false });
  await kai.say({ t: 'pause', place: 0 });
  assert.equal(kai.last('no').why, 'right');
  await host.say({ t: 'right', person: kai.me, on: true });
  assert.equal(kai.last('people').people[1].control, true);
  await kai.say({ t: 'pause', place: 0 });
  assert.equal(host.last('anchor').did, 'pause');
  await host.say({ t: 'right', person: kai.me, on: false });
  assert.equal(kai.last('people').people[1].control, false);
});

test('a guest can ask once, the answer clears it', async () => {
  const { host, enter } = await setUp();
  const kai = await enter();
  await kai.say({ t: 'ask' });
  await kai.say({ t: 'ask' });
  assert.equal(host.last('people').people[1].asks, true);
  assert.equal(host.count('people'), 3);
  await host.say({ t: 'right', person: kai.me, on: true });
  assert.equal(host.last('people').people[1].asks, false);
});

test('a removed person is out, the old link and the old session are dead, the others stay', async () => {
  const { host, enter, secrets } = await setUp();
  const kai = await enter();
  const rin = await enter({ name: 'Rin' });
  await host.say({ t: 'remove', person: kai.me });
  assert.equal(kai.closed, 'removed');
  assert.equal(rin.closed, null);
  const fresh = host.last('link').key;
  assert.notEqual(fresh, secrets.key);
  assert.equal(rin.last('link').key, fresh);
  assert.equal(kai.count('link'), 0);
  assert.equal((await enter()).closed, 'link');
  assert.equal((await enter({ session: kai.session })).closed, 'link');
  assert.equal((await enter({ key: fresh })).closed, null);
});

test('while the new link is being made, nobody gets in without a key', async () => {
  const { enter, room } = await setUp();
  room.state.key = null;
  assert.equal((await enter({ key: null })).closed, 'link');
});

test('a connection that stalls again and again stops the film three times, then no more', async () => {
  const { enter, host } = await setUp();
  await host.say({ t: 'film', film });
  const kai = await enter();
  await host.say({ t: 'play', place: 0 });
  for (let i = 0; i < 5; i++) {
    await kai.say({ t: 'stalled', on: true });
    await kai.say({ t: 'stalled', on: false });
  }
  assert.equal(host.mail.filter((letter) => letter.did === 'wait').length, 3);
  assert.equal(host.last('anchor').anchor.playing, true);
});

test('whoever has been silent for too long is shown as gone', async () => {
  const { enter, host, world } = await setUp();
  const kai = await enter();
  world.now += 151_000;
  await host.say({ t: 'time', sent: 1 });
  assert.equal(kai.closed, 'quiet');
  assert.equal(host.last('people').people[1].here, false);
});

test('strangers who say nothing cannot fill the door', async () => {
  const { enter, room, world } = await setUp();
  const silent = Array.from({ length: 21 }, () => ({ send() {}, close(code, why) { this.closed = why; } }));
  for (const line of silent) room.connect(line);
  assert.equal(silent[20].closed, 'full');
  world.now += 11_000;
  assert.equal((await enter()).closed, null);
  assert.equal(silent[0].closed, 'link');
});

test('the host cannot be removed', async () => {
  const { host } = await setUp();
  await host.say({ t: 'remove', person: host.me });
  assert.equal(host.closed, null);
});

test('back after a break: the same person, with the same rights', async () => {
  const { host, enter, room } = await setUp();
  const kai = await enter();
  await host.say({ t: 'right', person: kai.me, on: true });
  room.disconnect(kai);
  assert.equal(host.last('people').people[1].here, false);
  const again = await enter({ key: null, session: kai.session, name: 'Kai' });
  assert.equal(again.me, kai.me);
  assert.deepEqual(host.last('people').people.map((p) => [p.here, p.control]), [[true, true], [true, true]]);
});

test('the same person from a second window replaces the first one', async () => {
  const { enter, host } = await setUp();
  const kai = await enter();
  const second = await enter({ session: kai.session });
  assert.equal(kai.closed, 'elsewhere');
  assert.equal(second.me, kai.me);
  assert.equal(host.last('people').people.length, 2);
  assert.equal(host.last('people').people[1].here, true);
});

test('a locked room lets nobody new in, but friends may come back', async () => {
  const { enter, host, room } = await setUp();
  const kai = await enter();
  await host.say({ t: 'lock', on: true });
  assert.equal((await enter({ name: 'Rin' })).closed, 'locked');
  room.disconnect(kai);
  assert.equal((await enter({ session: kai.session })).closed, null);
});

test('someone whose film stalls stops everyone, and it goes on when all are ready', async () => {
  const { enter, host, world } = await setUp();
  await host.say({ t: 'film', film });
  const kai = await enter();
  await host.say({ t: 'play', place: 0 });
  world.now += 20_000;
  await kai.say({ t: 'stalled', on: true });
  assert.deepEqual([host.last('anchor').anchor.playing, host.last('anchor').did, host.last('anchor').by], [false, 'wait', kai.me]);
  const held = host.last('anchor').anchor.place;
  world.now += 9_000;
  await kai.say({ t: 'stalled', on: false });
  assert.deepEqual([host.last('anchor').anchor.playing, host.last('anchor').anchor.place, host.last('anchor').did], [true, held, 'ready']);
});

test('the host can go on without the one who stalls, and a pause by the host stays a pause', async () => {
  const { enter, host, room } = await setUp();
  await host.say({ t: 'film', film });
  const kai = await enter();
  await host.say({ t: 'play', place: 0 });
  await kai.say({ t: 'stalled', on: true });
  await host.say({ t: 'play', place: 0 });
  assert.equal(host.last('anchor').anchor.playing, true);
  await host.say({ t: 'pause', place: 0 });
  await kai.say({ t: 'stalled', on: false });
  assert.equal(host.last('anchor').anchor.playing, false);
  await host.say({ t: 'play', place: 0 });
  await kai.say({ t: 'stalled', on: true });
  room.disconnect(kai);
  assert.equal(host.last('anchor').anchor.playing, true, 'nobody waits for someone who left');
});

test('next episode: ten seconds for everyone, and someone with control can stop it', async () => {
  const { enter, host, world } = await setUp();
  await host.say({ t: 'film', film: part(1) });
  const kai = await enter();
  await host.say({ t: 'next', film: part(2) });
  assert.deepEqual(kai.last('next'), { t: 'next', film: part(2), at: world.now + 10_000 });
  await host.say({ t: 'stay' });
  assert.deepEqual(kai.last('next'), { t: 'next', film: null, at: null });
  await host.say({ t: 'next', film: part(2) });
  await host.say({ t: 'film', film: part(2) });
  assert.deepEqual(kai.last('film').film, part(2));
  assert.deepEqual([kai.last('film').anchor.place, kai.last('film').anchor.playing], [0, false]);
  const late = await enter({ name: 'Rin' });
  assert.equal(late.last('welcome').next, null);
});

test('only the host chooses the film, also when everyone may control', async () => {
  const { enter, host } = await setUp();
  const kai = await enter();
  await host.say({ t: 'everyone', on: true });
  await kai.say({ t: 'film', film });
  assert.equal(kai.last('no').why, 'right');
});

test('a new name or picture shows at once', async () => {
  const { enter, host } = await setUp();
  const kai = await enter();
  await kai.say({ t: 'profile', name: 'Kai the Great', picture: 'panda' });
  assert.deepEqual([host.last('people').people[1].name, host.last('people').people[1].picture], ['Kai the Great', 'panda']);
});

test('the time is answered with arrival and sending, without saving or telling anyone', async () => {
  const { enter, host, world } = await setUp();
  const kai = await enter();
  const [saved, mail] = [world.saved, host.mail.length];
  world.now += 777;
  await kai.say({ t: 'time', sent: 42 });
  assert.deepEqual(kai.last('time'), { t: 'time', sent: 42, got: world.now, back: world.now });
  assert.deepEqual([world.saved, host.mail.length], [saved, mail]);
});

test('broken messages are ignored, a flood ends the connection', async () => {
  const { enter, host, room, world } = await setUp();
  const kai = await enter();
  const before = host.mail.length;
  for (const text of ['{', 'null', JSON.stringify({ t: 'pause', place: 'x' }), 'x'.repeat(9000)]) await room.receive(kai, text);
  assert.equal(host.mail.length, before);
  assert.equal(kai.closed, null);
  world.now += 60_000;
  for (let i = 0; i < 80; i++) await kai.say({ t: 'time', sent: i });
  assert.equal(kai.closed, 'flood');
});

test('the end: everyone hears it, nobody gets in again', async () => {
  const { enter, host, room } = await setUp();
  const kai = await enter();
  await host.say({ t: 'end' });
  assert.equal(kai.closed, 'ended');
  assert.equal(room.ended, true);
  assert.equal((await enter()).closed, 'ended');
});

test('the room ends ten minutes after the host left, and goes on when the host is back in time', async () => {
  const { enter, host, room, world, secrets } = await setUp();
  const kai = await enter();
  room.disconnect(host);
  assert.equal(room.endsAt, world.now + 600_000);
  world.now += 300_000;
  const back = await enter({ host: secrets.host, name: 'Mika' });
  assert.equal(back.me, host.me);
  assert.equal(room.endsAt, null);
  room.disconnect(back);
  world.now += 600_000;
  room.tick();
  assert.equal(kai.closed, 'ended');
});

test('a room survives being put to sleep: state from storage, people from their connections', async () => {
  const { host, enter, state, world } = await setUp();
  await host.say({ t: 'film', film });
  const kai = await enter();
  await host.say({ t: 'play', place: 0 });
  const awake = new Room(JSON.parse(JSON.stringify(state)), { now: () => world.now, save() {} });
  for (const line of [host, kai]) awake.resume(line, line.tag);
  await awake.receive(host, JSON.stringify({ t: 'pause', place: 0 }));
  assert.equal(kai.last('anchor').did, 'pause');
});
