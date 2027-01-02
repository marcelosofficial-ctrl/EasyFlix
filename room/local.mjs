// The same room on this PC, for tests. Not for the internet: only this PC can reach it, and it forgets everything at the end.
// node room/local.mjs [port] [delay in ms] [uneven delay in ms]     Prints its address when it is ready.
import { createServer } from 'node:http';
import { createHash, randomBytes } from 'node:crypto';
import { Room, openRoom } from './src/room.js';
import { doorkeeper } from './src/door.js';

const [port = 0, delay = 0, uneven = 0] = process.argv.slice(2).map(Number);
const rooms = new Map();
let book = null;

const server = createServer(async (request, answer) => {
  const say = (status, body) => answer.writeHead(status, { 'content-type': 'application/json' }).end(JSON.stringify(body));
  if (request.method !== 'POST' || request.url !== '/api/rooms') return say(404, { why: 'address' });
  const visit = doorkeeper(book, new Date().toISOString().slice(0, 10), 'this pc');
  book = visit.book;
  if (!visit.open) return say(429, { why: 'limit' });
  const { secrets, state } = await openRoom(Date.now());
  const id = randomBytes(32).toString('hex');
  rooms.set(id, new Room(state, { now: Date.now, save() {} }));
  setInterval(() => rooms.get(id).tick(), 1000).unref();
  say(200, { room: id, ...secrets });
});

// Every letter takes its time, but never overtakes the one before it, like on a real connection.
function slowly(act) {
  let free = 0;
  return (...args) => {
    const when = free = Math.max(free, performance.now() + delay + Math.random() * uneven);
    setTimeout(() => act(...args), when - performance.now());
  };
}

// The few parts of WebSocket (RFC 6455) a test needs: text, close, ping.
server.on('upgrade', (request, socket) => {
  const room = rooms.get(/^\/api\/rooms\/([0-9a-f]{64})\/socket$/.exec(request.url)?.[1]);
  if (!room) return socket.end('HTTP/1.1 404 Not Found\r\n\r\n');
  const accept = createHash('sha1').update(`${request.headers['sec-websocket-key']}258EAFA5-E914-47DA-95CA-C5AB0DC85B11`).digest('base64');
  socket.setNoDelay(true);
  socket.write(`HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: ${accept}\r\n\r\n`);

  const write = slowly((kind, body) => {
    const head = body.length < 126 ? Buffer.from([0x80 | kind, body.length]) : Buffer.from([0x80 | kind, 126, body.length >> 8, body.length & 255]);
    socket.write(Buffer.concat([head, body]));
  });
  const line = {
    send: (text) => write(1, Buffer.from(text)),
    close: (code, why) => write(8, Buffer.concat([Buffer.from([code >> 8, code & 255]), Buffer.from(why)])),
  };
  const receive = slowly((text) => room.receive(line, text));
  let pending = Buffer.alloc(0);
  let text = '';
  let bye = 1006;
  socket.on('data', (data) => {
    pending = Buffer.concat([pending, data]);
    while (pending.length >= 6) {
      const long = (pending[1] & 127) === 126;
      const length = long ? pending.readUInt16BE(2) : pending[1] & 127;
      const start = long ? 8 : 6;
      if (length === 127) return socket.destroy();
      if (pending.length < start + length) return;
      const body = Buffer.from(pending.subarray(start, start + length).map((byte, i) => byte ^ pending[start - 4 + (i & 3)]));
      const [kind, last] = [pending[0] & 15, pending[0] & 128];
      pending = pending.subarray(start + length);
      if (kind === 8) { bye = length >= 2 ? body.readUInt16BE(0) : 1005; write(8, body); return socket.end(); }
      if (kind === 9) write(10, body);
      if (kind < 2) text += body.toString();
      if (kind < 2 && last) { receive(text); text = ''; }
    }
  });
  socket.on('error', () => {});
  socket.on('close', () => room.disconnect(line, bye === 1000));
  room.connect(line);
});

server.listen(port, '127.0.0.1', () => console.log(`http://127.0.0.1:${server.address().port}`));
// Ends together with the test that started it.
process.stdin.on('end', () => process.exit()).resume();
