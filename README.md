# EasyFlix

EasyFlix is a local-first Windows media library for movies, TV and anime. It turns an existing multi-drive collection into a polished streaming-style interface while keeping the filesystem authoritative and leaving the original media files in place.

[Portfolio case study](https://marcelosofficial-ctrl.github.io/portfolio/projects/easyflix/)

![EasyFlix home](docs/screenshots/home.jpg)

## What it does

- Browses Movies, TV and Anime from existing local folders without reorganizing the source files. All library shows everything on one page, with one card per show for all its seasons.
- Reads messy file names: release tags, double season words, codecs, episode titles and group names are not part of the title.
- Keeps removable and offline media represented instead of dropping titles when a drive disconnects.
- Uses a rebuildable SQLite catalog while the filesystem remains the source of truth.
- Finds posters, backdrops and descriptions by itself (TMDB for movies with your free key, TVmaze for shows, AniList for anime). Only a sure match is taken; the rest become a question with pictures to choose from.
- Shows what people think of a title, and where that number comes from: TMDB, TVmaze or AniList. It asks again after 30 days.
- Keeps all of that on your PC, in `%LOCALAPPDATA%\EasyFlix`: titles, posters, descriptions, ratings, favorites and your place in every video. It is all there without internet.
- Gives phone and camera videos a picture from the video itself, shown as a photo print. They are never looked up online.
- Tracks playback progress, resume state, Continue Watching, Up Next and Watch History. A renamed or moved file keeps its place.
- Leaves a cinema ticket for every movie you finish, with a line for who was there.
- Picks a movie for you that fits the evening: any length, under 1 h 30 or under 2 h.
- Supports Favorites / Watchlist plus manual watched and unwatched controls.
- Moves to another PC with one file: titles, pictures, favorites, places and tickets, also when the drives have other letters there.
- Keeps a daily copy of the library (the last seven) and offers it if the library file is ever damaged.
- Looks for a new version when you ask it to, and installs only the published file (SHA-256 checked).
- Looks for movie folders on the PC by itself at the first start, by names and sizes only, and adds one with a click.
- Adds a folder by dropping it on the window; posters appear while EasyFlix is still looking through it.
- Works with the keyboard and screen readers, and follows the Windows settings for animations and contrast themes.
- Imports prepared lists with titles, descriptions and pictures, in the window or by command:
  `EasyFlix.exe --import-handoff "<handoff-path>"`
- Supports the dedicated `.easyflixhandoff` file association.
- Ships as a native per-user Windows installer and a self-contained portable executable.
- Has no runtime LLM dependency.

## Local-first and non-destructive

Normal EasyFlix browsing and refresh operations do not move, rename, remux, recompress or delete your media. The application layers local catalog state, metadata, artwork, playback state and automation on top of the filesystem you already own.

Disconnected storage is represented explicitly as Online, Offline or Missing so removable-drive libraries remain understandable even when a disk is not attached.

## Screenshots

The pictures show the current source. The 1.4.0 download below still has the previous design. All titles and artwork are invented.

### Library

![EasyFlix library](docs/screenshots/library.jpg)

### Details

![EasyFlix details](docs/screenshots/details.jpg)

### Tickets

![A paper ticket for every finished movie](docs/screenshots/tickets.jpg)

### Pick for me

![EasyFlix picks a movie for tonight](docs/screenshots/pick.jpg)

### First start

![An empty shelf of liquid glass, and the places where EasyFlix found movies](docs/screenshots/first-start.jpg)

### Settings

![EasyFlix settings](docs/screenshots/settings.jpg)

## Download

The recommended option for most users is the per-user installer:

- `EasyFlix-Setup-1.4.0.exe`

A self-contained portable build is also available:

- `EasyFlix-v1.4.0-win-x64.exe`

Both are attached to the [EasyFlix 1.4.0 release](https://github.com/marcelosofficial-ctrl/EasyFlix/releases/tag/v1.4.0).

Verify downloads with `SHA256SUMS.txt`.

### SHA-256

| Asset | SHA-256 |
| --- | --- |
| `EasyFlix-Setup-1.4.0.exe` | `4a8f8bafddf8c131e2b4149f02a4336c270d4f602890d024cee14fcfb45991f5` |
| `EasyFlix-v1.4.0-win-x64.exe` | `5978a4645a065513b21f3749d97b20ec5dee435b04c12133d2b5d1db057b4c8c` |

The current binaries are not code-signed. Windows may therefore show normal warnings for an unsigned application downloaded from the internet.

## Import a prepared list by command

The Add media page and the command share the same trusted backend.

Canonical flow:

`validate -> backup -> local Refresh -> import -> local Refresh -> final verification -> deterministic result/report`

For local tools or AI agents:

```text
EasyFlix.exe --import-handoff "C:\path\to\media.easyflixhandoff"
```

EasyFlix uses `.easyflixhandoff` for its dedicated association and does not take over generic `.txt` files.

See [docs/ADDING_MEDIA.md](docs/ADDING_MEDIA.md) and [docs/AI_MEDIA_INTAKE_PROTOCOL.md](docs/AI_MEDIA_INTAKE_PROTOCOL.md).

## Architecture

- C# / .NET 10
- WPF desktop UI
- SQLite local catalog and state
- Filesystem-authoritative discovery
- Cached metadata and artwork
- Multi-drive Online / Offline / Missing state
- Windows per-user installer
- Self-contained win-x64 portable build

The source is organized into:

- `src/EasyFlix.App` - desktop UI and Windows integration
- `src/EasyFlix.Core` - catalog, scanning, identity, playback and safety logic
- `src/EasyFlix.Setup` - native installer
- `tests/EasyFlix.Core.Tests` - automated regression and contract coverage

## AI-assisted contributor protocol

For substantial AI-assisted work, authorized workers should load the owner's shared **MARCELO AI OPERATING SYSTEM** master (current version 1.1.0):
[Open the private master specification](https://github.com/marcelosofficial-ctrl/marcelosofficial-ctrl-development/blob/main/RESEARCH/LAUREN_TAN_AI_SYSTEMS/MASTER_AI_OPERATING_SPEC_2026-12-26.md).

The master governs cross-project working method. This README, `docs/AI_MEDIA_INTAKE_PROTOCOL.md`, `docs/ADDING_MEDIA.md`, the code, tests and current project decisions remain authoritative for EasyFlix.

Before acting, an AI worker must fetch the current branch and HEAD, read the relevant project documentation, inspect recent changes and define the exact outcome and acceptance criteria. Preserve existing project state and assign one primary writer per change.

EasyFlix-specific invariants:
- The filesystem is authoritative. The catalog is rebuildable and must not become authority over the user's media files.
- Normal browsing, refresh and maintenance must not move, rename, delete, remux or recompress original media.
- Do not bulk-delete, relocate or rename files; do not modify excluded folders; do not create title-specific production hacks.
- Keep disconnected storage represented explicitly; do not delete historical catalog entries just because a drive is offline.
- Use the existing explicit import-handoff contract. Do not invent or silently modify its schema.
- An import is not successful unless its durable report says `RESULT=PASS`, `EXIT_CODE=0` and `UNRESOLVED=0`; preserve the `REPORT` path.
- Keep `.easyflixhandoff` as the only optional dedicated file association. Never associate generic `.txt` files.
- Do not turn EasyFlix into a cloud streaming service or imply that it distributes media.
- Do not claim Windows runtime verification from source inspection or a workflow definition alone. The current GitHub build/test workflow is manual-only (`workflow_dispatch`); inspect actual run IDs before reporting CI results.
- Do not trigger workflows, publish releases, change installer behavior or alter user media as part of documentation-only master adoption.

A new AI session should read the shared master, then this README and the relevant project protocols. A continuation should refresh the live branch and resume existing work without resetting, reordering or deleting progress.

## Validation

The public 1.4.0 snapshot comes from the privacy-sanitized release candidate that completed:

- 219/219 automated tests
- Release build validation
- native installer/package validation
- isolated install/uninstall validation
- public-path/privacy checks
- exact installer and portable SHA-256 verification

[![Windows build and test](https://github.com/marcelosofficial-ctrl/EasyFlix/actions/workflows/windows-manual-build-test.yml/badge.svg)](https://github.com/marcelosofficial-ctrl/EasyFlix/actions/workflows/windows-manual-build-test.yml)

On 17 December 2026 the manual Windows workflow ran on `main`: [run 50095442710](https://github.com/marcelosofficial-ctrl/EasyFlix/actions/runs/50095442710). `dotnet test` reported Passed 219, Failed 0, Skipped 0. That is a GitHub-hosted `windows-latest` result for the public source. It does not replace the 1.4.0 installer or SHA checks.

The GitHub workflow in this repository is deliberately manual-only through `workflow_dispatch`. Local validation remains the normal development path.

## Privacy and safety boundaries

EasyFlix keeps user catalog state, settings, history, Favorites, playback progress and provider credentials in per-user local state. Those runtime files are not part of this repository or release package.

Provider credentials are stored for the current Windows user. Legacy ReelShelf state remains readable for migration compatibility.

This public repository is a sanitized current snapshot. The private development Git history is intentionally not published because historical development commits contained machine-specific test examples that are not needed by users or contributors.

## Known boundaries

EasyFlix is a local Windows media library, not a cloud streaming service or media server. It does not distribute media and does not make the application the authority over the user's underlying files.

## Build from source

Requirements:

- Windows
- .NET 10 SDK

Build and test:

```powershell
dotnet restore EasyFlix.slnx
dotnet test EasyFlix.slnx -c Release
dotnet build EasyFlix.slnx -c Release
```

## License

EasyFlix source code is released under the MIT License. See [LICENSE](LICENSE).

Two fonts are included under the SIL Open Font License 1.1, with their license files next to them in `src/EasyFlix.App/Assets/Fonts`: [League Gothic](https://github.com/google/fonts/tree/main/ofl/leaguegothic) by The League Gothic Project Authors, and [Nanum Pen Script](https://github.com/google/fonts/tree/main/ofl/nanumpenscript) by NHN Corporation.

This product uses the TMDB API but is not endorsed or certified by TMDB. Show information from TVmaze is licensed under CC BY-SA.
