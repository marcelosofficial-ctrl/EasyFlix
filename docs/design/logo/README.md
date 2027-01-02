# The mark of EasyFlix

2027-01-02. The owner picked **A, the E that plays**, out of four options. The app icon is the same mark made of liquid glass, and that glass play also stands in the opening.

## The icon: a play made of glass

![The icon](glass-play.png)

The owner chose between the original, the play sign made of liquid glass, and the play sign inside a pebble of liquid glass, and picked **2, the play made of glass**. It should look modern, not like the year 2000, so a version in molten metal was dropped.

![The original, a play made of glass and a play in a glass pebble, each from 96 to 16 px](three-to-choose.png)

| | The mark stays as it is | Says E | At 16 px | A shape of its own |
|---|---|---|---|---|
| **1. The original** (where a mark has one colour) | Yes | Yes | Sharpest | No, a square tile |
| **2. Play made of glass** (the icon and the opening) | The lines fill a play button | Softer | Clear as a play | The play button |
| **3. Play in a glass pebble** | Yes, seen through a lens | Yes | Clear, with three arms | The pebble |

The flat mark stays in use wherever a mark has one colour. In the opening the camera flies through its lines.

- At 16, 20 and 24 px the icon is drawn by hand on whole pixels (`glass-play-16.svg` and so on), with both short lines so it stays an E. From 32 px it is the render. At 16 px glass that is only shrunk turns to mush, see the last row of the picture.
- [`glass.html`](glass.html) draws both in a browser, as ray traced glass. Light bends by a different amount for each colour, so the coloured edges are refraction and not a filter.
- The pebble is a rounded form with its weight slightly to the lower right, so it looks found and not stamped. Its lens makes the mark larger and bends the corners that come close to the edge.
- The glass play is an equilateral triangle with proportions from the golden ratio (phi): corners 1/phi^4 of the height, line to gap phi to 1, short lines 1/phi^3 of the width.

## The name

![EASYFLIX in straight cuts, lying on the floor](name.png)

The name is not part of the opening. It stands at the top left over Home, in straight cuts and in perspective, like the name the TV of option B once threw on the floor. In the narrow sidebar the mark stands there instead. Cyan and pink edges lie apart while the opening runs and then meet, once. The letters are outlines, drawn by [`name.html`](name.html), so they stay sharp at every size and no font is used.

A big glowing name on the first page was built and turned down.

## The four options

![Four options](options.png)

The red light was the tip of the antenna of B. It left the icon together with the TV.

Every mark is made of lines, because the opening flies into them.

| | Works at 16 px | Without colour | Says EasyFlix | Made of lines |
|---|---|---|---|---|
| **A. The E that plays** | Yes, sharp | Yes | Yes, it is an E | Yes, 11 |
| **B. The set** | Busy, but a TV | Yes | Through the E in the picture | Yes, all of it |
| **C. The portal** | Yes, as a plain play in a frame | Yes | No, it could be any player | Yes, but rings |
| **D. The signal** | No, it blurs | Yes | No | Yes |

A is the only one that is sharp at 16 px and also says the name. B was to be the TV in the opening. The owner saw it move and dropped it: the play sign looks better alone, without the TV and without the name.

Turned down before this page: a play made of thin lines that swell. It looked good large and turned to mush below 32 px.

**Similar marks.** Two web searches found no EasyFlix among registered names. ECOFLIX and QUICKFLIX exist, and logo makers sell an E in a play button as a template. That is not a legal search, and no picture search was done.

Not done: the icon on a real taskbar.

## Construction of A

![A in use, with its construction](a-in-use.png)

- Height H holds 11 lines. A line takes 0.72 of a step, a gap 0.28.
- Three lines make an arm, one short line lies between two arms: 3, 1, 3, 1, 3.
- The short lines are 1/4 H wide. The tip of the play is another 4/5 H further.
- At 16, 20, 24, 32 and 40 px the mark is drawn again, with lines of 2 px and gaps of 1 px. It is not scaled down.

**The name.** Tanker stays. Array (dots, like an old display) is under the ITF Free Font License too, so it may be used, but dots next to lines are two ideas at once. Only outlines and pictures are kept here, no font files.

## The opening

1. **The lines run in, 0 to 0.4 s**, one after the other, and become the play made of glass. Meanwhile the app loads.
2. **It waits only if it has to.** Is the library not ready, light runs down through the lines. The glass shines where it passes, and a calm glow in the colour of that line lies on the black around it.
3. **The dive, 0.56 s.** The glass grows and clears, and behind it its eleven lines are made of 66 threads at different depths. The camera flies through them, and close by each one splits into six colours like light in a prism. The library is there between them the whole time.

EasyFlix draws it live on a thread of its own. The numbers are in `OpeningScript.cs` and `Mark.cs` and have tests, the drawing is in `OpeningPicture.cs`. Any key or click skips it. Nothing flashes.

The glass is two pictures, `Play.png` and `PlayLit.png`, drawn by [`glass.html`](glass.html) with `?look=glass` and `&lit=1`.

Rays that shoot out of the play sign were built and turned down: messy, and too slow on the owner's PC.

## Drawn live or a finished video?

Reasoned, not measured.

| | Drawn live by EasyFlix | Video from Blender |
|---|---|---|
| Look | Sharp at every size. Light and glass are simpler | Real light and glass. Fixed size |
| The library behind the lines | Yes, it is the real one | Hard: the video player in WPF has no transparency |
| Download | Almost nothing | Grows by the size of the video |
| Start | No file to open | A video has to open first |
| A slow start | The lines wait until the library is there | A video has a fixed length |
| A change later | Change a number | Render it again |

**Recommended: drawn live.** The library has to be visible inside the lines, and that settles it. Blender is not needed.
