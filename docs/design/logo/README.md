# A new mark for EasyFlix: four options

2027-01-02. The app icon and the opening are unchanged until the owner has picked one.

![Four options](options.png)

Every mark is made of lines, because the opening flies into them. The red light is the tip of the antenna and never goes out.

| | Works at 16 px | Without colour | Says EasyFlix | Made of lines |
|---|---|---|---|---|
| **A. The E that plays** | Yes, sharp | Yes | Yes, it is an E | Yes, 11 |
| **B. The set** | Busy, but a TV | Yes | Through the E in the picture | Yes, all of it |
| **C. The portal** | Yes, as a plain play in a frame | Yes | No, it could be any player | Yes, but rings |
| **D. The signal** | No, it blurs | Yes | No | Yes |

**Recommended: A as the mark, with B as the TV in the opening.** A is the only one that is sharp at 16 px and also says the name. B carries the same E in its picture, so the two belong together: the E is what the set shows, and its lines are what the camera flies into.

Turned down before this page: a play made of thin lines that swell. It looked good large and turned to mush below 32 px.

Not done: a search for similar marks that are already in use, and the icon on a real taskbar. Both come before an icon changes.

## Construction of A

![A in use, with its construction](a-in-use.png)

- Height H holds 11 lines. A line takes 0.72 of a step, a gap 0.28.
- Three lines make an arm, one short line lies between two arms: 3, 1, 3, 1, 3.
- The short lines are 1/4 H wide. The tip of the play is another 4/5 H further.
- At 16, 24 and 32 px the mark is drawn again, with lines of 2 px and gaps of 1 px. It is not scaled down.

**The name.** Tanker stays. Array (dots, like an old display) is under the ITF Free Font License too, so it may be used, but dots next to lines are two ideas at once. Only outlines and pictures are kept here, no font files.

## The opening in five lines

1. **Dark, 0 to 0.3 s.** Only the red light is on. The glass of the set flickers twice.
2. **It catches, to 0.5 s.** TV static settles into the E that plays, and EASYFLIX falls onto the floor as a soft glow.
3. **It breaks out, to 0.7 s.** The play bursts through the glass with shards, the set kicks back, the antenna whips, the title tears once.
4. **The dive, to about 1.25 s.** The 11 lines split into threads at different depths and rush past. The library is already there, inside and behind them, until the last line has passed.
5. **Underneath.** EasyFlix draws it live on the thread the present opening already has. Loading comes first, any key or click skips it, without animations there is a still picture, and sound is off until someone turns it on.

Two flickers and the catch are three flashes, which is the limit for one second. The times are a plan, not a measurement. The dive gets built and measured first, because it is the hard part.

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
