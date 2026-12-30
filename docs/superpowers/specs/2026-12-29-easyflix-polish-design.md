# EasyFlix polish: design

Date: 2026-12-29. Branch: `design/polish-2026-12-29`.

**Status:** approved by the owner on 2026-12-29, including one window with pages. "My call" marks what was proposed and accepted with that approval.

## 1. Why

EasyFlix is a portfolio project for getting a job. It has to look like a finished product to someone who sees it for two minutes, and work well for someone who keeps it. The owner wants it sleek, modern, close to an Apple product, with smooth motion, and not AI-looking.

## 2. Goals

1. One calm, consistent look across the whole app.
2. A new user gets from first launch to seeing their movies with one choice: a folder.
3. Everything works by mouse, by keyboard and with a screen reader.
4. A 400-title library opens fast and never freezes.
5. Every bug in section 9 is fixed.

## 3. Not in this round

- **Automatic library (round 2):** posters and descriptions without a manual step, IMDb and Rotten Tomatoes scores, automatic subtitles, running times for every title. These need the owner's decisions on provider keys and on when EasyFlix may use the internet. Until then the rule stays: startup and refresh never contact a provider.
- **After the look is approved in the running app:** README text, portfolio pictures. New screenshots are part of this round.
- **Not without a separate yes:** merge, release, installer change, workflow run, new package, push.
- **Never:** moving, renaming, deleting or re-encoding the user's media.

What would make this a failure: a rebuild that loses features, motion that gets in the way, claims on screen that are not true, or a slower app.

## 4. Approaches

**Layout** (chosen by the owner)

| Option | Gain | Cost |
| --- | --- | --- |
| **Fixed sidebar (chosen)** | You always see where you are | 208 px of width; replaces the collapse on scroll that `DESIGN_DNA.md` section 8 describes |
| Top bar | More room for artwork | Tight in small windows |
| Hiding sidebar | Keeps today's behaviour | Navigation disappears while browsing |

**Structure** (my call)

| Option | Gain | Cost |
| --- | --- | --- |
| Restyle all nine windows where they are | Smallest change | Still pop-ups on top of pop-ups; first run stays broken in shape |
| **One window with pages (recommended)** | Feels like one product; the sidebar is always there; less duplicate styling | Window code moves into pages, and tests that name the old windows are updated |
| Move to another UI framework | Modern controls | A rebuild, new packages, high risk. Rejected |

Only confirmations and Windows file pickers stay as separate windows.

## 5. Pages

Mockups are in [2026-12-29-easyflix-polish/](2026-12-29-easyflix-polish/). All titles and art in them are invented.

### Sidebar and window

- 208 px: Home, Library, Movies, TV Shows, Anime, Favorites, with counts. At the bottom: Add media, History, Settings.
- One selected state: soft grey fill, white text, tinted icon. The fill slides to the new item.
- Below 1100 px of window width it becomes a 64 px icon rail with tooltips. It switches at once, with no width animation.
- While EasyFlix checks folders, a quiet line above Add media says so. The permanent status bar goes away. Results that matter appear as a short message at the bottom.
- Artwork runs under the title bar. Minimise, maximise and close are drawn by EasyFlix. The Windows 11 snap menu must still work on the maximise button; if it cannot be made reliable, the normal Windows title bar stays, coloured to match.
- Minimum size drops from 980 x 680 to 720 x 520, and the first size always fits the screen. Today's minimum is taller than the space on a 1366 x 768 laptop at 125% scaling.

### Home ([mockup](2026-12-29-easyflix-polish/home.jpg))

- Large artwork with title, year, kind, quality, description, **Play**, **Details** and a favourite button. Quality, including "4K HDR", comes from the file name as it does today.
- The feature changes every 12 seconds as it does now. It stops while the pointer or keyboard focus is on it, and next to the dots there is a pause button. A folder check no longer resets it to the first title.
- **Play** opens the title and starts the right file: the one in progress, else the next episode, else the first one available.
- Shelves: Continue watching, Up next, Recently added, Movies, TV Shows, Anime. A shelf with nothing in it is not shown.
- Continue watching uses wide cards with a thin violet bar and the time left. Clicking the picture resumes. Clicking the title opens details.
- Not every title has wide artwork (TVmaze gives none). Those use their poster, sharp in the middle, over an enlarged soft copy of itself.

### Library, Movies, TV Shows, Anime, Favorites, Search ([mockup](2026-12-29-easyflix-polish/library.jpg))

- One page design for all of them: heading, count, a sort menu and a show menu (Everything, Ready to play, Not connected).
- The separate Offline page becomes the "Not connected" choice. The Grouped/Combined choice goes, because the sidebar already has Movies, TV Shows and Anime.
- Posters are 2:3 at one fixed size, 168 x 252, centre-cropped. Leftover width goes into the gaps, so the right edge always lines up. This keeps the "one fixed viewport" rule.
- Title and year sit under the poster, not on it. "Available" is not repeated on every card. Only a problem is shown: "Drive E: not connected".
- A title without a poster gets a designed card with its name.
- `Ctrl K` or `Ctrl F` goes to search. `Esc` clears it, and otherwise goes back, as it does today.

### Details ([mockup](2026-12-29-easyflix-polish/details.jpg))

- Backdrop, poster, title, facts, description, then **Play** or **Resume at 51:40**, Start over, favourite and a menu with Mark watched, Mark unwatched and Open file location.
- Season tabs and an episode list with progress or "Watched". Movies with several files show them as versions.
- A movie's running time is shown only when FFprobe is installed and can read it.
- Audio and subtitle menus show plain names. They only appear when the player can use them, which today means mpv. With VLC or the Windows player, the page lists the tracks and says to choose them in the player.
- The "EasyFlix" watermark over the poster is removed.

### First run and Add media ([mockup](2026-12-29-easyflix-polish/first-run.jpg))

- An empty library opens on "Where are your movies?": drop a folder, choose one, or use the Windows Videos folder.
- Posters appear while the scan runs. There are no player or provider questions. If no player is found, EasyFlix says so at the first Play.
- Add media is the same page plus **Import a prepared list**, for `.easyflixhandoff`, `.txt` and `.json` files. The AI instructions, the format guide and the double-click option stay, one level down.
- A folder can be dropped anywhere in the window. EasyFlix asks before adding it. For a dropped video file it offers the folder the file is in. A dropped prepared list opens the import preview.
- If the chosen folder has no videos, or its drive is not connected, the page says which and offers another folder.
- A folder inside one that is already added is refused with the reason. The same goes for a folder that contains one already added.

### History

- A page with the same rows and filters as today. Clear all still asks first. Clearing one item offers Undo for a few seconds.

### Settings ([mockup](2026-12-29-easyflix-polish/settings.jpg))

- **Folders:** each folder with its status and count, Add, Remove, Check now, folders to skip.
- **Playback:** which player EasyFlix found, and a way to choose another.
- **Artwork and subtitles:** the TMDB, SubDL and OpenSubtitles keys, stored exactly as today, and "Update artwork and descriptions" (today's Sync metadata).
- **Library tools:** today's Library Maintenance table and all its actions. One main button does the full run; the single steps sit in a menu. The activity log is here too. The scan starts when this tab opens, not when Settings opens.

## 6. Look

**Colour.** The `DESIGN_DNA.md` palette, as named tokens in one file. Today there are 136 different colour values. Checked contrast:

| Pair | Ratio | Use |
| --- | --- | --- |
| `#F8FAFF` on `#05060A` | 19.4 | headings |
| `#C7D0DD` on `#05060A` | 13.0 | body |
| `#8E9AAD` on `#151A23` | 6.1 | small text |
| `#7B6CFF` on `#05060A` | 5.2 | progress, focus ring, logo dot |
| `#A79DFF` on `#05060A` | 8.6 | small selected icons |
| White on `#7B6CFF` | 3.9 | too low for text, so not used |

The main button is off-white with dark text. Violet marks progress, selection and focus only.

**Type.** Segoe UI Variable on Windows 11, Segoe UI on Windows 10. Sizes: 54 feature, 46 details title, 30 page title, 18 shelf, 14.5 body, 13.5 label, 12.5 caption, 11.5 smallest. WPF has no letter-spacing setting; if the largest titles look loose next to the mockup, a small text element handles those titles only.

**Shape.** Radius 9 for controls and posters, 12 for panels. Thin borders. Shadow only on the raised card, menus and dialogs.

**Icons.** Segoe Fluent Icons with Segoe MDL2 Assets as the Windows 10 fallback. Every planned icon exists in both fonts on Windows 11. The Windows 10 copy of the older font could not be checked, so any icon it lacks falls back to a text label.

**Words.** Plain English, two to four words per button. No developer language such as "Reconciled 2 online root(s)". The old name "ReelShelf" disappears from the screen. Stored paths and the encryption label that use it stay, or saved keys would be lost.

## 7. Motion

Timings stay as in `DESIGN_DNA.md`: 220 ms for navigation, 260 ms for opening a title, 240 ms for the startup fade. Press feedback is 120 ms. Everything eases out, nothing bounces, and only position, scale and opacity move. Built-in WPF easing matches the taste curves: `QuinticEase` for small things, `ExponentialEase` for large ones.

| You asked for | In EasyFlix | How it works | Reduced motion |
| --- | --- | --- | --- |
| Page transition | A clicked poster grows into the details page, and goes back to its place on Back | Read both positions, move and scale the details poster between them, fade the rest | Fade only |
| Section transition | New page fades in and rises 8 px; the sidebar fill slides | Position and opacity, 220 ms | Fade only |
| Parallax | Feature artwork moves slower than the page and fades out as you scroll | Position set from the scroll event, no timers | Off |
| Cursor interaction | The poster under the pointer lifts to 1.035 and a soft light follows the pointer, like Apple TV | One light layer, only on that poster | Lift and light off, brighter border instead |
| Scroll | Mouse wheel glides over 180 ms. Touchpads stay direct | Each notch moves the target; a new notch continues from the current position | Off |
| Media showcase | Feature artwork cross-fades; posters fade in once loaded | Two layers, 220 ms | Changes only by hand |
| Small interactions | Buttons press to .97; the heart fills; menus grow from their button | 120 to 180 ms | Colour change only |

Rules: a click during a transition is never ignored, and Back works halfway through. Keyboard moves inside a list are instant. The poster light is the one decorative effect; if it misses the frame target or feels cheap in the running app, it goes.

This replaces the current wheel jump on Home, where the first scroll skips past the feature.

## 8. Keyboard, screen readers, speed

**Keyboard and screen readers**

- Every control has a name. A poster reads "Harbor Lights, TV show, 3 seasons".
- Tab moves between areas; arrow keys move inside a shelf or grid. Hidden buttons cannot get focus. The focus ring is 2 px violet with a gap.
- Closing a page returns focus to the item that opened it. Dialogs hold focus and close with `Esc`.
- Short messages are announced. Windows high contrast colours are used when that mode is on. The Windows "animation effects" setting controls reduced motion, also while the app is open.

**Speed**

- Only visible rows of posters exist. WPF has no built-in wrapping list that does this, so titles are grouped into rows inside a standard virtualised list. No package.
- Images are decoded at the size shown, away from the interface thread, in a small shared cache.

| Same PC, same 400 titles | Version 1.4.0 | Target | Measured now |
| --- | --- | --- | --- |
| Titles on screen and usable after launch | 4.0 to 6.0 s | under 2.5 s | 1.0 to 1.4 s |
| Memory on Home | 966 to 976 MB | under 400 MB | 158 to 208 MB |
| Memory after scrolling through the library | not measured | none set | 386 to 481 MB |
| Longest freeze opening Library | 3,138 ms | under 200 ms | 26 to 40 ms |
| Longest freeze, 1,000 episodes in one season | not measured | under 200 ms | 237 ms, missed |
| Frames on time while scrolling | not measured | 95% | 95 to 97% |
| Frames on time during page changes | not measured | 95% | 93%, missed |
| Frames on time while opening and closing a title | not measured | 95% | 90 to 92%, missed |

Measured on 2026-12-29 on a 1920 x 1080 screen at 60 Hz and 125%. Start: three runs of each version, alternating. "On time" means within 17.5 ms, to allow for timer rounding. A window in which nothing happens reaches only 87 to 90% on this PC, so 95% cannot be shown for the short transitions here. The late frames are single ones of 33 ms, mostly while a new page is being built, before it moves. No other PC was measured.

If a target is missed, the real number is reported, not hidden.

## 9. Bugs to fix

"Seen" means it happened in the running app. "Code" means found by reading, to be confirmed with a failing test or a run first.

| # | Bug | Found |
| --- | --- | --- |
| 1 | First run opens a blank white window with an error box | Seen |
| 2 | Audio, subtitle and history menus show raw or unreadable text | Seen |
| 3 | Tracks are counted twice | Seen |
| 4 | Audio and subtitle menus do nothing with VLC or the Windows player | Code |
| 5 | A folder can never be removed: each refresh adds back every folder it has known | Code |
| 6 | Screen readers read out code instead of titles; hidden buttons take focus | Seen |
| 7 | Garbled characters on screen, patched at runtime by `LegacyTextPolish`. The text itself gets fixed and the patch is deleted | Seen |
| 8 | Library Maintenance counts seasons as shows | Seen |
| 9 | Empty "TV Shows" and "Anime" headings on Home | Seen |
| 10 | Window can be larger than a small laptop screen | Code |

**How removing a folder works (bug 5).** The folder goes on a "removed" list in EasyFlix's settings. It is no longer scanned, and titles that exist only there are hidden. Nothing is deleted, so adding it back restores watch history and favourites. No change to the database layout.

## 10. How it is built

- **Views.** `BrowseWindow` keeps the shell. Each page becomes a control in `src/EasyFlix.App/Views/`. View models and services are kept and extended, not rewritten.
- **Styles.** Tokens and control styles move to `src/EasyFlix.App/Theme/`. Pages contain no colour values.
- **Logic that needs tests** goes in `EasyFlix.Core`, because the test project only references that: row grouping, sort and filter, folder add and remove, which file Play picks, time-left text.
- **Existing tests.** All 219 keep running. Tests that check source text by old window name (for example `SetupBrowseRefreshContractTests`) are changed to protect the same behaviour in its new place. Each such change is listed for the owner. No test is deleted to get a pass.
- **Unchanged.** The command-line import, double-click import, playback tracking, subtitle safety rules and the rule that startup shows saved content first.
- **Settings and database.** Old settings files keep working. The one addition is the list of removed folders. Library tools also saves this settings file, so it must keep that list when it does.
- **Docs.** `DESIGN_DNA.md` sections 7 and 8 and `EASYFLIX_BROWSING_CONTRACT.md` are updated to match the approved layout, and the import guide gets the new poster size.

Order, each step built, tested and photographed before the next:

1. Bugs 2 to 5 and 8, test first.
2. Tokens, control styles, clean text, motion helper with reduced motion.
3. Window, sidebar, Home, Library, with virtualised lists and smaller images from the start.
4. Details and the poster transition.
5. First run, Add media, History, Settings.
6. Keyboard and screen reader pass, worst-case data pass, measurements.
7. Code review, security review, new screenshots, handoff.

## 11. Done means

- Every page matches its mockup in the running app, at 100%, 125%, 150% and 200% scaling and at the smallest window size.
- All tests pass, and every bug in section 9 has a test or a recorded check.
- Every action in the old windows can still be reached. A list shows where each one went.
- The whole app can be used without a mouse.
- The speed table has new numbers from the same PC and the same test library.
- The test media is unchanged, compared by file name, size and date before and after.

**Cannot be proven on the current PC:** real playback (no VLC or mpv installed), provider results (no keys), Windows 10, and other graphics cards. These stay marked as untested.

## 12. Left to the builder

Exact spacing, wording of small messages, control names, the size of the image cache, and how the scroll glide is written, as long as sections 6 to 8 hold.
