# Paper Trail Protocol dialogue integration

Local changes on `codex/cold-state-campaign-redesign`; no commit or publication.

The supplied pack was already extracted under `Assets/Sound/Cold_State_Paper_Trail_Audio`. Both complete stereo cinematic mixes are used, with no added radio filters, hiss or transmission effects. The Commander retains the supplied processing; Ahmed retains his natural voice. The two imported mixes use preloaded PCM/decompress-on-load for predictable seeking (approximately 4.45 MiB decoded stereo).

The opening remains 30 seconds. Its 13.575-second mix starts at Timeline second 13, after the existing door entry. Ahmed's radio gesture and the close camera begin around his line at 16.875. The Commander's briefing starts at 19.81. The gameplay cutaway moves to 26.575, after the transmission tail. Existing grounded sneak and door motion are preserved.

The archive recovery grows from 10 to 11 seconds to contain the complete 10.715-second ending mix. This sequence still starts on file recovery in the archive. Reading restores control and the existing green route; success still requires the player to walk into extraction. The extraction instruction is an unvoiced gameplay briefing, rather than an invented recorded line.

The old placeholder subtitles did not match this pack. All six clean recordings and both assembled mixes were independently transcribed locally with faster-whisper base.en. `Evidence/paper-trail-audio/transcription.json` and `mix-transcription.json` record the results. `verified-dialogue.tsv` contains the installed subtitles and cue-sheet-relative speech positions. This is automated speech verification, not a claim of human listening approval. Cue timing is additionally checked against waveform correlation in `cue-alignment.json`.

`CinematicDialoguePlayback` is a reusable, opt-in director/AudioSource component with a mix and start offset. It follows the director clock, seeks after discontinuities, suspends on director/time-scale/listener/application pause, and stops on director stop or component disable. Sources are scene-owned; retries and scene unloads destroy old playback. No voice is attached to the gameplay player or progression system.

`CinematicDialogueDucking` applies a separate -12 dB music gain with a 150 ms attack and 650 ms release. The additive mixer groups are `Master/Sound Effects/Dialogue` and `Master/Music/Cinematic Music Duck`. Dialogue inherits the existing effects setting and global listener volume. Music keeps the existing `MusicVolume` parameter; ducking never rewrites saved preferences. The component reroutes music sources in this scene through the duck group, including newly created scene sources. Existing ambience/effects routing stays intact. Other missions do not opt into these components.

Validation commands use the existing Unity request runner:

- `production-audio-install`: bind sources, install verified cues and retime this mission only.
- `production-audio-validate`: check native scene, mix and Timeline bindings.
- `production-audio-playtest`: opening, pause/resume, stop/skip/reload and existing focused recovery/extraction regression.

Write one command to `Library/PaperTrailReconstruction.request` while Unity is in Edit Mode. Results are under `Docs/CampaignRedesign/Evidence/paper-trail-audio`. Do not rerun older reconstruction/fix commands to apply audio; those commands intentionally rebuild their earlier authored state.

To test manually, open `Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity` and press Play. Voices begin 13 seconds into the opening. Space or the existing Skip button releases the cinematic. Collect the routing index and classified file to hear the ending exchange, then follow the green route on foot. Check headset/device listening balance and subtitle readability before approving the mix.
