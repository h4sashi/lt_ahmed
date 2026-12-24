NECK SCISSOR SFX - your ElevenLabs sounds, edited and mixed. 48 kHz, 24-bit, stereo

stems/     Every layer at full length, starting at frame 0. At 0 dB they add up
           to mix.wav exactly. (For Unity 3D sound, tick Force To Mono.)
oneshots/  Each sound trimmed to its attack. Start times are in cues.csv.
combined/  slam_full: head, neck and body in one hit, no voice, no echo.

Times follow the video, which includes slow motion. In Unity, fire each sound
from an Animation Event at the matching pose.
Mute 19_yard_echo if your engine adds its own reverb.
