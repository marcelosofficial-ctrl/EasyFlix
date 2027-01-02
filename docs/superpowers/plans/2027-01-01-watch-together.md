# Movie night with friends: plan and review of the preparation

Written 2027-01-01, decisions added 2027-01-02. Tags: **VERIFIED** = seen in a test, in the code or at the source named. **INFERRED** = follows from that, not seen. **UNKNOWN** = not found. **NOT RUN** = not tested.

"Movie night" here means watching together with friends. The dark room, tickets and opening from `2027-01-01-easyflix-movie-night.md` are a different, finished piece of work.

**State: the owner confirmed the decision brief (section 7) on 2027-01-02, with R1 to R12. Card 1 is finished. Building starts with card 2, in the order of the brief.**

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
| Two behaviours need a yes | Answered: decisions 9 and 10 |

**Verdict: ready.** The owner said yes to merging it once the brief is confirmed (decision 8). Still NOT RUN: a real mpv or VLC, Windows 10, a screen reader.

Seen on 2027-01-01: a new logo and a new opening are being researched on `research/cyberpunk-identity-2027-01-01`. Nothing of it is to be built yet. The opening on this branch stays until the owner has chosen, so it is no reason to wait with the merge.

### e) Own sound for each person in a live party, for free

The preparation says stock FFmpeg cannot do it. FFmpeg's source says otherwise: one connection carries one picture and one stereo sound, but the code also builds a connection with **sound only** (VERIFIED in `whip.c`, NOT RUN). So one FFmpeg can send the picture once and each language over its own connection. Each friend takes the picture and one language. To be proven first: that lips and voices fit together across two connections.

Also different from the preparation: FFmpeg only refuses B-frames. It does not refuse a better H.264 profile than "baseline" (VERIFIED in the code, NOT RUN), so the picture may be better than feared.

If that fails: send the file in small pieces through the data channel of the same relay, straight into the browser's own player. Any number of languages, no new compression for files a browser can read. That needs a new package in EasyFlix, so it needs the owner's yes.

## 3. Decisions of the owner

Asked one at a time on 2027-01-01 and 2027-01-02. Every answer is the owner's own choice.

| # | Question | Answer |
| --- | --- | --- |
| 1 | What may leave the PC | **Both.** Play and pause in step with own copies first, then a live picture for friends without the film |
| 2 | Who gets in | **The link is enough.** No waiting room, the host can remove people |
| 3 | Where the film plays | **Inside EasyFlix,** in an own player built on mpv, which comes with the app (about 30 MB) |
| 4 | Names, pictures, accounts | **A profile without a login,** set in EasyFlix. Changes show live. Browser friends get a mascot |
| 5 | Names of browser friends | **They may type one.** A funny name is filled in. The mascot stays their picture |
| 6 | Live picture | **Up to 1080p,** automatic, lower on slow internet |
| 7 | Pop-ups | **Two.** "Get EasyFlix" while people wait for the start, the star on GitHub after the film |
| 8 | Redesign | **Merge it first,** after this brief is confirmed. No release, downloads stay 1.4.0 |
| 9 | A list names films in a removed folder | **The folder comes back, and EasyFlix says so** with an Undo button |
| 10 | Season shortcuts from 1.4.0 | **They stay.** New ones carry the name of the show |
| 11 | Key for movie posters | **On our small server.** One free TMDB key, hidden there. An own key still works |
| 12 | Missing subtitles | **When a title is opened,** by themselves, for that title only |
| 13 | `ReadyToRun`, one build tool from Microsoft | **Try it.** Measure before and after, keep it only if it helps |

Known from the owner's first words, not asked: up to 10 people, the host gives and locks rights and guests can ask, next episode by itself, summary behind a spoiler warning, quality settings and information in the player, a browser for other systems.

The other areas (browsing, search, title pages, first run, drives that come and go) have no open decision: the approved designs of 2026-12-29 and 2027-01-01 settle them. Logo and opening are decided in their own research.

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
| TMDB: one hidden key on an own server is fine, a key everyone can see may be shut down | VERIFIED, answer by TMDB staff, 2024-02-01. Corrects the first version of this plan | [themoviedb.org](https://www.themoviedb.org/talk/65bb413111c066017bd01c3d) |
| OpenSubtitles: 5 free downloads a day, 20 with a free account | VERIFIED | [opensubtitles.tawk.help](https://opensubtitles.tawk.help/article/about-the-api) |
| `ReadyToRun`: faster first use, larger files, effect hard to predict | VERIFIED | [learn.microsoft.com](https://learn.microsoft.com/en-us/dotnet/core/deploying/ready-to-run) |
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

Next for subtitles, in this order: [ ] try a real download with the owner's key, [ ] try the speech recognition with a small free clip, [ ] then fetch them by themselves for the title that is opened (decision 12).

## 6. All parts of both cards

### Card 1

- [x] Finish or save the old list first: commits up to 0e48339, pushed
- [x] The owner's own words first: 60 frames, pictures saved on the PC, messy names. Names and pictures: 6bf823f. Frames: numbers and what is left in `docs/CHECKS_2027-01-01.md`
- [x] This plan file with every part of both cards
- [x] Review of the preparation against the originals, wish by wish: sections 1 and 2
- [x] Part A, step 1: real state read from GitHub, redesign Task 12 finished: section 2d
- [x] Part A, step 2: tools looked at, nothing installed: table below
- [x] Part A, conflicts: newest words win. No building before the brief, no crowd of helpers, no look into private media folders
- [x] Part A, audit notes: privacy rule kept (no titles or paths sent to other services for this work). The five weak points: names (decision 5), accounts (4), quality (6), other areas (section 3), case study (R11)
- [x] Part B, wishes: 26 listed in section 1, each has a place in the brief
- [x] Part B, tools section 1 and 6: table below
- [x] Part C, interview: 13 questions, one at a time, all answered (section 3)
- [x] Part C, decision brief: section 7, confirmed by the owner on 2027-01-02
- [x] Part D, section 0: playback is mpv or VLC from outside, controlled by EasyFlix (VERIFIED in `PlaybackLauncher.cs`)
- [x] Part E: smallest set used: interview, planning, tests first, checks before claims
- [x] End of pass 1: this file, the handoff, then the line that asks for card 2

### Card 2, started 2027-01-02

Build plan of the first milestone: `2027-01-02-movie-night-room.md`. Ticked here when proven there.

Order of the brief:

- [x] 1. Redesign merged into `main`: 370a1f0, 1,123 of 1,123 tests on the merged result
- [x] 2. Small things: message with Undo for lists (test seen failing first, looked at in the app), `ReadyToRun` measured and not kept
- [ ] 3. Two trials: mpv inside the window with 4K HDR, the clock on the real service
- [ ] 4. Milestone 1, in step with own copies
- [ ] 5. Milestone 2, live in the browser
- [ ] 6. Posters for everyone through the server, then subtitles when a title is opened

Part B, sections 2 to 5 (how to work):

- [ ] Real use instead of guessing: EasyFlix is started and looked at, browser pages are opened in Chrome DevTools
- [ ] Separate test passes for a larger feature: core, clicks and keyboard, saved data, errors and edges, speed and accessibility
- [ ] Smallest set of tools. No second system for plans or handoffs next to the one that exists
- [ ] Nothing from other projects, nothing about app stores

Part D, rechecked:

All read at the source on 2027-01-02. What is not listed here was right.

- [x] Section 1, what exists already. Syncplay is Apache-2.0 and its values are 1.5 s, 4 s, 5 s and 0.95 (VERIFIED). Jellyfin starts correcting at 60 ms, not 50 (VERIFIED, its `PlaybackCore.js`). OpenWatchParty is MIT, and a second project with that name offers an open protocol under Apache-2.0 (VERIFIED, licences were UNKNOWN). Plex has not brought Watch Together back (INFERRED, its forum in October 2026). Discord: 720p for free, the article with the exact table can't be read by a program (UNKNOWN which column is which)
- [x] Section 2, free services and bandwidth. The sums are right. Cloudflare forbids films through its tunnel on free plans, Tailscale Funnel gives no number for its limit, metered.ca gives 20 GB, Supabase pauses after 7 quiet days (all VERIFIED)
- [x] Section 3, what browsers can play. Matches the table of Jellyfin (VERIFIED). So browser friends get H.264 and Opus, nothing else is safe everywhere
- [x] Section 4, staying in step. Built and measured, see milestone 1. HEVC in live pictures works from Chrome 136 on (VERIFIED)
- [x] Section 5, safety, privacy, rights. Secrets behind the `#`, 128 bits, only their fingerprints kept, sizes and number of messages limited, nothing stored after the end: built and tested
- [x] Section 6, the player. mpv takes any number of programs on its pipe (VERIFIED, `ipc-win.c`), so the part that saves the place stays as it is. HDR needs `--vo=gpu-next` (VERIFIED, manual). Whether HDR also works inside a window of EasyFlix: UNKNOWN, that is trial 1. VLC can't play 5 % faster over its remote control, only twice as fast or slower steps (VERIFIED, `oldrc.c`), so staying in step needs mpv. FFME has had no change since June 2024 (VERIFIED)
- [x] Section 7, accounts. Not needed, decision 4. Firebase would be free up to 50,000 people a month (VERIFIED)
- [x] JASSUB, for subtitles in the browser: LGPL with parts under other licences (VERIFIED, was UNKNOWN). Fine as a file of its own with its licence next to it, never mixed into our code
- [ ] Payment card for the relay: Cloudflare's page for it says "no credit card required" (VERIFIED). If the dashboard agrees shows in trial 2 (NOT RUN)
- [ ] Lips and voices: browsers keep picture and sound together when both belong to one stream in one connection (INFERRED). If Cloudflare passes that on is UNKNOWN, a test in milestone 2
- [ ] H.264 profile and the upload speed at home: a test in milestone 2, with the owner

Part F, own logo and opening (own branch from `main`, never merged without the owner):

- [x] Conclusion of the identity research read (f06128f), tools checked: Blender is not installed, Figma is not signed in
- [x] 3 to 5 logo options: icon, name, dark and light, one colour, 16 px test. The mark is made of lines. Four, with pictures, in `docs/design/logo/` on branch `build/crt-intro`
- [ ] The owner picks one
- [x] Plan for the animation in 5 lines, before any code: same place. No code yet
- [x] Comparison: pre-rendered video against drawn live, on quality, size, start time and care: same place. By reasoning only, nothing was measured
- [ ] Opening, quick close, quick Play version, browser version for room links
- [ ] Sound as a setting, off at first, self-made or CC0
- [ ] Report: options and pick, branch and commit, recording with and without sound, start time with and without, every acceptance item as pass, fail or NOT RUN

End of card 2:

- [ ] When a milestone ships: a short case study with what, how, numbers and pictures
- [ ] This file, the handoff, then the line that says card 2 is done, with a short report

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

**Confirmed by the owner on 2027-01-02, without changes.**

### What we build

You click "Movie night" on a film and a link is copied. A friend clicks it and is in, at the place where you are. With EasyFlix and an own copy the friend sees full quality. Without the film the friend sees your live picture in the browser. Pause, play and skip reach everyone. Faces sit in the corner, like in a call.

### Decided

The 13 answers in section 3.

### Recommended, accepted by the owner with the yes

| | Recommendation | Why |
| --- | --- | --- |
| R1 | At the start only the host controls. One switch lets everyone pause and skip | Ten people with a pause button |
| R2 | "Remove" also makes a new link, and the old one stops working. People already inside stay | Without a login, a removed person could come back with the old link |
| R3 | The place of the person who presses pause counts | Their picture does not jump |
| R4 | No chat and no voice in EasyFlix | The friends talk on Discord. Can come later |
| R5 | No new live nights after 800 GB in a month, for everyone together. Staying in step goes on | Above 1,000 GB it costs money |
| R6 | The server counts who opens rooms and stops strangers from using up the free day | Its address is public in the code |
| R7 | The profile moves along in the library file | Same name and picture on the next PC |
| R8 | Subtitles that come by themselves are saved in EasyFlix's own folder | Nothing appears in film folders unasked |
| R9 | More subtitle languages than English and Japanese | Today there are only these two |
| R10 | SubDL gets title, year and episode, no longer the file name, if its service allows it | File names are private |
| R11 | With every finished milestone a short case study: what, how, numbers, pictures | Asked for in the audit notes |
| R12 | Before the first live night one plain sentence: only show films you are allowed to share | Honest. Rights differ by film and country |

### New words for the README

Now: "EasyFlix is a local Windows media library, not a cloud streaming service or media server."

Then, when the live picture ships, not earlier: "EasyFlix is a local Windows media library. It has no film catalogue and stores no films online. On a movie night you can show a film from your own PC live to friends who have your link. The picture passes through a relay server, is not stored there, and ends when you close it."

ADR-0003 records the same. The rule "never move, rename, delete, remux or recompress the files" stays: the live picture is a temporary copy in memory.

### Turned down, and the price of it

| Not chosen | Why not | What the choice costs |
| --- | --- | --- |
| Only play and pause, or only live | Both wishes count | The most work |
| Waiting room, or remembered devices | One more step | A stranger with the link gets in before you see them |
| mpv in its own window | Looks like two programs | HDR inside the window must be proven first |
| Real accounts, Discord sign-in | Data of other people, much work | Nobody can prove who they are |
| 4K live, 720p as default | Empties the free amount; less sharp | Full 4K HDR only with an own copy |
| One TMDB key for each user, or a key in the app | A step for everyone; may be shut down | Movie names pass through our server |

### Still unknown, answered by a test and not by a guess

1. Does 4K HDR work with mpv inside the window? If not, HDR films open in mpv's own window.
2. Is the clock of the real server exact enough?
3. Do lips and voices fit when picture and language come over two connections? If not, the other way in section 2e, which needs a package and a new yes.
4. Does the relay need a payment card? If it does: stop and ask.
5. May one OpenSubtitles key serve everyone, and does SubDL work without the file name?
6. How fast is the upload at the owner's home?

### Order

1. **Merge** the redesign into `main`. Tests and `main` are checked again right before. New branch for the rest.
2. **Small things:** try `ReadyToRun` with the PC plugged in; the message with Undo for lists.
3. **Two trials before anything big:** mpv inside the window with a 4K HDR test clip; the clock on the real server.
4. **Milestone 1, in step with own copies:** the room with tests, the player with its quality menu and information, link, faces, rights, profile, next episode, spoiler warning. Mockups first.
5. **Milestone 2, live in the browser:** web page, live picture, a language for each friend, quality of the live picture, both pop-ups, README and ADR-0003.
6. **Posters for everyone** through the server, then **subtitles** when a title is opened.
7. **Release 1.5.0:** needs its own yes, at any point after step 1.

### Done means

- [ ] Host: two clicks to a copied link. Friend: two clicks until the film runs
- [ ] Two real PCs are within 100 ms of each other after 30 minutes, and a pause arrives within 300 ms
- [ ] Ten people in one room for two hours without an error. Real friends: at least three
- [ ] A removed person cannot come back with the old link
- [ ] Live in Chrome, Edge and Firefox with 1080p, each friend with an own language and own subtitles
- [ ] At 800 GB a new live night is refused with a clear message. No bill is possible
- [ ] Names, pictures and titles from strangers cannot break the window
- [ ] Movie posters appear on a fresh PC without a key
- [ ] Every row of the table in section 5 still works, and all tests pass
- [ ] Test films have the same name, size, date and content before and after
- [ ] Works with the keyboard, with a screen reader and with Windows animations off

### Only the owner can do these

- Open a free Cloudflare account, without a payment card if possible. Needed at step 3
- Make the free TMDB key, later the free OpenSubtitles key. Needed at step 6
- Look at the HDR test on the 4K screen, and join a test night with friends

### Rules that stay

No release, workflow run, new package or spending without a yes for exactly that. Said yes to: mpv inside the app, after the exact file was shown, and Microsoft's build tool. The files of the owner are never touched, the `.easyflixhandoff` format stays, nothing to do with getting films or torrents is built.
