# Movie night room: implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task, in this session. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Friends who each have their own copy of a film watch it in step: one pauses, everyone pauses.

**Architecture:** A small room service on Cloudflare (one Worker, one Durable Object per room) holds the only true state: who is here, who may control, and the "anchor" (this place in the film at this room time). Every EasyFlix compares its own mpv with the anchor and corrects itself. Films never pass through the room.

**Tech stack:** Plain JavaScript for the room, tested with Node's own test runner. C# in `EasyFlix.Core` with `ClientWebSocket` and named pipes, both part of .NET. No new package on either side.

**Spec:** sections 2, 3 and 7 of `2027-01-01-watch-together.md`, confirmed by the owner on 2027-01-02.

## Global constraints

- At most 10 people. Only the host controls at the start, one switch lets everyone (R1). The link is enough to get in (decision 2).
- Removing someone makes a new link, the old one stops working, people inside stay (R2).
- The place of the person who pauses counts, if it is within one second of the room's own (R3).
- The room never gets a file name, a path or a list of what someone owns. It gets title, year, season, episode and length of the film that is playing.
- Secrets have 128 bits, stand behind the `#` of the link, and the room keeps only their SHA-256.
- Opening rooms is limited for each address and for each day (R6). No packages, no release, no workflow run, no spending.
- Targets: within 100 ms of each other, a pause arrives within 300 ms.

## Review focus

1. Two people press at the same moment: both end in the same state, no flicker back and forth.
2. The internet drops for 20 seconds: the same person comes back to the same place, not as a second person.
3. A message from a changed client: wrong types, huge texts, control characters, a right it does not have. Nothing breaks, nothing changes.
4. A removed person keeps the old link and the old session: neither works.
5. The clock of a PC is wrong by minutes, or jumps: staying in step does not depend on it.

---

### Task 1: a list that brings a removed folder back says so (decision 9)

**Files:** `LocalCatalogRefreshService.cs`, `MediaIntakeExecutionService.cs`, `AddMediaPage.xaml.cs`, test `DroppedMediaTests.cs`

- [x] `LibraryFolders.BackAgain(folders)` says which folders came back. Test first
- [x] The import says "3 entries imported and checked. D:\Movies is back in EasyFlix." with Undo, which removes the folder again
- [x] The command line `--import-handoff` stays as it is

### Task 2: `ReadyToRun`, measured (decision 13)

- [x] Same build with and without, in turns, PC plugged in: start, first opening of each page, size
- [x] Not kept: first openings did not get clearly better. Numbers in `docs/CHECKS_2027-01-01.md`

### Task 3: the rules of the room

**Files:** `room/src/rules.js`, `room/test/rules.test.mjs`, `room/vectors.json` (shared with C#)

**Produces:** `placeAt(anchor, roomNow)`, `cleanText(text, most)`, `readMessage(text)` (a checked message or `null`)

- [x] Tests first, then the rules (22 tests)
- [x] `vectors.json`: anchors with expected places, drifts with expected corrections. Both languages read the same file

### Task 4: the room and the service

**Files:** `room/src/room.js` (state, no Cloudflare), `room/src/door.js` (how many rooms a day), `room/src/worker.js` (Cloudflare around it), `room/local.mjs` (the same room on this PC, for tests), `room/wrangler.jsonc`, `room/README.md`

**Produces:** `POST /api/rooms` → `{ room, key, host }`, `GET /api/rooms/{room}/socket` (WebSocket). Messages in `room/README.md`

- [x] Join, leave, come back with the session key, 11th person refused
- [x] Play, pause, jump, film, next episode with countdown, waiting for someone whose film stalls
- [x] Rights, requests, remove with new link, lock, end
- [x] Limits: size and number of messages, rooms for each address and day
- [x] Asleep and awake again, nothing left after the end. With a stand-in for Cloudflare: the real service is trial 2

### Task 5: staying in step, the arithmetic

**Files:** `src/EasyFlix.Core/Rooms/RoomSync.cs`, test `RoomSyncTests.cs`

**Produces:** `RoomClock.Add(sent, received, answered, back)`, `RoomClock.Now`; `RoomAnchor.PlaceAt(roomNow)`; `RoomSteering.Decide(drift, now)` → stay, speed or jump

- [x] Eight answers, the fastest one counts. Uses the steady clock of the PC, not its time of day
- [x] Below 60 ms nothing, up to half a second 5 % faster or slower, above that one jump that learns how long jumping takes

### Task 6: EasyFlix talks to the room

**Files:** `src/EasyFlix.Core/Rooms/RoomLetters.cs` (link, film, people, letters), `RoomClient.cs`, test `RoomLettersTests.cs`

- [x] Reads a link, joins, comes back by itself after a break, gives up with a clear sentence when the room has ended
- [x] Every text from the room is cut and cleaned again before it is shown

### Task 7: EasyFlix steers mpv

**Files:** `src/EasyFlix.Core/Rooms/MpvRoomPlayer.cs`, `RoomPlayback.cs`, tests with a stand-in for mpv on a real named pipe

- [x] Pause and jump in mpv's own window reach the room, and what the room does is not sent back to it
- [x] Without the right to pause, the film goes on where the others are

### Task 8: both ends together

- [x] Three EasyFlix clients, the real room code on this PC, three stand-in players, two of them 0.3 % too fast and too slow. Target: 100 ms apart, a pause within 300 ms
- [x] The same with a slow and uneven connection (40 to 160 ms there and back)

Measured on 2027-01-02 in five runs (VERIFIED, with stand-ins for mpv. Real mpv on real PCs: NOT RUN):

| Connection | Apart, typical | Apart, worst | A pause is everywhere after |
| --- | --- | --- | --- |
| Good | 50 to 66 ms | 73 ms | 46 to 48 ms |
| Slow and uneven | 15 to 45 ms | 49 ms | 116 to 149 ms |

The good connection looks worse by chance: below 60 ms nothing is corrected, on purpose, and the players drift inside that.

Found by repeating the tests, fixed, each with a test that fails without the fix: after a pause someone could stay one picture behind. A dead link was tried again for ten minutes instead of being called dead. While someone dragged through the film, EasyFlix pulled them back.

### Task 9: the screens

- [ ] Mockups first: Movie night button and sheet, people in the corner, menu of a person, joining with a link, waiting, next episode, spoiler warning, quality menu with information, profile
- [ ] The owner says yes to them, then they are built
- [ ] Careful: the part that starts mpv lets it begin paused and presses play itself. For a room it must leave that to the room, or it looks as if the person pressed play

### Task 10: needs the owner

- [ ] Trial 1: the exact mpv file is shown, then a 4K HDR clip inside the window
- [ ] Trial 2: a free Cloudflare account. The room goes online, the clock is measured. Stop if a payment card is asked for
- [ ] Two real PCs for 30 minutes

## Checks at the end

- [x] `node --test "room/test/*.test.mjs"`: 60 of 60. The whole C# suite: 1,184 of 1,184, 0 warnings (2027-01-02, tasks 1 to 8)
- [x] Review of the whole change by the author as a separate pass (no helpers, as the owner wishes). Found and fixed: a home with IPv6 could get around the limit for each address, one value was changed from two threads
- [x] Nothing in `src` changed for people who never open a room, except the message of task 1 and what a screen reader says for a folder and a player in Settings
