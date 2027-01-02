# The first page: a shelf of liquid glass

2027-01-02. What a new owner sees before any movie is in EasyFlix.

![The first page](../../screenshots/first-start.jpg)

The owner chose the empty shelf out of three ideas and then asked for two things: the light of the first sketch back, and cards of liquid glass that the light really passes through.

- **The light** is the one of the mark. Its middle line shines inside the glass play and leaves it as beams. [`light.html`](light.html) follows 1.5 million rays through the triangle, and each colour bends by a different amount.
- **The cards** stand in front of it. Each has a thin pane with a thick round rim that flows into it. [`shelf.html`](shelf.html) follows every ray from the eye through the glass: Snell's law for the bend, Fresnel for the part that is thrown back, and a longer way through the glass takes a little light away. The pane is slightly rough, so the light in it is soft. The rim is smooth, so it cuts a beam and takes its colours apart.
- **One choice is not nature:** the colours part almost twenty times as far as in window glass. Real glass would show almost no rainbow at this size.
- **In the app it is one picture** (`Assets/Shelf.jpg`, 0.5 MB). It is read only while the library is empty, and nothing of it is computed while EasyFlix runs. After the opening it gets brighter once, in 0.9 s.
- The left side is dark on purpose: the words stand there.

## Draw it again

Chrome opens `shelf.html` from a folder only with `--allow-file-access-from-files`.

1. `light.html?w=2400&h=1344&n=1.36&dn=.34&lobe=.01&spots=2&wide=.3&fall=.35&beam=3&bars=5&rays=1500000&gain=.035`, saved as `light.png` next to it.
2. `shelf.html?pass=420`, saved as a picture of 1830 x 1245.
3. `ffmpeg -i shelf.png -pix_fmt yuvj444p -q:v 3 Shelf.jpg`

## What the page does

- EasyFlix looks for movies by itself: in Videos, in Downloads and on the drives. It reads names and sizes only, opens no file, and nothing of it leaves the PC. It stops after 8 seconds.
- It offers up to three places, the fullest first. One click adds a place. Nothing is added without that click.
- If it finds nothing, the page asks for a folder.
- The parts of the sidebar that need movies are dimmed until there are some.
- With a contrast theme the picture is not shown.
