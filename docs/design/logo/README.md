# The mark of EasyFlix

2027-01-02. The owner picked **A, the E that plays**, out of four options. It is the app icon and the opening on this branch.

## Open: flat, glass or metal

The owner asked for a version with the light of a prism, in liquid glass or molten metal, and will choose between old and new.

![Flat lines, liquid glass and molten metal, each from 96 to 16 px](old-or-new.png)

| | Keeps the eleven lines | Says E | At 16 px |
|---|---|---|---|
| **Flat lines** (in the app now) | Yes | Yes | Sharp |
| **Liquid glass** | Yes, inside the glass | Yes, softer | A play button. The lines blur |
| **Molten metal** | No | Yes, strongest | An E, small but clear |

**Recommended: liquid glass.** It is the same mark with depth, and the opening flies through its lines anyway. Up to 24 px the flat lines stay, because glass is too fine for them.

Both are ray traced by [`glass-and-metal.html`](glass-and-metal.html), which opens in a browser. Light bends by a different amount for each colour, so the coloured edges are real refraction and not a filter.

Their proportions come from the golden ratio, 1.618 or phi:

- The play is an equilateral triangle. Its corners have a radius of 1/phi^4 of the height.
- A line to a gap is phi to 1.
- The two short lines, and the two cuts in the metal, begin at 1/phi^3 of the width.
- The two cuts are 1/phi^2 of the height apart.
- The middle of the play's weight is on the middle of the tile, not the middle of its outline. That is why it looks centred.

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

1. **The lines run in, 0 to 0.4 s.** One after the other, with a small rainbow at each tip. Meanwhile the app loads.
2. **It waits only if it has to.** Is the library not ready, a soft shine runs over the mark.
3. **The dive, 0.56 s.** The eleven lines are made of 66 threads at different depths. The camera flies through them, and close by each one splits into six colours like light in a prism. The library is there between them the whole time.

EasyFlix draws it live on a thread of its own. The numbers are in `OpeningScript.cs` and `Mark.cs` and have tests, the drawing is in `OpeningPicture.cs`. Any key or click skips it. Nothing flashes.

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
