COLD STATE | PAPER TRAIL PROTOCOL
Audio production pack

Cinematics: two complete stereo mixes, ready to assign to Unity AudioSources or Timeline.
Dialogue/Clean: six mono cleaned, level-matched voice lines for dynamic playback.
Dialogue/Radio: three mono Commander voice lines with radio EQ/compression, no SFX baked in.
Dialogue/Radio_Baked: Commander transmissions including opening click, hiss and closing squelch.
SFX: shortened radio opening/closing and a crossfaded mono loopable hiss.
Stems: aligned stereo dialogue and radio SFX; sum at unity gain to reproduce each cinematic mix.
Documentation/Cue_Sheet.csv: cue start/end times in seconds for subtitle alignment, based on numbered source filenames.
Documentation/Audio_QA.json: measured levels and durations for all WAV exports.

OPENING: Commander 1 -> Ahmed 1 -> Commander 2.
ENDING: Ahmed 2 -> Commander 3 -> Ahmed 3.
Ordering is inferred from filenames, durations, and prior dialogue plan; actual spoken words have not been independently transcribed.
All six original recordings were used. No voice synthesis, rewording or music added.
The archive contained no ambience or music, so these are dialogue + radio-only mixes for layering over in-game ambience.

Unity quick start:
- Cinematic: use the complete stereo WAV; Spatial Blend 0 (2D). Do not add a second radio filter or static.
- Dynamic radio: choose the Clean clips + radio mixer and SFX, OR Radio_Baked clips alone on a clean 2D bus.
- Ahmed: use the Clean clips, with environmental spatial/reverb effects only as needed.
- If using already-filtered Radio clips, don't repeat filtering in Unity. Trigger SFX around them if desired.
- Voice files are lossless PCM 24-bit 48 kHz exports from the supplied MP3 sources (not original lossless recordings).
- Use Decompress on Load for short clips if suitable for mobile memory; set Force To Mono on dialogue only if required.
- Full mixes and aligned stems are stereo dual mono for stable centered listening. Final game music and ambience should be mixed separately.
- The radio loop is crossfaded at its boundary; listen in target hardware before shipping.
