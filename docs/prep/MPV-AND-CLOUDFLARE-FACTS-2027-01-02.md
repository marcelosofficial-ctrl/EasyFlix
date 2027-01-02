# mpv file to ship, and the free Cloudflare setup: facts for the owner's yes

From Marcelo's main Claude chat, 2027-01-02. Research only: nothing downloaded or installed, no account made. Tags: VERIFIED (read today at the URL) / INFERRED / UNKNOWN.

## A. mpv for Windows x64

**Builds mpv.io links to** (VERIFIED, https://mpv.io/installation/): shinchiro, zhongfly, and the first-party GitHub CI build (`mpv-player/mpv` tag `git-release`). The page says: "All binary packages are unofficial third-party builds, except as noted."

- **zhongfly/mpv-winbuild**, latest `2027-01-01-d24e7fb002` (published 2027-01-01 13:23 UTC, mpv commit d24e7fb002, clang):
  - `mpv-x86_64-20270101-git-d24e7fb002.7z`: "for 64 bit system"
  - `mpv-x86_64-v3-…`: "for 64 bit system with cpu not older than Intel Haswell or AMD Excavator"
  - **Size 34,683,087 bytes (33.1 MiB), SHA-256 `a61c2b9228e5c514903abefd5851bfe0bbf6038fe3f5a30354f832e705fd1a22`** (VERIFIED 2027-01-02 06:50 UTC: downloaded from the release's own link in a cloud sandbox, hashed, checked to be a 7z file, never opened or run, then deleted. The release page was rate-limited, so GitHub's published digest was not compared).
  - The README says "The last 30 days of builds will be retained."
- **shinchiro/mpv-winbuild-cmake**, latest `20261210`. The player asset was hidden on the page, so its name is INFERRED and its size and hash are UNKNOWN.
- `mpv-dev-*` is libmpv (`libmpv-2.dll`), not the player (VERIFIED, zhongfly README). `mpv-debug-*` is a debug build.
- v3 needs a Haswell (2013) or Excavator (2015) CPU or newer (VERIFIED build flag `x86-64-v3`). On older CPUs it would likely fail (INFERRED). For "any computer", ship the **plain x86_64** build.

**Licence** (VERIFIED, https://github.com/mpv-player/mpv/blob/master/Copyright): "mpv as a whole is licensed under the GNU General Public License GPL version 2 or later"; "Linked libraries still can affect the final license". The player builds are GPL (INFERRED, strong: they bundle x264/x265).

Shipping a GPL mpv.exe next to MIT EasyFlix, as a separate process driven over IPC, is aggregation, so EasyFlix stays MIT (INFERRED, not legal advice). Still needed:
1. The GPLv2 text next to mpv.exe, for example `third_party/mpv/LICENSE-GPL2.txt`.
2. Keep mpv's copyright notices.
3. The exact source for that build: host the source archive (mpv at the commit, plus the builder repo at the same tag) or include a written offer of source valid for 3 years. A link to a page that gets deleted is not enough.
4. A "Third-party software" line in About or the README.

**Embedding and HDR** (VERIFIED, mpv `DOCS/man/options.rst`, master):
- `--wid`: "On win32, the ID is interpreted as `HWND` … mpv will create its own window and set the wid window as parent." In WPF that means an HwndHost, and WPF content can't draw on top of the video ("airspace", INFERRED).
- `--target-colorspace-hint`: "HDR passthrough … supported on Wayland, D3D11 and winvk contexts … Requires a supporting driver and `--vo=gpu-next`."
- `--d3d11-output-csp`: "Values other than 'srgb' and 'pq' have had issues in testing".
- HDR bugs when embedded: UNKNOWN. It needs a test on the owner's HDR screen.

**Recommendation:** ship the plain `mpv-x86_64-20270101-git-d24e7fb002.7z` from zhongfly. Before the yes: check the size and SHA-256 above on the laptop (`Get-FileHash`), keep a copy plus its source in EasyFlix's own GitHub release (builds vanish after 30 days), and add the GPLv2 text and the source offer. The first-party `git-release` build is the fallback if "official" matters more (assets not checked).

## B. Cloudflare (free)

- **Durable Objects on Workers Free** (VERIFIED, https://developers.cloudflare.com/durable-objects/platform/pricing/): "Durable Objects are available both on Workers Free and Workers Paid plans", with SQLite-backed objects only on Free. The free limits are 100,000 requests a day, 13,000 GB-s a day, 5 million rows read and 100,000 rows written a day, and 5 GB stored. They reset at 00:00 UTC, and going over makes operations fail. Workers Free itself: 100,000 requests a day, 10 ms CPU per call.
- **Realtime SFU/TURN** (VERIFIED, https://developers.cloudflare.com/realtime/sfu/pricing/): "The first 1,000 GB each month is free", shared by SFU and TURN, then $0.05 per GB. No cap is documented, so it likely keeps billing (INFERRED). Keep the app's own 800 GB stop.
- **Card needed to sign up, or for a Realtime app:** UNKNOWN. No docs page says.
- **Sign-up** (VERIFIED, https://developers.cloudflare.com/fundamentals/account/create-account/): email and password at https://dash.cloudflare.com/sign-up, then the verification email. The exact button names weren't readable.

## Still unknown
- Card at sign-up or for Realtime; any Realtime billing cap.
- HDR behaviour when embedded with `--wid`.
