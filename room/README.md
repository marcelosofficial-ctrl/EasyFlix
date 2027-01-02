# The room for movie nights

Friends who each have their own copy of a film watch it in step. This small service holds the one true state: who is here, who may control, and where the film is. **Films never pass through it, and it never learns a file name or a folder.**

Status: tested on one PC. Not online yet, and no button in EasyFlix opens it yet.

## Parts

| File | What it does |
| --- | --- |
| `src/rules.js` | Checks every message, calculates the place in the film |
| `src/room.js` | One movie night. Knows nothing of Cloudflare |
| `src/door.js` | How many rooms may be opened on one day |
| `src/worker.js` | Cloudflare around it: addresses, sleeping, storage |
| `local.mjs` | The same room on this PC, only for tests |
| `vectors.json` | Examples with results. The tests here and in C# read the same file |

No packages. Tests: `node --test "room/test/*.test.mjs"`. The C# tests named `RoomTogether…` start `local.mjs` and put real EasyFlix clients in it. Without Node they are skipped and say so.

## How it stays in step

The room says "this place in the film at this moment of my clock", the anchor. Every EasyFlix asks for the room's clock eight times and trusts the fastest answer. Then it compares its own player with the anchor four times a second:

- less than 60 ms off: nothing
- up to half a second: 5 % faster or slower until it is within 20 ms
- more: one jump, which also learns how long jumping takes on this PC

## Getting in

- `POST /api/rooms` with the type `application/json` gives `{ room, key, host }`. `host` stays on the PC that opened the room.
- `GET /api/rooms/{room}/socket` opens the connection (WebSocket). The first message has to be `hello`.
- The link is `https://…/#{room}.{key}`. Browsers never send what stands behind `#`.
- The secrets have 128 bits. The room only keeps their SHA-256.

## Messages to the room

Each is JSON with `t`. Anything unknown, too long or of the wrong type is ignored.

| `t` | Fields | Who |
| --- | --- | --- |
| `hello` | `v` (1), `key`, `host`, `session`, `name`, `picture` | everyone, once |
| `time` | `sent` | everyone |
| `play`, `pause`, `jump` | `place` in seconds | who may control |
| `stalled` | `on` | everyone, when the own film stops to load |
| `film`, `next` | `film`: `key`, `title`, `year`, `season`, `episode`, `name`, `length` | host |
| `stay` | | who may control, stops the countdown |
| `ask` | | asks for the right to control |
| `everyone`, `lock` | `on` | host |
| `right` | `person`, `on` | host |
| `remove` | `person` | host. Makes a new link, the old one is dead |
| `profile` | `name`, `picture` | everyone, for themselves |
| `end` | | host |

## Messages from the room

`welcome` (everything at once, and `session` to come back with), `people`, `anchor` (with `by` and `did`), `film`, `next`, `link` (the new key), `time`, and `no` when someone may not do that.

It closes the connection with one of these words: `link`, `version`, `ended`, `locked`, `full`, `elsewhere`, `removed`, `flood`, `quiet`.

## Limits

10 people. 4,096 characters for a message, about 4 messages a second. 20 rooms a day for one address, 1,000 for everyone. A room ends 10 minutes after the host is gone, and then nothing of it is kept. There are no logs.

On Cloudflare's free plan the service stops with an error when a daily limit is reached. It does not cost anything.
