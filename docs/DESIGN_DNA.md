# EasyFlix Design DNA

This document captures the visual and interaction choices that made the accepted EasyFlix 1.1 build feel polished. It is intentionally reusable across future Marcelo projects.

The goal is **not** to copy EasyFlix screen-for-screen. Reuse the design language, motion discipline, hierarchy, and polish principles while adapting each product to its own job.

## 1. Core feeling

EasyFlix should feel:

- premium but restrained;
- dark, cinematic, and calm;
- fast and deliberate rather than flashy;
- technically capable without looking like a developer tool;
- local-first and trustworthy;
- visually coherent from Desktop icon -> startup -> shell -> focused content.

The product should never feel like a default WPF window with styling added afterward.

## 2. Palette

Canonical EasyFlix reference colors:

- app background: `#05060A`
- near-black tile / splash mark: `#080A10`
- dark surface: `#0B0E14` to `#111722`
- elevated surface: `#151A23`
- subtle borders: `#263143` / `#344154`
- primary violet: `#7B6CFF`
- supporting violet: `#5B55C8`
- cyan accent: `#35D3FF`
- primary text: `#F8FAFF`
- secondary text: `#C7D0DD`
- muted text: `#8E9AAD`

Use bright color sparingly. Most of the UI should remain near-black / charcoal so the accent colors carry meaning.

## 3. Icon and logo language

The accepted Desktop icon fixed a key lesson: subtle transparent artwork can look invisible on a dark Windows Desktop even when technical alpha checks pass.

Rules:

- use a strong opaque backing shape;
- guarantee a readable silhouette at 16-32 px;
- prefer one dominant mark over fine detail;
- combine near-black / deep violet with a bright white glyph;
- use cyan as a small accent, not the dominant fill;
- judge the icon visually on an actual Desktop, not only by pixel metrics;
- the app icon, splash mark, and in-product branding should clearly belong to the same family.

EasyFlix icon reference. The owner replaced the classic mark on 2027-01-02:

- the mark is an E of eleven lines whose arms end on a play. Construction and versions: `docs/design/logo/README.md`;
- the app icon is that mark as a play made of glass. The glass is dark and fully opaque, so Windows cannot make it disappear at small sizes. It is modern glass: dark, calm, colour only where light bends, no chrome;
- up to 24 px it is drawn again on whole pixels, not scaled down;
- the same glass play stands in the opening. The camera flies through its flat lines. Its light is one calm glow, without rays;
- its seven colours belong to the mark, to the opening, to the name and to the glass. In the rest of the app violet stays the only accent;
- the name EASYFLIX stands at the top left over Home: straight cuts in perspective, white with a cyan and a pink edge. The opening leaves its colours apart, then they come together in 900 ms, once. With animations off it simply stands there. The narrow sidebar shows the mark instead;
- an empty library shows a shelf of liquid glass with the light of the mark behind it: `docs/design/shelf/README.md`. It is a finished picture. The words say what goes there and offer what EasyFlix found, so a new owner needs one click;
- glass means "something goes here". It stands for a missing poster, on an empty page and under a folder that is about to be dropped, and it goes when the real thing arrives. It is never decoration, and it is always a finished picture: nothing of it is computed while EasyFlix runs;
- require clear human readability on the real Desktop after technical alpha/contrast checks pass.

Future products should keep the same **clarity + contrast strategy** while using a mark appropriate to that product.

## 4. Startup experience

A desktop app should paint something intentional immediately.

Accepted pattern:

1. window appears on a dark background immediately;
2. centered branded mark is visible before expensive initialization;
3. loading indication is subtle and honest;
4. the startup layer opens when the real shell is ready.

In EasyFlix the play made of glass stands alone, without the name. Its lines run in, and as soon as the library is ready the camera flies through them. They split into the colours of a prism, and the library is there between them the whole time. If the library takes longer, light runs down through its lines and the flight waits.

Rules:

- never show a blank white startup client;
- never fake progress percentages;
- do not delay startup just to display branding;
- let the first frame render before synchronous initialization can block the UI thread;
- the flight takes 0.56 s and begins no earlier than 0.4 s after the first picture. A click or a key ends it within 0.15 s;
- without Windows animations, with a contrast theme or without a graphics card: the still mark and a short fade of 200-260 ms.

## 5. Motion language

Motion should explain state changes, not decorate them.

Reference timings:

- chrome / sidebar / hero transitions: about **220 ms**
- focused-content transitions: about **260 ms**
- startup fade, when the opening stands still: about **240 ms**

Preferred properties:

- `Opacity`
- `TranslateTransform`
- small `ScaleTransform` changes when appropriate

Avoid:

- large continuous Width / Height animations;
- per-frame scroll-position polling;
- animations that force expensive full-layout work;
- bounce / elastic motion;
- long cinematic delays before content becomes usable.

Press feedback is 120 ms at a scale of 0.97. Menus take 120 to 180 ms.

When Windows animations are turned off, movement goes away and only short fades stay. Parallax, the wheel glide and the poster light are off as well.

Use ease-out motion for entering/stabilizing states. Keep navigation responsive while the animation runs.

### Scenes

EasyFlix 1.5 has a few moments with more light. They follow the same rules and have rules of their own:

- a scene belongs to something the user does: the opening, the room going dark before a film, the ticket after it, the shuffle of the picker, a new poster sliding over its name;
- it plays once and then rests; nothing loops, and only `Transform` and `Opacity` move;
- a light larger than about a third of the window stands still: drawing it again takes longer than one frame. The opening moves on a thread of its own, because the library loads behind it;
- it takes its colour from the poster on screen, never from a palette of its own. The opening has the colours of the mark, because no poster is there yet;
- a click or a key ends it at once, and it never delays what the user asked for by more than 0.9 s;
- with Windows animations off it is a still picture or does not appear; with a contrast theme the dark room does not appear;
- big titles are set in League Gothic, handwriting on tickets and photo prints in Nanum Pen Script. Everything else stays in the Windows font;
- paper (tickets, photo prints) is for things that belong to the user's evening, never for buttons or settings.

## 6. Layering and hierarchy

EasyFlix works because it uses clear depth rather than many visual effects.

Recommended hierarchy:

- near-black application canvas;
- slightly lighter functional surfaces;
- quiet 1 px borders;
- modest corner radii;
- stronger accent only for selected / primary actions;
- dim/translucent backdrop for focused content;
- constrained centered detail panels instead of full-screen takeovers when the user should retain context.

Focused overlays should feel attached to the current app, not like a second application opening on top.

## 7. Navigation behavior

One window, one sidebar, pages inside it. Only confirmations and Windows file pickers open on top.

- the sidebar stays in place; in a narrow window it becomes an icon rail with tooltips, at once and without a width animation;
- the selected item has a soft grey fill, white text and a tinted icon; the fill slides to the new item;
- a clicked poster grows into its title page, and Back returns it to its place;
- Back and `Esc` take one step: close the title, then leave the search it came from, then go Home;
- Back restores the scroll position and the focus;
- a click during a transition is never ignored;
- keyboard focus and hit testing must remain correct through transitions.

Animation must never make navigation ambiguous.

## 8. Content-first responsiveness

Up to 1.4 the sidebar and hero collapsed while scrolling. That moved controls away while people were reaching for them, so the chrome now stays small and still instead.

- artwork runs up to the window edge and under the title bar;
- the feature artwork moves slower than the page and fades as the user scrolls (parallax, position and opacity only);
- the mouse wheel glides over 180 ms, touchpads stay direct;
- posters keep one size; spare width goes into the gaps, so the right edge always lines up;
- a folder check never moves the scroll position, the focus or the feature;
- a problem is shown where it matters ("Drive E: not connected"), normal states are not repeated on every card.

This principle can carry into future data-heavy apps: **controls stay small and predictable, content gets the room**.

## 9. Desktop polish

A finished Windows app should feel installed, not copied out of a build folder.

Rules:

- one canonical Desktop launcher;
- installed executable lives in a stable app location;
- Desktop shortcut points to that installed executable;
- no duplicate `.exe` and `.lnk` entries;
- shortcut and executable use the same recognizable branding;
- product version should be exact and intentional;
- startup, icon, window chrome, and release artifact should agree on the product identity.

## 10. Performance discipline

Visual polish must not compromise responsiveness.

Rules:

- prefer compositor-friendly transforms and opacity;
- keep expensive catalog / filesystem work away from first paint when possible;
- show cached/local content first;
- defer reconciliation / maintenance work to idle/background paths;
- do not use network work as a normal startup dependency;
- validate on real 4K layouts when the target environment uses them.

## 11. Product personality

Good future Marcelo apps should share a family resemblance:

- dark, premium, technical;
- small violet/cyan highlights;
- high-contrast custom icon;
- branded first paint;
- clean typography;
- subtle borders;
- focused overlays / sheets;
- restrained 200-300 ms motion;
- no default-framework visual residue;
- little or no visual clutter.

But each product should still have its own symbol, information hierarchy, and personality.

Think **same studio, different product**.

## 12. Human acceptance rule

Automated UI metrics are necessary but not sufficient.

The EasyFlix icon passed earlier technical visibility checks and was still visually poor on the real Desktop.

For important visual elements always require a final human check for:

- small icon readability;
- dark/light wallpaper contrast;
- startup first frame;
- animation feel;
- spacing / hierarchy;
- obvious duplicate launchers;
- visual regressions that tests cannot measure.

## 13. Future-agent instruction

When designing or polishing another Marcelo project:

1. read this document as a **design-language reference**;
2. reuse the interaction principles and polish standards;
3. adapt the icon/symbol and layout to the new product;
4. preserve performance and accessibility;
5. do not copy EasyFlix-specific media UI into unrelated apps;
6. prefer a coherent cross-project studio identity over identical interfaces.

The target is a portfolio where different apps visibly belong to the same creator.
