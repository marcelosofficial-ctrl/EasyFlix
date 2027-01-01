# Catalog metadata and artwork enrichment

EasyFlix keeps filesystem discovery and the private SQLite catalog authoritative. Provider
metadata is supplemental and best-effort.

Runtime behavior:

- movies use TMDB only when the existing ReelShelf-compatible TMDB secret or `TMDB_API_KEY`
  environment variable is available;
- TV uses TVmaze, then TMDB, then AniList; anime uses AniList, then TVmaze, then TMDB. Without a TMDB key that step is left out;
- a show that two names lead to ("Shingeki no Kyojin", "Attack on Titan") becomes one card, with the favorite, places and pictures of both;
- it runs by itself after a folder check and can be switched off in Settings; only the title and the year are sent;
- only a sure match is taken: the same name, and for a film a year that fits. Everything else is kept as a question
  ("Which one is it?") with up to three choices and is never applied by itself;
- a title without a match rests for 30 days; "Look again" in Settings asks at once;
- after a few failures in a row (no internet) the run stops and the next start tries again;
- phone and camera videos are never looked up, their picture comes out of the video;
- existing non-empty title descriptions, years, and artwork paths are preserved, unless the user chooses another title;
- provider identity and confidence are stored in `ProviderMatch`;
- poster provenance is stored in `ArtworkAsset`;
- poster files are saved under `%LOCALAPPDATA%\EasyFlix\artwork` and always shown from there. The internet is only asked for titles that have none;
- a saved picture that has gone from that folder is loaded again by itself, also for a title the user chose;
- artwork downloads are capped at 10 MB and saved again as JPEG or PNG;
- provider, network, and image-decoding failures never block local browsing;
- validation does not launch EasyFlix or call provider networks.

Enrichment is intentionally bounded during browsing so EasyFlix does not hammer provider APIs or
consume unnecessary CPU, network, or disk resources.
