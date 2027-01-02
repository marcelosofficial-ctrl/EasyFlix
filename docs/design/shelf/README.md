# Liquid glass: the shelf and the cards

2027-01-02. What a new owner sees before any movie is in EasyFlix, and what stands wherever a picture is still missing.

![The first page](../../screenshots/first-start.jpg)

The owner chose the empty shelf out of three ideas and then asked for two things: the light of the first sketch back, and cards of liquid glass that the light really passes through.

- **The light** is the one of the mark. Its middle line shines inside the glass play and leaves it as beams. [`light.html`](light.html) follows 1.5 million rays through the triangle, and each colour bends by a different amount.
- **The cards** stand in front of it. Each has a thin pane with a thick round rim that flows into it. [`shelf.html`](shelf.html) follows every ray from the eye through the glass: Snell's law for the bend, Fresnel for the part that is thrown back, and a longer way through the glass takes a little light away. The pane is slightly rough, so the light in it is soft. The rim is smooth, so it cuts a beam and takes its colours apart.
- **One choice is not nature:** the colours part almost twenty times as far as in window glass. Real glass would show almost no rainbow at this size.
- **In the app it is one picture** (`Assets/Shelf.jpg`, 0.5 MB). It is in memory only while a page shows it, and nothing of it is computed while EasyFlix runs. After the opening it gets brighter once, in 0.9 s.
- The left side is dark on purpose: the words stand there.

## One rule: glass means "something goes here"

Glass is not decoration. It stands only where something is missing, and it goes away when that arrives. So it stays special, and it tells people something.

| Where | What stands there |
|---|---|
| First page, no movies yet | the shelf |
| Favorites, History, or a section with nothing in it | the shelf, with the words on the dark side |
| A title without a poster, on every page, in Pick for me and in its details | one glass card with the name. When a poster is found it slides over the glass |
| A folder is held over the window | one glass card with an arrow. A file EasyFlix cannot use gets words and no card |

Not there: a search or a filter without a result. Nothing is missing then, so the page stays quiet.

There are four upright cards and one wide one (`Assets/Glass0.jpg` to `Glass3.jpg`, `GlassWide.jpg`, 0.4 MB together). The letters of the title choose the card, so a title always keeps the same one. The name stands in the lower part, which is dark on purpose: white text there has a contrast of at least 7.9 : 1, and at least 4.9 : 1 where a long name reaches higher.

## Draw it again

Chrome opens `shelf.html` from a folder only with `--allow-file-access-from-files`.

1. `light.html?w=2400&h=1344&n=1.36&dn=.34&lobe=.01&spots=2&wide=.3&fall=.35&beam=3&bars=5&rays=1500000&gain=.035`, saved as `light.png` next to it.
2. `shelf.html?pass=420`, saved as a picture of 1830 x 1245.
3. `ffmpeg -i shelf.png -pix_fmt yuvj444p -q:v 3 Shelf.jpg`

One card comes from the same page and the same `light.png`. It is seen from the front, and `lx`, `ly` and `lz` say where the light stands behind it and how wide it is. `low` is how dark the lower part gets.

`shelf.html?cw=190&ch=285&k=2.2105&round=10.2&pass=320&low=.16` and

| Picture | Light |
|---|---|
| `Glass0` | `lx=560&ly=640&lz=1.4` |
| `Glass1` | `lx=760&ly=600&lz=1.3` |
| `Glass2` | `lx=60&ly=450&lz=1.3` |
| `Glass3` | `lx=130&ly=750&lz=1.2` |
| `GlassWide` | `lx=560&ly=600&lz=1.5`, with `cw=285&ch=160.7` |

## What the first page does

- EasyFlix looks for movies by itself: in Videos, in Downloads and on the drives. It reads names and sizes only, opens no file, and nothing of it leaves the PC. It stops after 8 seconds.
- It offers up to three places, the fullest first. One click adds a place. Nothing is added without that click.
- Under them stands a field to drag and drop a folder on. Dropping works everywhere on the window, on every page. If EasyFlix finds nothing, that field is the whole page.
- The parts of the sidebar that need movies are dimmed until there are some.
- With a contrast theme no glass is shown, and the cards are plain.
