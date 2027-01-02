# Deep-dive pass A report (2027-01-02)

## Owner's words (round 8 feedback)
"this is better. remove the broken glass sound. the tv itself is plain and boring without the lights and the effects, we need to find a way to make it better, more interesting, more unique. please conduct deep research on the topic and fix this. also, the zoom into the play button is wrong. the whole screen needs to be engolfed by the lights from the camera being dropped into the play button, not "dropped" but the play button will zoom past the camera." Plus the research brief (Netflix ident, zoom, ribbons, logo redirection A to F, WPF), to be done pass by pass.

## Done in this pass
| Item | Result | Tag |
|---|---|---|
| Glass-break sound | removed from the prototype, the cue sheet, the handoff and the build message | VERIFIED (grep) |
| Zoom | the play now accelerates toward the viewer and passes the camera (exponential scale, about 40x by 900 ms); radial spectrum light lines start at the play and rush past the frame edges, engulfing the screen by 900 ms; the app appears as they part | prototype updated; dark-frames test passes (1,361 frames) VERIFIED; look in a browser NOT RUN |
| Gap analysis and pass plan | `00-GAP-ANALYSIS.md` | done |
| Netflix ident facts | `NETFLIX_IDENT_DEEP_DIVE.md`: credits, order of work (theatrical first, Venice/*Roma*), the two versions, meaning of the colours, Hans Zimmer score | VERIFIED with sources; software and durations UNKNOWN |
| How the zoom works | `NETFLIX_ANIMATION_TECHNICAL_BREAKDOWN.md`: strands inside the stroke, tint-off, depth parallax, one stroke entered, lines pass the camera | INFERRED (clearly marked) |
| Recreations | `RECREATIONS_AND_SOURCE_CODE.md`: Bonfati CSS pen inspected (MIT), Android splash (clip wipes, no video at cold start), Blender tutorial outline | VERIFIED where read |

## Not done / blocked
- Reddit r/blender thread: blocked for this browser. NOT READ.
- mrchaarlie/Netflix-Logo: the fetch service's GitHub limit stopped both tries. NOT READ; retry in pass C.
- Watching the ident frame by frame: NOT RUN (no video access here); the shot list comes from the Audiovisual Identity Database.

## The finding that drives pass B
The colours come from inside the logo because the logo's strokes are made of the lines. EasyFlix's mark must be built the same way from its own world: a CRT screen is made of coloured lines (scanlines, phosphor stripes), and the play button already has 7 spectrum bars. Pass B tests logo directions A to F on that rule, with real renders and icon tests, and answers "the TV is plain without its lights".

## Next: pass B (waits for the owner's "continue")
Logo redirection A to F, real concept renders (icon, wordmark, dark and light, 16 to 256 px tests, dimensional view, animation breakdown), moodboard.
