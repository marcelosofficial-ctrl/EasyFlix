import { LIMITS, placeAt, readMessage } from './rules.js';

const LEAD = 300;                 // ms until "play" counts, so it reaches everyone first
const COUNTDOWN = 10_000;         // ms before the next episode
const HOST_MAY_BE_GONE = 600_000;
const QUIET = 150_000;            // everyone asks for the time once a minute
const SAY_HELLO_WITHIN = 10_000;
const STALLS = { most: 3, within: 300_000 };
const BURST = 40;
const PER_SECOND = 4;
const CLOSED = 4000;

const encode = (bytes) => btoa(String.fromCharCode(...bytes)).replaceAll('+', '-').replaceAll('/', '_').replaceAll('=', '');
const newSecret = () => encode(crypto.getRandomValues(new Uint8Array(16)));
const newPerson = () => [...crypto.getRandomValues(new Uint8Array(8))].map((byte) => 'abcdefghijkmnpqrstuvwxyz23456789'[byte % 32]).join('');
export const fingerprint = async (text) => encode(new Uint8Array(await crypto.subtle.digest('SHA-256', new TextEncoder().encode(text))));

/** A new room. The secrets go to the host, the state only holds their fingerprints. */
export async function openRoom(now) {
  const secrets = { key: newSecret(), host: newSecret() };
  return {
    secrets,
    state: {
      key: await fingerprint(secrets.key),
      host: await fingerprint(secrets.host),
      hostGone: now,
      ended: false,
      locked: false,
      everyone: false,
      people: [],
      film: null,
      next: null,
      held: false,
      anchor: { playing: false, place: 0, at: now, seq: 0 },
    },
  };
}

/**
 * One movie night. Knows nothing of Cloudflare: it gets a clock, a way to save, and lines to people.
 * A line has send(text), close(code, why) and keeps the tag the room gives it.
 */
export class Room {
  #lines = new Set();

  constructor(state, { now, save }) {
    this.state = state;
    this.now = now;
    this.save = save;
  }

  get ended() { return this.state.ended; }
  get endsAt() { return this.state.ended || this.state.hostGone === null ? null : this.state.hostGone + HOST_MAY_BE_GONE; }

  connect(line) {
    const strangers = () => [...this.#lines].filter((other) => !other.tag);
    for (const other of strangers()) if (this.now() - other.since > SAY_HELLO_WITHIN) this.#close(other, 'link');
    if (strangers().length >= 2 * LIMITS.people) return line.close(CLOSED, 'full');
    this.#add(line);
  }

  /** After the room slept: the connection is still there, with the tag it got when it came in. */
  resume(line, tag) {
    line.tag = tag;
    this.#add(line);
  }

  disconnect(line, leftForGood = false) {
    if (!this.#lines.delete(line)) return;
    const person = this.#person(line.tag);
    if (!person || this.#lineOf(person)) return;
    if (this.#isHost(person)) this.state.hostGone = this.now();
    else if (leftForGood) this.state.people = this.state.people.filter((other) => other !== person);
    person.waiting = false;
    this.#tellPeople();
    this.#goOnWhenReady(person);
    this.save();
  }

  tick() {
    if (this.endsAt !== null && this.now() >= this.endsAt) this.#end();
  }

  async receive(line, text) {
    if (!this.#lines.has(line)) return;
    const now = this.now();
    line.tokens = Math.min(BURST, line.tokens + ((now - line.seen) / 1000) * PER_SECOND) - 1;
    line.seen = now;
    if (line.tokens < 0) return this.#drop(line, 'flood');

    const message = readMessage(text);
    if (!line.tag) return message?.t === 'hello' ? this.#enter(line, message) : this.#close(line, 'link');
    const person = this.#person(line.tag);
    if (!message || !person || message.t === 'hello') return;
    if (message.t === 'time') {
      line.send(JSON.stringify({ t: 'time', sent: message.sent, got: now, back: this.now() }));
      for (const other of [...this.#lines]) if (now - other.seen > QUIET) this.#drop(other, 'quiet');
      return;
    }
    if (!this.#may(person, message.t)) {
      line.send(JSON.stringify({ t: 'no', why: 'right', what: message.t, anchor: this.state.anchor }));
      return;
    }
    await this.#do(person, message);
    if (!this.ended) this.save();
  }

  #do(person, message) {
    const { state } = this;
    switch (message.t) {
      case 'play':
        if (state.anchor.playing) return;
        state.held = false;
        return this.#move(true, this.#agreed(message.place), person, 'play');
      case 'pause':
        if (!state.anchor.playing && !state.held) return;
        state.held = false;
        return this.#move(false, this.#agreed(message.place), person, 'pause');
      case 'jump':
        return this.#move(state.anchor.playing, Math.min(message.place, state.film?.length ?? Infinity), person, 'jump');
      case 'stalled':
        return message.on ? this.#wait(person) : this.#ready(person);
      case 'film':
        Object.assign(state, { film: message.film, next: null, held: false, anchor: { playing: false, place: 0, at: this.now(), seq: state.anchor.seq + 1 } });
        for (const other of state.people) other.waiting = false;
        return this.#tell({ t: 'film', film: state.film, anchor: state.anchor, by: person.id });
      case 'next':
        state.next = { film: message.film, at: this.now() + COUNTDOWN };
        return this.#tell({ t: 'next', ...state.next });
      case 'stay':
        state.next = null;
        return this.#tell({ t: 'next', film: null, at: null });
      case 'everyone':
        state.everyone = message.on;
        return this.#tellPeople();
      case 'lock':
        state.locked = message.on;
        return this.#tellPeople();
      case 'right': {
        const other = this.#guest(message.person);
        if (!other) return;
        Object.assign(other, { control: message.on, asks: false });
        return this.#tellPeople();
      }
      case 'ask':
        if (person.asks || this.#controls(person)) return;
        person.asks = true;
        return this.#tellPeople();
      case 'remove':
        return this.#remove(this.#guest(message.person));
      case 'profile':
        Object.assign(person, { name: message.name, picture: message.picture });
        return this.#tellPeople();
      case 'end':
        return this.#end();
    }
  }

  async #enter(line, hello) {
    // All waiting happens here, before anything is read from the state.
    const [key, host, session] = await Promise.all([hello.key, hello.host, hello.session].map((secret) => secret && fingerprint(secret)));
    const mySession = newSecret();
    const mySessionPrint = await fingerprint(mySession);
    const { state } = this;
    if (!this.#lines.has(line) || line.tag) return;

    if (hello.v !== 1) return this.#close(line, 'version');
    if (this.ended) return this.#close(line, 'ended');
    const isHost = host === state.host;
    let person = isHost ? state.people.find((other) => other.host) : state.people.find((other) => session && other.session === session);
    if (!isHost && !person) {
      if (!key || key !== state.key) return this.#close(line, 'link');
      if (state.locked) return this.#close(line, 'locked');
    }
    const guestsHere = state.people.filter((other) => !other.host && other !== person && this.#lineOf(other)).length;
    if (!isHost && !person?.host && guestsHere + 1 >= LIMITS.people) return this.#close(line, 'full');

    const old = person && this.#lineOf(person);
    if (!person) {
      person = { id: newPerson(), host: isHost, control: false, asks: false, waiting: false, stalls: [] };
      state.people.push(person);
      // Only so many are remembered: whoever has been gone the longest makes room.
      while (state.people.length > LIMITS.people)
        state.people.splice(state.people.findIndex((other) => other !== person && !other.host && !this.#lineOf(other)), 1);
    }
    Object.assign(person, { name: hello.name, picture: hello.picture, session: mySessionPrint });
    line.tag = person.id;
    if (old) this.#close(old, 'elsewhere');
    if (person.host) state.hostGone = null;

    line.send(JSON.stringify({
      t: 'welcome', you: person.id, session: mySession, now: this.now(),
      film: state.film, anchor: state.anchor, next: state.next, ...this.#people(),
    }));
    this.#tellPeople();
    this.save();
  }

  async #remove(person) {
    if (!person) return;
    const line = this.#lineOf(person);
    this.state.people = this.state.people.filter((other) => other !== person);
    if (line) this.#close(line, 'removed');
    this.#goOnWhenReady(person);
    const key = newSecret();
    // Dead at once. The new one works as soon as its fingerprint is there.
    this.state.key = null;
    this.state.key = await fingerprint(key);
    this.#tell({ t: 'link', key });
    this.#tellPeople();
    this.save();
  }

  #end() {
    this.state.ended = true;
    for (const line of [...this.#lines]) this.#close(line, 'ended');
    this.save();
  }

  #wait(person) {
    if (person.waiting) return;
    person.waiting = true;
    // Someone with a broken connection must not stop the film again and again.
    person.stalls = [...person.stalls.filter((when) => this.now() - when < STALLS.within), this.now()].slice(-STALLS.most - 1);
    this.#tellPeople();
    if (!this.state.anchor.playing || person.stalls.length > STALLS.most) return;
    this.state.held = true;
    this.#move(false, this.#place(), person, 'wait');
  }

  #ready(person) {
    if (!person.waiting) return;
    person.waiting = false;
    this.#tellPeople();
    this.#goOnWhenReady(person);
  }

  #goOnWhenReady(person) {
    if (!this.state.held || this.state.people.some((other) => other.waiting)) return;
    this.state.held = false;
    this.#move(true, this.#place(), person, 'ready');
  }

  #move(playing, place, person, did) {
    const now = this.now();
    this.state.anchor = { playing, place: Math.round(place * 1000) / 1000, at: playing ? now + LEAD : now, seq: this.state.anchor.seq + 1 };
    this.#tell({ t: 'anchor', anchor: this.state.anchor, by: person.id, did });
  }

  #place() { return placeAt(this.state.anchor, this.now(), this.state.film?.length); }

  // Whoever presses pause sees their own picture stop, so their place counts. Unless it is not where the film is.
  #agreed(place) {
    const here = this.#place();
    return Math.abs(place - here) <= 1 ? place : here;
  }

  #controls(person) { return person.host || person.control || this.state.everyone; }

  #may(person, what) {
    if (['stalled', 'ask', 'profile'].includes(what)) return true;
    return ['play', 'pause', 'jump', 'stay'].includes(what) ? this.#controls(person) : person.host;
  }

  #people() {
    return {
      everyone: this.state.everyone,
      locked: this.state.locked,
      people: this.state.people.map((person) => ({
        id: person.id, name: person.name, picture: person.picture, host: person.host,
        control: this.#controls(person), asks: person.asks, waiting: person.waiting, here: Boolean(this.#lineOf(person)),
      })),
    };
  }

  #tellPeople() { this.#tell({ t: 'people', ...this.#people() }); }

  #tell(message) {
    const text = JSON.stringify(message);
    for (const line of this.#lines) if (line.tag) line.send(text);
  }

  #add(line) {
    Object.assign(line, { since: this.now(), seen: this.now(), tokens: BURST });
    this.#lines.add(line);
  }

  #close(line, why) {
    this.#lines.delete(line);
    line.close(CLOSED, why);
  }

  // Closed by the room, but the person may come back.
  #drop(line, why) {
    this.disconnect(line);
    line.close(CLOSED, why);
  }

  #isHost(person) { return person.host; }
  #person(id) { return this.state.people.find((person) => person.id === id); }
  #guest(id) { const person = this.#person(id); return person && !person.host ? person : undefined; }
  #lineOf(person) { return [...this.#lines].find((line) => line.tag === person.id); }
}
