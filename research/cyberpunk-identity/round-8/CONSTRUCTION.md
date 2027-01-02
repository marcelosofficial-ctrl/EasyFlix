# The EasyFlix logo: construction (round 8)

Every part of version A is now drawn from one construction. `tools/make_r8.py` builds it and checks its own identities. The numbers are in `../logo/r8/construction.json`, and the overlay is `../logo/r8/construction.png`.

![construction](../logo/r8/construction.png)

## How the rules were used, and where they were not

- **The golden ratio is a tool here, not a claim of beauty.** The research is clear that there is no good evidence people prefer 1.618 over nearby ratios. One consumer study found preferences spread between about 1.41 and 1.73 ([Fast Company](https://www.fastcompany.com/3044877/the-golden-ratio-in-design)). So phi is used as one **consistent sizing chain**, so that every size relates to every other. That consistency is what makes a mark feel deliberate.
- **Repeated shapes.** The Twitter bird was drawn over 15 circles so that every curve matched: "With a logo, something that small, you want repetitive shapes and forms" ([Fast Company](https://www.fastcompany.com/90310504/4-things-you-didnt-know-about-twitters-logo)). Here the repeated forms are one corner rule, one stroke unit and one angle family.
- **Optical centre of the play.** A play triangle centred by its box looks off, because the eye centres it by its circumcircle ([Tab Design](https://medium.com/tab-design/alignment-of-a-play-icon-6ac66b907290)). The play here is equilateral, so its centroid and circumcentre are the same point. That point sits exactly on the glass centre (checked in code).
- **Overshoot.** Round letters must go slightly past the flat ones, typically 1 to 3% of the cap height for an O ([Wikipedia](https://en.wikipedia.org/wiki/Overshoot_(typography))). Tanker already does this: its S goes 10 units above and below the 750-unit cap height, 1.33% (VERIFIED from the font). So it is kept, not added.
- **Symmetry.** The body, the glass, the play's placement and the legs are bilaterally symmetric, for stability. The antenna is the one deliberate asymmetric accent, like the dot on an i, so the mark doesn't feel static.
- **Negative space.** The seven bars leave six gaps of bar/phi^2, so the play reads as light lines, not as a solid triangle. In the animation, those same lines become windows onto the app.

## The chain (100-unit mark box)

| Part | Value | Rule |
|---|---|---|
| Glass height HG | 26.00 | the one starting number |
| Glass width | 42.07 | HG x phi: a golden rectangle |
| Bezel B | 6.14 | HG / phi^3 |
| Chin | 9.93 | B x phi |
| Housing | 54.34 x 42.07 | height = glass width exactly (HG + B phi^2 = HG phi); aspect 1.29 |
| Corner radii | 2.34 / 3.79 | glass B/phi^2, housing x phi |
| Unit stroke U | 1.449 | B / phi^3; line weights U x phi^k |
| Play height | 16.07 | HG / phi; equilateral, 60 degree angles |
| Play depth | 13.92 | height x sqrt(3)/2 |
| Bars | 7 x 1.66, gap 0.63 | gap = bar / phi^2 |
| Leg drop | 16.07 | housing / phi^2 |
| Leg splay | 17.9 deg | tops at W/2 x phi/2, feet under the housing edges |
| Antenna | 33.59 at 42.5 deg | W / phi; 180 - golden angle 137.5; segments phi^2 : phi : 1 |
| Red light radius | 1.45 | U |
| Title on the floor | 87.9 x 54.3 | W x phi by that / phi |

Checked in code (VERIFIED):
- housing height = glass width;
- glass ratio = phi;
- housing radius / glass radius = phi;
- the play's centroid = the glass centre;
- the play's three sides are equal.

## Wordmark spacing (optical)

- **Rule:** each letter pair is set so the mean light between the two letters equals the light of Tanker's own I–I pair (43 + 43 units). Light is measured across the cap height, capped at one stem, so open shapes don't count as endless space. No pair may come closer than that light / phi anywhere.
- **Result against the font's default spacing, in font units per pair:** EA +8.2 · AS +7.1 · SY +13.2 · YF -4.9 · FL +6.2 · LI +8.1 · IX -8.6. The minimum-gap rule decided most pairs, because Tanker's diagonals (A, Y, X) would otherwise touch their neighbours.
- **Shipping:** the letters are shipped as outlines and images only (`wordmark-tanker.svg` is rebuilt from these positions). The font file is never committed.

## What Claude Code should keep

Keep the chain itself (HG, then everything times powers of phi), the equilateral play on the centroid, and the optical spacing rule. Refine curves, shading and detail freely on top of it.
