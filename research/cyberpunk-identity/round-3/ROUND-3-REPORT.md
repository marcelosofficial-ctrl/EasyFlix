# Round 3: robot legs and the screen as the only light

Date: 2027-01-02. This round follows the owner's message at 00:53 UTC.

## The owner's words (verbatim)

> the crt monitor logo could have like cyberpunk robot legs maybe instead of a regular stand, and the logo could use those legs to be more animated and more fun, the legs can make the tv jump and can add some mobility to the logo, they need skeletal framing and they need to be cyberpunk themed and they need to react to our currently existing animation adequately to make the logo seem alive. bouncing and nodding around is cute too. pixar lamp vibes from the pixar movie intros is cute. lets maintain our idea that we have decided on tho. make sure the tv flickers to be turned on, and that the light from the tv makes the entire screen and surroundings glow with volumetric lighting, the glow only is emited when the tv is on, so when its flickering, the glow should disapear while the tv is off, it should act like a real display in that sence, where the light being emited is coming from the display itself.

## What changed

- **Legs** (`logo/final-crt-legs/`). Two skeletal cyberpunk legs replace the stand.
  - Each leg:
    - a steel thigh with a hydraulic piston;
    - a graphite shin with a steel rod;
    - graphite joint discs with cyan core lights;
    - chamfered feet with a magenta toe strip.
  - The knees bow outward, which reads as a small mech.
  - One two-bone IK rig drives every pose, and the bones keep their length (checked in code). `rig.json` gives the Claude Code build the same numbers.
  - Six poses are in `pose-sheet.png`: rest, stand, nod, anticipate, jump and land.
  - Idea kept: the CRT "Broadcast" monitor, the prism play, the spectrum and the Netflix-style zoom are all unchanged.
- **The screen is the only light** (`storyboard-v3/`). While the glass is lit, it lights the whole room:
  - a tight bloom, a wide volumetric haze and soft light shafts;
  - a light pool on the floor under the feet;
  - a rim of the same light on the housing and legs.
  When a flicker turns the glass off, the glass glow, room light, shafts, floor pool and joint lights all go out together, like a real display. One number (screen brightness) drives both the glass and the room light, so they can never drift apart.
- **Light textures** (`logo/final-crt-legs/light/`): `bloom.png`, `shafts.png` and `floor-pool.png`, grey-scale white on transparent. WPF tints them with a coloured `Rectangle` plus `OpacityMask` and scales them. This avoids a full-window blur effect.

## How the legs react to the intro (Pixar-lamp acting, INFERRED)

| Beat | Legs |
|---|---|
| Off | Sitting low (crouch 0.55), lights dark |
| Flicker on and off | A small twitch on each ON step; lights follow the screen |
| Screen catches | Stands up with one spring overshoot (bounce ≈ 0.2) |
| Light draws in | A curious nod, tilting −6° and back |
| Charged | A deep crouch and squash (anticipation) |
| Breakout | Hops (lift 10) as the play fires, then the camera leaves with the play |
| Close: land | Lands with a squash and settles into the rest pose |
| Close: goodbye | A small nod (+4°), then the CRT switch-off; the lights go out last |

Cute comes from one clear action per beat, anticipation before the jump, and overshoot only on the stand-up and the landing. There is no face and no eyes; the monitor's body language does the work.

## Still open

- The real build and recording by the EasyFlix Claude Code chat (NOT RUN).
- Leg readability at 32–48 px on a real desktop (NOT RUN). At 16–24 px the icon uses the leg-free drawing.
- The trademark search (UNKNOWN).
