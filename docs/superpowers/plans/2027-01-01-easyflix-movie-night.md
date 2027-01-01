# EasyFlix movie night: plan

> Executed inline with superpowers:executing-plans, without subagents. Tests first.

**Goal:** the parts of `docs/superpowers/specs/2027-01-01-easyflix-movie-night-design.md`, in that order.
**Architecture:** rules and storage in `EasyFlix.Core` (tested), windows and movement in `EasyFlix.App`. The catalog stays at schema 1 plus new tables made with `CREATE TABLE IF NOT EXISTS`, so version 1.4.0 can still open it.
**Tech stack:** .NET 10, WPF, SQLite, xUnit. No new package.

## Global constraints

- Never touch media files. No merge, release or workflow run.
- All tests of round 1 stay green (387). 0 warnings.
- Movement: transform and opacity only, last picture at once when `Motion.On` is false.
- Secrets never leave `SecretStore`.

## Review focus

1. A library from 1.4.0: after the first check favorites, pictures and places are still there under the better name.
2. Two files of the same size: a place must never jump to the wrong film.
3. No internet, or a source that answers slowly or with nonsense: the app stays usable and asks again later.
4. A name made of only digits, only brackets, or 250 characters.
5. Bringing a library in while the old one is in use, or from a file that is not a library.

## Tasks

### 1. Names
Files: `MediaNameParser.cs`, `LibraryIdentityHeuristics.cs`, `MediaScanner.cs`, `CatalogSnapshotBuilder.cs`, new `HomeVideo.cs`; test `NameListTests.cs` with the 96 names as `names.tsv`.
- [x] The list as one test per name, through `MediaScanner` and `CatalogSnapshotBuilder` on empty dummy files. See the 47 fail.
- [x] One reader for title and year; folder context ends at the added folder; home videos by name.
- [x] Favorites, pictures and matches move to the new title id in `ReplaceOnlineRootAsync` (test: old id, new id, both).

### 2. Places
Files: `PlaybackLauncher.cs`, `PlaybackProgressPolicy.cs`, `CatalogStore.cs`, `CatalogReconciler.cs`.
- [x] `PlaybackProgressPolicy.EndPosition(last, duration)`: the end only when the last place is near it.
- [x] A new file with the same size and change date as exactly one missing file takes over its place, and the old entry goes.
- [x] A root that is gone after the scan is marked offline.

### 3. Daily copy
Files: new `LibraryCopies.cs` in Core, `App.xaml.cs`.
- [x] One copy per day, seven kept, one per new version; `NewestGood()`; offered when the library is damaged.

### 4. Posters by themselves
Files: `CatalogMetadataEnrichmentService.cs`, `MetadataMatchPolicy.cs`, new `AniListArtworkProvider.cs`, new table `LookupState`, `BrowseViewModel.cs`, `SettingsPage`, `DetailsPage`.
- [x] A wrong year is never a sure match. AniList for anime. 30 days of rest after no match.
- [x] Runs after each folder check, in the background, stops with the window; switch in Settings; credits.
- [x] "Which one is it?" with up to three pictures.

### 5. Movie night
Files: new `Assets/Fonts`, `Views/StartupIdent`, `Views/PickPage`, `Views/LightsDown`, `Views/TicketView`, `HistoryPage`, `HomePage`, `AddMediaPage`, `Cards.xaml`; new table `Ticket`.
- [x] Each scene, its still version, keyboard and screen reader text. Pictures before and after.

### 6. Another PC and updates
Files: new `LibraryFile.cs`, new `UpdateCheck.cs`, `SettingsPage`.
- [x] Save, bring in, new drive letters; never keys (test).
- [x] Newest release, SHA-256, start on click only.

### 7. One pass over the folders
- [x] The scan reads each folder once and hands size and date on. Measured with 5,000 files before and after.

### 8. Proof
- [x] Whole suite, real app with dummy media, libraries of 1.4.0, review of the whole branch, docs, push.
