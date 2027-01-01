# EasyFlix Polish Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** Turn EasyFlix's nine windows into one polished window with pages, fix the ten bugs in the spec, and make a 400-title library fast.

**Architecture:** `BrowseWindow` keeps the shell (sidebar, search, page host, messages). Each page is a control in `src/EasyFlix.App/Views/`. Colours and control styles live in `src/EasyFlix.App/Theme/`. New rules that need tests are small static classes in `EasyFlix.Core`.

**Tech Stack:** .NET 10, WPF, SQLite, xUnit. No new package.

**Spec:** [docs/superpowers/specs/2026-12-29-easyflix-polish-design.md](../specs/2026-12-29-easyflix-polish-design.md)

**Execution:** native, in one session, one commit per task. The owner approved this order together with the design.

## Global Constraints

- Never move, rename, delete or re-encode user media.
- No merge, push, release, installer change, workflow run or new package without the owner's yes.
- Startup and refresh never contact a provider.
- Motion: 220 ms navigation, 260 ms opening a title, 240 ms startup fade, 120 ms press. Ease out, no bounce. Only position, scale and opacity move.
- Reduced motion follows `SystemParameters.ClientAreaAnimation`, also while the app is open.
- Pages contain no colour values. All colours come from `Theme/Colors.xaml`.
- Text contrast at least 4.5:1. Smallest text 11.5. White text is never placed on `#7B6CFF`.
- Off-white main button. Violet only for progress, selection and focus.
- Posters 168 x 252, centre-cropped, one fixed size.
- Screen text: plain English, two to four words per button, no "ReelShelf". Stored paths and `SecretStore` entropy that contain that name stay.
- All existing tests keep running. A test that names an old window is changed to protect the same behaviour in its new place, and is listed in the handoff.

Test command: `dotnet test EasyFlix.slnx -c Release`. Baseline: 219 passed.

## Review Focus

1. The same folder written another way (`D:\Movies\`, `d:\movies`), removed and added again: treated as one folder, and watch history returns. Test in Task 1.
2. A poster file that is missing, broken or replaced while showing: the name card appears, no crash, and the new picture is used. Check in Task 5.
3. Fast clicks: double click on a poster, Back while a title is still opening: ends on the right page, nothing stays dimmed. Check in Task 7.
4. A folder check finishing while the user has scrolled or is reading a title: scroll position, focus and the Home feature stay. Test in Task 2, check in Task 6.
5. A drive unplugged between opening a title and pressing Play: a clear message, no crash. Check in Task 7.

## Files

| New | Job |
| --- | --- |
| `Core/Services/LibraryFolders.cs` | Folder list rules |
| `Core/Services/LibraryView.cs` | Sort, filter, search, counts |
| `Core/Services/PosterGrid.cs` | Columns, gaps, rows |
| `Core/Services/PlaybackText.cs` | Time left, running time, episode line |
| `App/Theme/Colors.xaml`, `Controls.xaml`, `Cards.xaml` | Look |
| `App/Infrastructure/Motion.cs`, `SmoothScroll.cs`, `Artwork.cs`, `PosterLight.cs` | Motion and images |
| `App/AppDialog.xaml` | The one confirmation window |
| `App/Views/HomeView`, `LibraryView`, `DetailsView`, `AddMediaView`, `HistoryView`, `SettingsView`, `LibraryToolsView` | Pages |

Removed once their page exists: `TitleDetailsWindow`, `FirstRunWindow`, `MediaIntakeWindow`, `PlaybackHistoryWindow`, `PlaybackSettingsWindow`, `ProviderSettingsWindow`, `ActivityWindow`, `MainWindow`, `LibraryMaintenanceWindow`, `LegacyTextPolish`.

## Record (2027-01-01)

Done in the commits 6c19faf to f5429ae; every step below is ticked from those commits. What a tick does not say:

- **Task 10, step 3 stays open:** seen at 125 % only. 100, 150 and 200 %: NOT RUN.
- **Task 11:** three goals were missed and are written down with their numbers in the spec, section 8.
- **Task 12, step 1:** the review was done by the author. Its findings have tests in `SafeguardContractTests.cs`. A second reader found two more on 2026-12-31, both fixed on `build/movie-night-2027-01-01`.
- **Task 12, step 2:** all 550 test files have the same name, size and date as in the list from before Task 1.
- **Task 12, step 4:** where each old action went: `2027-01-01-watch-together.md`, section 5. Numbers and what was not tested: `docs/CHECKS_2027-01-01.md`.

---

### Task 1: Folders can really be removed (bug 5)

**Files:** Create `src/EasyFlix.Core/Services/LibraryFolders.cs`, `tests/EasyFlix.Core.Tests/LibraryFoldersTests.cs`. Modify `CatalogStore.cs`, `AppSettingsService.cs`, `LocalCatalogRefreshService.cs`, `MainViewModel.cs`.

**Interfaces, produces:**
- `record FolderAddResult(bool Added, string? Problem, IReadOnlyList<string> Folders, IReadOnlyList<string> Removed)`
- `LibraryFolders.Add(folders, removed, path) : FolderAddResult`
- `LibraryFolders.Remove(folders, removed, path) : (IReadOnlyList<string> Folders, IReadOnlyList<string> Removed)`
- `LibraryFolders.Effective(configured, known, removed) : IReadOnlyList<string>`
- `LibraryFolders.Parse(string) : string[]`, `LibraryFolders.Format(IEnumerable<string>) : string`
- `CatalogStore.HiddenRoots : IReadOnlyCollection<string> { get; set; }`
- `CatalogStore.LoadRootSummariesAsync(ct) : IReadOnlyList<CatalogRootSummary>` with `record CatalogRootSummary(string Path, bool IsOnline, int Movies, int TvShows, int Anime)`
- `AppSettings(..., string RemovedRoots = "")`

- [x] **Step 0:** Save name, size and date of every test media file, for the comparison in Task 12.
- [x] **Step 1: Failing tests**

```csharp
Assert.Equal([@"D:\Shows"], LibraryFolders.Effective([], [@"D:\Movies", @"D:\Shows"], [@"d:\movies\"]));
// Remove, then add back in another spelling
var gone = LibraryFolders.Remove([@"D:\Movies"], [], @"d:\movies\");
Assert.Empty(gone.Folders); Assert.Single(gone.Removed);
var back = LibraryFolders.Add(gone.Folders, gone.Removed, @"D:\MOVIES");
Assert.True(back.Added); Assert.Empty(back.Removed);
Assert.Equal(@"Already covered by D:\Movies.", LibraryFolders.Add([@"D:\Movies"], [], @"D:\Movies\Kids").Problem);
Assert.Equal(@"This includes D:\Movies\Kids, which is already added. Remove that one first.",
    LibraryFolders.Add([@"D:\Movies\Kids"], [], @"D:\Movies").Problem);
```

Store test: two roots, one title each, progress and favourite on the first. With `HiddenRoots` set to the first root, `LoadTitleSummariesAsync` returns one title and `LoadTitleDetailsAsync` returns no files from that root. After clearing it, both titles, the progress and the favourite are back.

- [x] **Step 2:** Run them. Expected: compile failure, then FAIL.
- [x] **Step 3:** Implement. The hidden filter goes into the `MediaFile` join of both queries, as parameters. `BuildScanOptionsAsync` uses `Effective` and sets `HiddenRoots`. `MainViewModel.ScanAsync` reads settings fresh and saves only `LibraryPath`, through `settings with { ... }`.
- [x] **Step 4:** Full suite passes. Commit `fix: let a library folder be removed without losing history`.

### Task 2: Sorting, rows, time and what Play picks

**Files:** Create `LibraryView.cs`, `PosterGrid.cs`, `PlaybackText.cs` in Core and one test file for each. Modify `CatalogStore.cs`, `MainViewModel.cs` (counts, bug 8).

**Produces:**
- `enum LibrarySort { Title, RecentlyUpdated, Newest }`, `enum LibraryShow { Everything, Ready, NotConnected }`
- `LibraryView.Arrange(titles, MediaKind? kind, IReadOnlySet<string>? onlyIds, LibraryShow show, LibrarySort sort, string? query) : CatalogTitleSummary[]`
- `LibraryView.CountTitles(IEnumerable<MediaItem>, MediaKind) : int`
- `LibraryView.SameTitles(IReadOnlyList<CatalogTitleSummary>, IReadOnlyList<CatalogTitleSummary>) : bool`
- `PosterGrid.Fit(double width, double card = 168, double minGap = 14) : (int Columns, double Gap)`
- `PosterGrid.Rows<T>(IReadOnlyList<T> items, int columns) : IReadOnlyList<IReadOnlyList<T>>`
- `PlaybackText.TimeLeft(double position, double? duration) : string`, `Duration(double seconds) : string`, `Position(double seconds) : string`, `Context(string? label) : string`
- `CatalogStore.LoadPlayTargetAsync(string titleId, ct) : string?` (media file id)

- [x] **Step 1: Failing tests**

```csharp
Assert.Equal("15 min left", PlaybackText.TimeLeft(5100, 6000));
Assert.Equal("1 h 4 min left", PlaybackText.TimeLeft(0, 3840));
Assert.Equal("Less than a minute left", PlaybackText.TimeLeft(5990, 6000));
Assert.Equal("Resume at 51:40", PlaybackText.TimeLeft(3100, null));
Assert.Equal("Season 1, E01 Pilot", PlaybackText.Context("Season 1 | E01  Pilot"));
Assert.Equal(6, PosterGrid.Fit(1080).Columns);
Assert.Equal(14.4, PosterGrid.Fit(1080).Gap, 3);   // 6 x 168 + 5 x 14.4 = 1080, right edge lines up
Assert.Equal(1, PosterGrid.Fit(100).Columns);
Assert.Equal([3, 3, 1], PosterGrid.Rows(Enumerable.Range(0, 7).ToArray(), 3).Select(r => r.Count));
```

`PosterGrid.Fit` picks the most columns whose gap is at least `minGap`, and never fewer than one. Sorting: "Newest" puts titles without a year last. `Ready` keeps only online titles. Counting: two seasons of one series count once. Play target, in order: file in progress, next episode after a finished one, first available file, `null` when nothing is available.

- [x] **Step 2:** Run, see them fail. **Step 3:** Implement. **Step 4:** Suite passes. Commit `feat: add library sorting, poster rows, time text and play target`.

### Task 3: Clean text (bug 7)

**Files:** every file listed by the garbled-text search; delete `LegacyTextPolish.cs` and `src/EasyFlix.Core/Services/MediaNameParser.cs` if the build shows nothing uses it. Create `tests/EasyFlix.Core.Tests/SourceTextTests.cs`.

- [x] **Step 1:** Failing test: no `.cs`, `.xaml` or `.md` file under `src` and `docs` contains garbled box-drawing characters, except parser code that must recognise old broken imports (listed by name in the test).
- [x] **Step 2:** Turn every garbled group back into the character it stands for. Screen text that says ReelShelf now says EasyFlix.
- [x] **Step 3:** Suite passes. Commit `fix: repair garbled text at the source`.

### Task 4: Colours, controls, motion, dialog (bugs 2 and 6, part)

**Files:** Create the three `Theme` files, `Motion.cs`, `SmoothScroll.cs`, `AppDialog.xaml(.cs)`. Modify `App.xaml` (only merges the theme).

**Produces:**
- Brushes: `Canvas #05060A`, `Surface #0B0E14`, `SurfaceHigh #111722`, `Raised #151A23`, `Line #263143`, `LineStrong #344154`, `Accent #7B6CFF`, `AccentDeep #5B55C8`, `AccentSoft #A79DFF`, `Cyan #35D3FF`, `Text #F8FAFF`, `TextSoft #C7D0DD`, `TextMuted #8E9AAD`, `Hover #0FFFFFFF`, `Selected #1AFFFFFF`, `Good #42D392`, `Warn #EBCB78`, `Bad #FF8E8E`.
- Styles: `MainButton`, `QuietButton`, `IconButton`, `NavItem`, `TabItemPill`, `Field`, `Card`, `Heading`, `ShelfHeading`, `Body`, `Caption`, plus default `ComboBox`, `TextBox`, `PasswordBox`, `CheckBox`, `ContextMenu`, `MenuItem`, `ToolTip`, `ScrollBar`, `ProgressBar`, `DataGrid`.
- `Motion.On : bool`, `Motion.Changed : event`, `Motion.Fade(el, to, ms)`, `Motion.Slide(TranslateTransform, axis, to, ms)`, `Motion.Scale(ScaleTransform, to, ms)`, `Motion.Enter(FrameworkElement)`; constants `Press 120`, `Chrome 220`, `Focus 260`, `Start 240`.
- `SmoothScroll.Enabled` attached property for a `ScrollViewer` or list.
- `AppDialog.Ask(Window, title, body, verb) : bool`, `AppDialog.Tell(Window, title, body)`.

- [x] **Step 1:** Failing test `ThemeTests`: only `Theme/Colors.xaml` contains hex colours; the combo box template contains `ContentTemplateSelector` and a `Foreground`. Old windows are exempt by name until their task removes them; the list must be empty after Task 9.
- [x] **Step 2:** Implement. Animations omit `From`, so an interrupted one continues from where it is.
- [x] **Step 3:** Run the app: audio, subtitle and history menus show readable names. Commit `feat: add shared theme, motion and dialog`.

### Task 5: Fast artwork and poster grid

**Files:** Create `Artwork.cs`, `PosterLight.cs`, `Theme/Cards.xaml`, `Views/LibraryView.xaml(.cs)`. Modify `CardFramingContractTests.cs` to read `Theme/Cards.xaml`.

**Produces:** `Artwork.Path` and `Artwork.Width` attached to `Image`; `Artwork.Failed` (bool) which shows the name card; templates `PosterCard`, `WideCard`; `LibraryView` bound to `BrowseViewModel.PageRows`.

Images load on a worker with `BitmapCacheOption.OnLoad`, `DecodePixelWidth` = shown width x screen scale, then `Freeze`. Cache key: path, width, last write time. Limit: 240 images, oldest out. A row that scrolls away before its image is ready drops the result. The grid is a `ListBox` of rows, recycling, `ScrollUnit=Pixel`. Arrow keys move between cards, Tab leaves the grid.

- [x] **Step 1:** Update the framing test; see it fail. **Step 2:** Implement.
- [x] **Step 3:** Check with the demo library: a missing and a broken poster both show the name card.
- [x] **Step 4:** Commit `feat: load artwork at the shown size and draw only visible posters`.

### Task 6: Window, sidebar, Home (bugs 6, 9, 10)

**Files:** Rewrite `BrowseWindow.xaml(.cs)`; create `Views/HomeView.xaml(.cs)`; modify `BrowseViewModel.cs`, `WindowChromeService.cs`; update `CachedFirstStartup`, `SearchEmptyState` and `HistoryFavoritesRefresh` tests only where a file moved.

**Produces:** `BrowseWindow.ShowPage(AppPage page)`, `enum AppPage { Home, Library, Movies, Tv, Anime, Favorites, AddMedia, History, Settings }`, `BrowseWindow.OpenTitle(CatalogTitleSummary title, string? mediaFileId, bool play, FrameworkElement? from)`, `BrowseWindow.Say(string message, string? action = null, Action? run = null)`, `BrowseViewModel.PageRows`, `Sort`, `Show`, `IsChecking`, `HasLibrary`.

- [x] **Step 1:** Build the shell: 208 px sidebar, 64 px rail under 1100 px, title bar over the artwork with a working snap menu, first size inside the work area, minimum 720 x 520. `Ctrl K` and `Ctrl F` focus search; `Esc` clears it, else goes back. `Say` also raises a UI Automation notification.
- [x] **Step 2:** Build Home: feature with 220 ms cross-fade, dots, pause button, 12 s timer that stops on hover, focus, reduced motion or an inactive window; parallax from the scroll event; six shelves, empty ones hidden. Shelves are virtualised. A title without wide artwork shows its poster over an enlarged copy decoded at 32 px, which looks soft without a blur effect.
- [x] **Step 3:** Lists are only replaced when `LibraryView.SameTitles` is false, and the feature keeps its title after a refresh.
- [x] **Step 4:** Checks in the running app: a new file added while scrolled keeps the position; snap menu; 720 x 520; startup order tests pass. Commit `feat: one window with a fixed sidebar and a new Home`.

### Task 7: Details and the poster transition (bugs 2, 3, 4)

**Files:** Create `Views/DetailsView.xaml(.cs)`; modify `TitleDetailsViewModel.cs`; delete `TitleDetailsWindow`; repoint `ManualWatchState`, `OfflineMarkUnwatched`, `OfflineOpenLocationFeedback`, `FavoriteTitleStore` tests.

**Produces:** `DetailsView(CatalogStore, string titleId, string? mediaFileId)`, `Task LoadAsync()`, `Task PlayAsync()`, `event Changed`.

- [x] **Step 1:** Repoint the tests; see them fail. **Step 2:** Build the page: seasons as tabs, episode list with progress, versions for movies, facts, menu.
- [x] **Step 3:** Track reading keeps only the newest request, so tracks are listed once. Menus show only when the player supports selection; otherwise the tracks are listed as text with "Choose these in VLC."
- [x] **Step 4:** Poster transition: 260 ms from the card's place, back to the same card on Back, fade only when the card is gone or motion is off.
- [x] **Step 5:** Checks: demo file with 2 audio and 3 subtitle tracks shows exactly 2 and 3; double click; Back while opening; file removed before Play. Commit `feat: new details page with poster transition`.

### Task 8: First run and Add media (bug 1)

**Files:** Create `Views/AddMediaView.xaml(.cs)`; modify `App.xaml.cs`, `MediaIntakeGuide.cs` (poster size); delete `FirstRunWindow`, `MediaIntakeWindow`; replace `SetupBrowseRefreshContractTests` with one that checks that adding a folder saves it and then calls `RefreshAsync`.

- [x] **Step 1:** Update the test; see it fail. **Step 2:** Build the page and window-wide drop: folder, video file, prepared list. Copy is fixed by the spec mockup.
- [x] **Step 3:** Checks: empty profile opens on "Where are your movies?"; a folder without videos says so; the prepared-list import still previews, backs up and verifies. Commit `feat: start with one question and add media by dropping a folder`.

### Task 9: History, Settings, Library tools

**Files:** Create `Views/HistoryView`, `SettingsView`, `LibraryToolsView`; delete the remaining old windows; update `HistoryFavoritesRefresh` and `LibraryMaintenanceBrowseRefresh` tests.

- [x] **Step 1:** Update tests; see them fail. **Step 2:** Build History with Undo for one item. **Step 3:** Build Settings with four tabs as in the spec. Keys use `SecretStore` unchanged. **Step 4:** Move Library tools: one main button, the single steps in a menu, activity below; the scan starts when the tab opens.
- [x] **Step 5:** `ThemeTests` exempt list is empty. Every old action is found in its new place; write the list for the handoff. Commit `feat: bring history, settings and tools into the window`.

### Task 10: Keyboard, screen reader, worst cases

- [x] **Step 1:** Walk the whole app with Tab, arrows, Enter and Esc through UI Automation. No unnamed control, no hidden control with focus, focus returns after Back.
- [x] **Step 2:** Worst-case library: 120-character title, one letter, Japanese and Arabic names, no year, no poster, 60 episodes, zero titles in a kind. Nothing overlaps or leaves the window.
- [ ] **Step 3:** 100, 125, 150 and 200% scale and 720 x 520. High contrast. Reduced motion on and off while running.
- [x] **Step 4:** Fix what fails. Commit `fix: keyboard, screen reader and long-text gaps`.

### Task 11: Measure

- [x] **Step 1:** Same PC, same 400-title library, same way as before: ready time, memory, longest freeze. Targets: 2.5 s, 400 MB, 200 ms.
- [x] **Step 2:** Frame times while scrolling and opening a title. Target: 95% within 16.7 ms. If the poster light misses it, remove the light.
- [x] **Step 3:** Record real numbers in the spec table. Commit `docs: record measured speed`.

### Task 12: Review and hand over

- [x] **Step 1:** Code review and security review of the branch; fix confirmed findings with tests.
- [x] **Step 2:** Compare test media by name, size and date with the list taken before Task 1: no difference.
- [x] **Step 3:** Update `DESIGN_DNA.md` sections 7 and 8, `EASYFLIX_BROWSING_CONTRACT.md`, `ADDING_MEDIA.md`, and `docs/screenshots`.
- [x] **Step 4:** Write the handoff: what changed, where each action went, changed tests, numbers, what was not tested. Commit. Ask the owner before any push.
