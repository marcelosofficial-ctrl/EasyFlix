// Cloudflare around the room: addresses, sleeping and waking, storage, and limits for opening rooms.
import { DurableObject } from 'cloudflare:workers';
import { Room, openRoom, fingerprint } from './room.js';
import { doorkeeper, household } from './door.js';

const say = (body, status = 200) => Response.json(body, { status, headers: { 'cache-control': 'no-store' } });

export default {
  async fetch(request, env) {
    const { pathname } = new URL(request.url);

    if (pathname === '/api/rooms' && request.method === 'POST') {
      // A web page of someone else can't send this type without asking first, and nobody answers that question.
      if (!request.headers.get('content-type')?.startsWith('application/json')) return say({ why: 'type' }, 415);
      const visitor = await fingerprint(`${new Date().toISOString().slice(0, 10)} ${household(request.headers.get('cf-connecting-ip'))}`);
      if (!(await env.DOOR.get(env.DOOR.idFromName('door')).mayOpen(visitor))) return say({ why: 'limit' }, 429);
      const id = env.ROOMS.newUniqueId();
      return say({ room: id.toString(), ...(await env.ROOMS.get(id).open()) });
    }

    const room = /^\/api\/rooms\/([0-9a-f]{64})\/socket$/.exec(pathname)?.[1];
    if (room && request.headers.get('upgrade') === 'websocket') {
      // Refuses made-up ids right here, without waking or creating anything.
      let id;
      try { id = env.ROOMS.idFromString(room); } catch { return say({ why: 'link' }, 404); }
      return env.ROOMS.get(id).fetch(request);
    }
    return say({ why: 'address' }, 404);
  },
};

/** Counts opened rooms, so a stranger can't use up the free day of everyone. */
export class Door extends DurableObject {
  async mayOpen(visitor) {
    const today = new Date().toISOString().slice(0, 10);
    const book = doorkeeper((await this.ctx.storage.get('book')) ?? null, today, visitor);
    if (book.open) await this.ctx.storage.put('book', book.book);
    return book.open;
  }
}

export class MovieNight extends DurableObject {
  #room = null;

  constructor(ctx, env) {
    super(ctx, env);
    ctx.blockConcurrencyWhile(async () => {
      const state = await ctx.storage.get('state');
      if (!state) return;
      this.#wake(state);
      for (const socket of ctx.getWebSockets()) this.#room.resume(this.#line(socket), socket.deserializeAttachment());
    });
  }

  async open() {
    const { secrets, state } = await openRoom(Date.now());
    this.#wake(state);
    await this.#save();
    return secrets;
  }

  async fetch() {
    const { 0: friend, 1: socket } = new WebSocketPair();
    this.ctx.acceptWebSocket(socket);
    if (this.#room) this.#room.connect(this.#line(socket));
    else socket.close(4000, 'ended');
    return new Response(null, { status: 101, webSocket: friend });
  }

  async webSocketMessage(socket, text) { await this.#room?.receive(this.#line(socket), text); }
  async webSocketClose(socket, code) { this.#room?.disconnect(this.#line(socket), code === 1000); }
  async webSocketError(socket) { this.#room?.disconnect(this.#line(socket)); }

  async alarm() {
    this.#room?.tick();
    if (!this.#room || this.#room.ended) await this.#forget();
  }

  #wake(state) { this.#room = new Room(state, { now: () => Date.now(), save: () => this.ctx.waitUntil(this.#save()) }); }

  async #save() {
    if (this.#room.ended) return this.#forget();
    await this.ctx.storage.put('state', this.#room.state);
    if (this.#room.endsAt) await this.ctx.storage.setAlarm(this.#room.endsAt);
    else await this.ctx.storage.deleteAlarm();
  }

  // Nothing of a movie night is kept.
  async #forget() {
    this.#room = null;
    await this.ctx.storage.deleteAlarm();
    await this.ctx.storage.deleteAll();
  }

  // One line for each socket. The tag is stored with the socket, so it is still there after sleeping.
  #lines = new WeakMap();
  #line(socket) {
    let line = this.#lines.get(socket);
    if (!line) {
      let tag = null;
      line = {
        get tag() { return tag; },
        set tag(value) { tag = value; socket.serializeAttachment(value); },
        send(text) { try { socket.send(text); } catch { /* already gone, webSocketClose follows */ } },
        close(code, why) { try { socket.close(code, why); } catch { /* already closed */ } },
      };
      this.#lines.set(socket, line);
    }
    return line;
  }
}
