# Movie night with friends: plan and review of the preparation

Written 2027-01-01. Tags: **VERIFIED** = seen in a test, in the code or at the source named. **INFERRED** = follows from that, not seen. **UNKNOWN** = not found. **NOT RUN** = not tested.

"Movie night" here means watching together with friends. The dark room, tickets and opening from `2027-01-01-easyflix-movie-night.md` are a different, finished piece of work.

**State: decisions only. No code for watching together is written before the owner has confirmed the decision brief (section 7).**

---

## 1. Review of the preparation

The preparation is ten files written on 2026-12-31 in the owner's planning repository. It was checked against the owner's own words, against this code, and against the sources it names.

### In short

- **Good:** the facts about this code, the free services and their limits, the rules of the project, the way others solve permissions, and the order "stay in step first, live picture second".
- **Missed:** mpv is not part of EasyFlix, so "one click" is not true yet for the host or for friends. Nobody is stopped from opening rooms on the owner's free account. Nothing stops the live relay before it starts to cost money.
- **Wrong:** sound in several languages does not need a special sender. Hiding the home address does not need a special setting when a relay server is used. The room would hardly ever sleep with the planned clock messages.
- **To redo:** the pause rule, the clock timing, and the list of questions. Several of them are already answered by the owner's own words.

### Wish by wish

| # | The owner's wish | What the preparation has | Verdict |
| --- | --- | --- | --- |
| 1 | One click, one link, the friend watches, from my PC | Two clicks to a copied link, two clicks to watch (09) | Good. Only true with the live picture, or when the friend has the file. Needs decision 1 |
| 2 | As few steps as possible | mpv must be found or downloaded first | **Missed.** Neither was found on the PC EasyFlix is built on. Needs decision 3 |
| 3 | 6 or 10 people, the more the better | Asks again | **Answered already:** 10, tested with 3 first |
| 4 | A pop-up for EasyFlix and a GitHub star, cute and funny | Two texts, after the film, never twice (09) | Good. Stars must never be rewarded (VERIFIED, GitHub rules, section 4) |
| 5 | Everyone picks their own subtitles and sound | Free with own copies. Live: "needs a custom publisher" | **Wrong for live.** See 2e |
| 6 | Everyone in step | Clock, anchor, small speed changes (08) | Good base, four changes. See 2a |
| 7 | Pause and skip for everyone without delay | Pause jumps back to a calculated place | **Redo.** See 2a |
| 8 | Next episode for everyone | 10 second card, cancel for the host | Good. Also answered already |
| 9 | Own player if others are a hassle, sleek, for 4K HDR | "Later polish" | **Underrated.** See wish 2 and decision 3 |
| 10 | Quality: options, or at least information | Information panel only | **Missed.** Settings come too: size and bitrate for the live picture, quality and HDR choice for mpv |
| 11 | Browser friends, also on macOS and Linux | Web player | Good |
| 12 | More for people who have EasyFlix | Full quality with their own copy | Good, and honest |
| 13 | The link opens where the host is | Join in the middle of a film (08, section 10) | Good |
| 14 | Host gives, locks, takes rights. Guests ask | Two modes and single rights (08, section 8) | Good. Answered already, only the default was open |
| 15 | Bubbles in the corner, half clear, hover for more | Full design (09, section 4) | Good. Where they are drawn depends on decision 3 |
| 16 | A random cute mascot without an account | 12 to 16 own animals | Good. Must be drawn by us |
| 17 | Name and picture are changed in EasyFlix only | Browser guests type a name | **Not the same.** Decision 4 |
| 18 | Accounts, changes show for everyone at once | Recommends starting without | Decision 4. Free picture uploads are not possible at Firebase |
| 19 | Everything free | Yes, with honest limits (05) | Good, but nothing stops a bill. See 2b |
| 20 | Season, episode, name, summary behind a spoiler warning, hides itself | Yes (09, section 3) | Good |
| 21 | Made for Discord users | 15 findings with sources (06) | Good. Link first, no Discord app: video between PCs does not work inside Discord |
| 22 | Study competitors, use what exists | 12 products, licences noted | Good. Ideas only where the licence is GPL |
| 23 | Other systems later | Browser now, own app later | Good |
| 24 | Beautiful, our design | Tokens and timings taken over, no pictures | Mockups come before any screen is built |
| 25 | `morluto/rea` | Not needed, not a player | Agreed. mpv and VLC are open source |
| 26 | A case study when it ships | Missing | Added to section 6 |

## 2. Five points that needed a second look

### a) Staying in step

**The clock is good enough (INFERRED, to be measured on the real service).** Cloudflare's documentation says a Worker's clock "returns the time of the last I/O" (VERIFIED). For the room, the last I/O is the arrival of the message, so the receive time is right, and it answers within the same moment. What is left is the difference between the way there and the way back. Locally the clock behaves differently, so only a test on the real service counts.

Changes to the protocol in file 08:

1. **Pause stops where the person who pressed it is.** Their picture freezes at once and everyone else goes to that frame. A calculated place would make the picture jump for the one who paused. The room accepts the place only if it is within one second of its own.
2. **Ask for the time eight times when joining, then once a minute, all in the same second.** Every 15 seconds from ten people would never let the room sleep, and a room that is awake uses the free hours: 13,000 GB-s a day at 128 MB is about 29 hours of open rooms a day for all users of EasyFlix together (INFERRED from VERIFIED limits).
3. **mpv only.** mpv takes exact places in milliseconds (`time-pos/full`), jumps exactly by default, and keeps the pitch of voices at 0.95 to 1.05 speed (all VERIFIED in its manual). VLC's control only shows whole seconds (VERIFIED), so it cannot stay closer than that.
4. **Own numbers.** Syncplay acts at 1.5 s, jumps at 4 and 5 s (VERIFIED in its source). That is too loose for people who talk while watching. Targets to prove: within 100 ms after 30 minutes, a pause reaches everyone within 300 ms.

### b) Link, room and relay: safety and money

Good in the preparation: 128 bit secrets behind the `#` of the link, waiting room, rights checked by the room, no file names or paths, short-lived keys, limits for every message.

Missing:

1. **Who may open a room.** The address of the service is in public source code. Opening a room needs its own message, a limit per address and a limit per day, or a stranger uses up the free day for everyone.
2. **A hard stop before money.** Rooms and messages stop with an error when the free amount is used up (VERIFIED). The live relay does not stop: after 1,000 GB a month it costs $0.05 per GB (VERIFIED). The service must count and refuse new live parties at 800 GB. Whether a payment card is needed is still UNKNOWN: the documentation does not say.
3. **No short codes at first.** The link is pasted into Discord anyway, and short codes can be guessed.
4. **Text from strangers** (names, titles, chat) is cut to a length and freed of control characters before EasyFlix shows it.
5. **The home address is already hidden** when the picture goes through the relay server: everybody only talks to Cloudflare. "Force relay" is only needed for a direct connection. With own copies there is no connection between the PCs at all.

### c) The rule in the README

Today: "Do not turn EasyFlix into a cloud streaming service or imply that it distributes media." Staying in step with own copies does not touch it. Sending a live picture does. That is the owner's decision (decision 1).

If the answer is yes, the draft of ADR-0003 needs three corrections to be true: the picture passes through a relay (so not "never leaves your PC"), the sentence "not a … media server" in the README must change with it, and the temporary converted copy must be named next to "never remux or recompress", which stays true for the files themselves.

### d) Is the redesign ready to merge?

| Open point in file 07 | Now |
| --- | --- |
| Windows build and tests NOT RUN | **Done.** 1,123 of 1,123 tests, 0 warnings, on the branch `build/movie-night-2027-01-01`, which contains the redesign |
| Test media unchanged: UNKNOWN | **Done.** All 550 test files have the same name, size and date as before the first change |
| Letters cut from titles like "Malmö" in a prepared list | **Fixed,** with a test |
| A player could be taken from a relative search path | **Fixed,** with a test |
| Posters: change of a file not noticed | Not a problem any more: a saved picture has its content in its name |
| No list of where old actions went | Section 5 below |
| Plan never ticked | Ticked with proof in `2026-12-29-easyflix-polish.md` |
| Two behaviours need a yes | Open: decisions 8 and 9 |

**Verdict: ready.** Merging needs the owner's yes. Still NOT RUN: a real mpv or VLC, Windows 10, a screen reader.

Seen on 2027-01-01: a new logo and a new opening are being researched on `research/cyberpunk-identity-2027-01-01`. Nothing of it is to be built yet. The opening on this branch stays until the owner has chosen, so it is no reason to wait with the merge.

### e) Own sound for each person in a live party, for free

The preparation says stock FFmpeg cannot do it. FFmpeg's source says otherwise: one connection carries one picture and one stereo sound, but the code also builds a connection with **sound only** (VERIFIED in `whip.c`, NOT RUN). So one FFmpeg can send the picture once and each language over its own connection. Each friend takes the picture and one language. To be proven first: that lips and voices fit together across two connections.

Also different from the preparation: FFmpeg only refuses B-frames. It does not refuse a better H.264 profile than "baseline" (VERIFIED in the code, NOT RUN), so the picture may be better than feared.

If that fails: send the file in small pieces through the data channel of the same relay, straight into the browser's own player. Any number of languages, no new compression for files a browser can read. That needs a new package in EasyFlix, so it needs the owner's yes.

## 3. Decisions, one at a time

Only what the owner's words and the documents leave open.

- [ ] 1. What may leave the PC: only play and pause, a private live picture, or both. Includes the README wording
- [ ] 2. Waiting room: does the host let each person in, or is the link enough
- [ ] 3. The player: mpv inside EasyFlix, or a separate mpv with bubbles on top. Includes who brings mpv along
- [ ] 4. Names and pictures: EasyFlix only as first wished, or may browser guests type a name. Accounts now, later, or "Sign in with Discord"
- [ ] 5. Quality settings: which ones, and where
- [ ] 6. Text and moment of the star pop-up
- [ ] 7. Merge the redesign before building on it
- [ ] 8. A prepared list brings a removed folder back: keep or change
- [ ] 9. New names for season shortcuts ("Show Season 01.lnk"), old ones stay: keep or change
- [ ] 10. Film posters need a free TMDB key. Each user makes one, or the room service holds one for all. TMDB must be asked first: its terms do not mention it (VERIFIED)
- [ ] 11. Other areas (browsing, search, details, first run, offline drives, effects, roadmap): checked against the documents, asked only where something is open

Answered already, not asked again: up to 10 people, host decides who may pause and skip and guests can ask, next episode by itself, summary behind a spoiler warning, browser for other systems now.

## 4. Sources checked again on 2027-01-01

| Claim | Result | Source |
| --- | --- | --- |
| Relay: 1,000 GB a month free, shared, then $0.05 per GB | VERIFIED | [developers.cloudflare.com](https://developers.cloudflare.com/realtime/sfu/pricing/) |
| Rooms: 100,000 requests and 13,000 GB-s a day free, then errors, no bill | VERIFIED | [developers.cloudflare.com](https://developers.cloudflare.com/durable-objects/platform/pricing/) |
| Clock only moves after I/O, different on the own PC | VERIFIED | [developers.cloudflare.com](https://developers.cloudflare.com/workers/runtime-apis/performance/) |
| No video through Cloudflare's tunnel on free plans | VERIFIED | [developers.cloudflare.com](https://developers.cloudflare.com/fundamentals/reference/policies-compliances/delivering-videos-with-cloudflare/) |
| Relay also passes on data channels; H.264, H.265, VP9, AV1, Opus | VERIFIED | [developers.cloudflare.com](https://developers.cloudflare.com/realtime/sfu/) |
| Relay takes FFmpeg's WHIP directly | Not in the documentation: a small Worker in front | [developers.cloudflare.com](https://developers.cloudflare.com/realtime/sfu/) |
| FFmpeg WHIP: H.264 without B-frames, Opus stereo 48 kHz, one each per connection | VERIFIED | [whip.c](https://github.com/FFmpeg/FFmpeg/blob/master/libavformat/whip.c) |
| mpv: exact jumps, milliseconds, pitch kept | VERIFIED | [input.rst](https://github.com/mpv-player/mpv/blob/master/DOCS/man/input.rst), [options.rst](https://github.com/mpv-player/mpv/blob/master/DOCS/man/options.rst) |
| VLC: has a speed command, jumps in whole seconds | VERIFIED | [README.txt](https://github.com/videolan/vlc/blob/master/share/lua/http/requests/README.txt) |
| Syncplay's limits | VERIFIED | [constants.py](https://github.com/Syncplay/syncplay/blob/master/syncplay/constants.py) |
| Sign in with Discord without a secret (PKCE) | VERIFIED | [docs.discord.com](https://docs.discord.com/developers/topics/oauth2) |
| Discord asks for a privacy page | From the preparation, page could not be opened today | |
| Stars must not be rewarded | VERIFIED | [docs.github.com](https://docs.github.com/en/site-policy/acceptable-use-policies/github-acceptable-use-policies) |
| TMDB: free if not commercial, name it, keep data at most 6 months | VERIFIED | [themoviedb.org](https://www.themoviedb.org/api-terms-of-use) |

## 5. Must-haves from 2027-01-01

- [x] **"All library": every film, show and anime on one page, one card per show.** Commit 6bf823f. Seen in the app with 15 badly named dummy files: one card "Cyberpunk: Edgerunners" with both seasons. The card belongs to the show, never to a season. A show under two names becomes one card (tests `OneShowUnderTwoNamesBecomesOneCard`, `CatalogIdentityTests`)
- [ ] **Every feature of 1.4.0 kept, checked and improved.** Kept: yes, all but the Grouped / Combined switch, which "All library" replaces. Checked: see the table

| Feature of 1.4.0 | Where it is now | Checked | Better since then |
| --- | --- | --- | --- |
| Movies, TV, anime from existing folders | Home, All library, Movies, TV Shows, Anime | VERIFIED | Messy names read right |
| Grouped / Combined | All library | VERIFIED | One card per show, always |
| Posters, backgrounds, descriptions | By themselves, saved on the PC | VERIFIED for shows and anime. Films with a TMDB key: NOT RUN | No button needed, a lost picture comes back |
| Wrong match | Title page: "Change poster and name", "Which one is it?" | VERIFIED | New |
| Continue watching, Up next, resume | Home, title page | VERIFIED with a stand-in player | Place survives renaming |
| History | History, with tickets | VERIFIED | Undo for a single entry |
| Favorites, mark watched and unwatched | Cards, title page, Favorites | VERIFIED | |
| Sound and subtitle choice | Title page, Playback | VERIFIED up to the start of the player. Real mpv: NOT RUN | Clear names, read beside the window's own work |
| Player settings | Settings, Playback | In place: VERIFIED. With a real player: NOT RUN | Never taken from a relative path |
| Check, download and make subtitles, covers, shortcuts, run all, stop, log | Settings, Library tools | In place: VERIFIED. Real download and real speech recognition: NOT RUN | |
| Folders to skip, choose folders | Settings, Folders | VERIFIED | Undo after removing |
| Keys for services | Settings, Artwork and subtitles | In place: VERIFIED. With real keys: NOT RUN | |
| Drives that come and go | "Not connected" filter, marks on cards | VERIFIED | Pulling a drive during a check no longer gives a wrong message |
| Prepared lists, double click, command line | Add media | VERIFIED, format unchanged | A wrong line no longer stops the rest |
| Installer and portable file | Unchanged | Installer: VERIFIED into a test folder | Update check in Settings |

Next for subtitles, in this order: [ ] try a real download with the owner's key, [ ] try the speech recognition with a small free clip, [ ] then decide whether missing subtitles should come by themselves the way posters do.

## 6. All parts of both cards

### Card 1

- [x] Finish or save the old list first: commits up to 0e48339, pushed
- [x] The owner's own words first: 60 frames, pictures saved on the PC, messy names. Names and pictures: 6bf823f. Frames: numbers and what is left in `docs/CHECKS_2027-01-01.md`
- [x] This plan file with every part of both cards
- [x] Review of the preparation against the originals, wish by wish: sections 1 and 2
- [x] Part A, step 1: real state read from GitHub, redesign Task 12 finished: section 2d
- [x] Part A, step 2: tools looked at, nothing installed: table below
- [x] Part A, conflicts: newest words win. No building before the brief, no crowd of helpers, no look into private media folders
- [x] Part A, audit notes: privacy rule kept (no titles or paths sent to other services for this work). The five weak points are decisions 4 and 5, decision 11, and the case study below
- [ ] Part B, wishes: 26 listed in section 1, each has a place in the brief
- [x] Part B, tools section 1 and 6: table below
- [ ] Part C, interview: started 2027-01-01, decision 1 first
- [ ] Part C, decision brief: section 7
- [x] Part D, section 0: playback is mpv or VLC from outside, controlled by EasyFlix (VERIFIED in `PlaybackLauncher.cs`)
- [x] Part E: smallest set used: interview, planning, tests first, checks before claims
- [ ] End of pass 1: this file, the handoff, then the line that asks for card 2

### Card 2, only after the brief is confirmed

- [ ] Part B, sections 2 to 5: how each tool is used, careful testing, smallest set, borders between projects
- [ ] Part D, section 1: what exists already
- [ ] Part D, section 2: free services and bandwidth
- [ ] Part D, section 3: what browsers can play
- [ ] Part D, section 4: staying in step. Measure the clock on the real service
- [ ] Part D, section 5: safety, privacy, rights
- [ ] Part D, section 6: the player
- [ ] Part D, section 7: accounts
- [ ] Build plan
- [ ] First milestone: a room that keeps own copies in step, with tests
- [ ] Questions left open: payment card for the relay, lips and voices over two connections, H.264 profile, upload speed at home
- [ ] Later milestones in the order of the brief
- [ ] When a milestone ships: a short case study with what, how, numbers and pictures

### Tools

| Tool | Here? | Used for |
| --- | --- | --- |
| Interview skill (`grill-me`) | Yes | The decisions in section 3 |
| Chrome DevTools | Listed, not tried | The web player in card 2. Not for the Windows app |
| `icm-architect` | Yes | Not needed: one service, one page, one app. This file is enough |
| `obsidian-vault` | Listed, not tried | Nothing to look up yet. The preparation is in the planning repository |
| `pitcrew` | Not found | The existing handoff file does the job. `handoff` is named in the shared notes but not in this session's list |
| OmniRoute | Only in the owner's own window | Not used: nothing here is routine |

No blockers. Nothing was installed.

## 7. Decision brief

Comes after the interview: what was decided, recommendations not accepted, other ways and their price, what is still open, how we know it is done, and the order.
