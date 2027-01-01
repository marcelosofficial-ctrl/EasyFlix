# EasyFlix, movie night: fixes, real posters, new design

Date: 2027-01-01. Branch: `build/movie-night-2027-01-01`, from `checks/easyflix-2027-01-01`.
Status: approved by the owner on 2027-01-01 ("Build all of it. Fixes first, then real posters, then the new design. No merge, no release").

## Why

EasyFlix is a portfolio project. The checks in `docs/CHECKS_2027-01-01.md` found that the base is fast, but that it reads 47 of 96 test names wrong, asks for posters only on a button press, and can lose a place in a film. The owner also finds the look too plain: it needs soul, more movement and some fun, without looking made by a machine.

## Goals

1. A file gets the right name, and with it the right poster, without any work by the user.
2. What the user made (favorites, pictures, places, notes) survives renames, moves, another drive letter and a new version of EasyFlix.
3. An evening with EasyFlix feels like going to the cinema: the sign lights up, the posters are dealt, the lights go down, a ticket stays.
4. The library can move to another PC (the PC in Japan), and the app can say when a new version exists.

Not in this work: a merge, a release, a workflow run, new packages, a shared TMDB key inside the app, accounts, sync, a player inside EasyFlix.
It fails if: a media file is touched; a favorite or a place is lost by the update; a wrong poster is set without a question; movement makes the app wait.

## Ways to build it

| Part | Considered | Chosen |
|---|---|---|
| Names | Patch single rules; a name-reading package; one reader that finds the year and the end of the title first | One reader. Patches caused the present state, packages are not allowed |
| Posters | A key inside the app; a server of ours; free sources plus the user's own TMDB key | The last. A key in a public app can be taken, a server costs money and sees the library |
| Opening and tickets | Lottie or a shader; a browser view; plain WPF storyboards | WPF storyboards, as the startup research decided |
| Library to another PC | Cloud sync; a folder of files; one file | One file, saved and opened by the user |

## What it does

**Names.** Year in brackets wins, otherwise the last year before the picture data. A number at the start is part of the title. Words like Proper, Complete or Extended end a title only when nothing but picture data follows. The folder gives the title when the file name says nothing (`Interstellar/movie.mkv`). In a folder called Movies only real episode marks make an episode. Folders above the added folder are never read. Names from phones and cameras stay as they are and never go online.

**Places.** A film that ends early (the player is closed, the drive is pulled) keeps its place. A renamed or moved file is found again by size and change date and takes its place, favorites and pictures along. A drive pulled during the check is shown as not connected.

**Daily copy.** One copy of the library per day, seven kept, and one before a new version opens it. If the library is damaged, EasyFlix offers the newest good copy.

**Posters.** After each folder check EasyFlix looks up new titles by itself: AniList for anime, TVmaze for shows, TMDB for films and as second source once the user has put in a free key. Only the title and the year are sent. A switch in Settings turns it off. A sure match (same title, same year) is set. An unsure one waits as "Which one is it?" with up to three pictures. A title without a match is asked again after 30 days, not at every start. Sources are named in Settings.

**Design.** As in the approved mockup:

1. Opening: the EasyFlix mark with a short light (720 ms at most, never waited for), then the posters are dealt onto the shelf.
2. Pick for me: a deck fans out, shuffles, one film comes forward. Any length, under 1 h 30, under 2 h.
3. Play: the lights go down, the poster stands in a projector beam in its own colour, one line says what starts.
4. After a finished film: a ticket prints, with title, date and a line for a note ("Who was there?").
5. History: the wall of tickets, and the list as before.
6. Add media: the real poster arrives over the file name. Home videos look like photo prints with a date.

Title face: League Gothic. Notes: Nanum Pen Script. Both are under the SIL Open Font License; the licence files are shipped with them. All other text stays in the Windows font. Violet stays the only accent; ticket colours come from the poster.

**Another PC and new versions.** "Save library to a file" and "Bring a library in" in Settings. The file holds the library and the pictures, never keys. When bringing it in, folders whose drive letter changed are matched by asking once. "Check for updates" reads the public GitHub release, downloads the installer, checks its SHA-256 and starts it only after a click.

## Limits

- Movement only with transforms and opacity; 120 ms press, 220 to 260 ms for the shell; scenes 2.5 s at most, each plays once and then rests. No bounce.
- With Windows animations off every scene shows its last picture at once. High contrast and the keyboard work in every scene.
- Media files are only read. Tests use dummy files and copies of the library.
- .NET 10 and WPF as they are. No new package. The `.easyflixhandoff` contract stays.

## Left to the builder

Names of classes, the exact order of commits, and wording of short messages (plain English, no jargon).
