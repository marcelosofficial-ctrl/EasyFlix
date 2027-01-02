# Round 7: version A, a playable concept, and sound

Date: 2027-01-02. Tags: VERIFIED / INFERRED / UNKNOWN / NOT RUN.

## The owner's words (2027-01-02 02:17 UTC, the parts about EasyFlix)

> "A: short splayed legs" looks better. put a red light on top of the antenna that makes a red glow too plz. also, i do not like the lines added in the projection. the projection gloom should be more spread out, and make sure that the gloom an all light aspects are turned off completly while the tv is off and while the tv flickers. the red glow of the antenna can remain on throughout the animation, even when its off.
> we could also consider having it play a sound when it animates this. i think its better to have a version with sound and without sound and us to be able to choose. crt tv's make a specific sound when they boot up from a cold start, i want it to have that, and the sound of a light flickering when the tv flickers, than, when it blows up, i want it to have a glassbreak sound and a electric explosion sound, than a playstation 2 boot sound "https://www.youtube.com/watch?v=dcCwDVX_ZtY" if its copy right free (or a free variaton if its not cr free) while the lines get passed by the screen from the play button, the needs to be like a wind effect while we dive into the light lines.
> i do not want to make this longer than it needs to be tho, we need to study hw long easyflix takes to boot in a normal computer and normal averege opertation time and we need to make it that long, and we should always strive to make the boot time quick and the animation quick too. we can make a version from here, and have the kind of script for what we made, and claude code can than later use the script and the animation we made as a point of reference to make another one. than i will be able to compare both animations and choose a final one. be thorough

## How long EasyFlix takes to start (VERIFIED, from the repo's own measurements)

From `docs/CHECKS_2027-01-01.md` on `build/movie-night-2027-01-01`, a library of 2,000 films, 60 shows and 5,000 dummy files:

| Start | Until titles can be used | Note |
|---|---|---|
| First start after install (cold) | 3.07 s | one run |
| Warm start, round 1 | 0.99 s and 1.01 s | same session |
| Warm start, movie-night build | 1.16 to 1.21 s | laptop on battery, other programs busy |
| Older polish branch | 2.24 s and 2.76 s | before the later speed work |
| Target in the polish plan | 2.5 s | the budget, not a measurement |

What is left at start: opening the database takes 219 ms the first time, and the titles take 54 ms (16 ms the second time). The folder check runs behind the finished window.

**Decision:** the opening is fitted to the warm start. The reveal lands at about **1.2 s**, input works at **1.3 s**, and it ends at 1.4 s, down from 1.7 s in round 5. On a cold first start (about 3 s), it holds calmly in the colour storm until the app is ready. **The opening never delays the app**: if the app is ready first, nothing waits, and on a normal warm start the two finish together. NOT RUN: measured on a normal desktop on mains power.

## What changed

| Item | Round 6 | Round 7 |
|---|---|---|
| Version | A and B | **A** (short splayed legs), the owner's pick |
| Antenna | Cyan tip | A **red light** (`#FF3B5C`) with a red glow, **always on**, even with the TV off |
| Beam | Faceted, with drawn edge lines | **No lines.** A soft, wide glow from the whole glass to the title |
| Light while off or flickering | The room lit during the flicker | **Nothing lights up** while the TV is off or flickering; only the glass flickers. The room, beam, title and stand lights come on when it catches |
| Length | 1.7 s | **1.4 s** (usable at 1.3 s), fitted to the measured warm start |
| Sound | None | **Optional**, as a setting: CRT cold start, bulb buzz, glass break, electric burst, an original swell, and a wind rush for the dive |
| Deliverable | Stills | A **playable concept** (`prototype/index.html`) with and without sound, and its script (`round-7/CUE-SHEET.md`, `prototype/cue-sheet.json`) |

## The PlayStation 2 sound

It is Sony's and copyrighted, so it is not used, and the swell here is not a close copy. It is an original, slowly blooming chord with a shimmer on top, in the same spirit. All seven sounds are synthesised from scratch by `tools/make_r7.py`, so there is nothing to license. They are rough placeholders.

## Who does what next

Claude Code uses this concept and its script as a reference and makes **its own version**. The owner then compares both and picks one.

## Checks

- `tools/make_r7.py` checks that every layer and sound the script names exists (VERIFIED, runs).
- The page's timing code runs through every frame without errors in Node (VERIFIED). Playing it in a real browser, with sound: NOT RUN here.
