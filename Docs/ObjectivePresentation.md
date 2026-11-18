The redesigned `ObjectiveContainer` uses `ObjectivePresentation` in all 28 scenes
with uppercase filenames in `Assets/Scenes`, using `KEYBOARD KAMIKAZE 1` as the
reference. Each scene's mission stages reference its own shared presenter.
The existing panel, green rail, heading, reticle, fonts, and screen position form
the presentation.

An assignment slides in over 0.45 seconds following a 0.2-second delay. The rail
reveals vertically, the reticle settles into alignment, and the heading fades in.
The body then reveals at 48 characters per second using TMP character visibility,
so wrapping and rich text remain stable. Legacy `Objective(1/2):` prefixes become
`OBJECTIVE 01 / 02` in the heading.

`MissionObjective.timer` controls how long the complete briefing stays visible
(11 seconds for both mission stages in this scene). Afterward, the entire panel
fades out over 1.2 seconds and stays hidden until the next assignment or an explicit
briefing replay. Reopening the HUD does not resurface a dismissed briefing.
Completion shows `OBJECTIVE SECURED`, pulses the reticle once, and dismisses the
panel. The next assignment waits for that confirmation before entering. Gameplay
UnityEvents still fire immediately, and completion events fire once per mission.

Select `ObjectiveContainer` to tune timings, fade duration, slide distance, or Reduced
Motion. Reduced Motion replaces movement and character decoding with a short fade.
The component's **Replay Current Briefing (Play Mode)** context command replays an
active assignment. `SetReducedMotion(bool)` and `MissionObjective.ShowObjective()`
are also available for settings or a future objective-recall control.

The panel and its children do not intercept pointer input. Animation uses scaled
gameplay time. Hiding and reopening the HUD restores its authored transforms and
replays an unfinished reveal while keeping dismissed briefings hidden. Mission
objects can deactivate during completion without canceling the shared HUD's
handoff. Scenes without the presenter keep their
text-only, timed fallback.

The isolated validation fixture extracts the actual objective hierarchy and its
visual dependencies from the scene; it does not load or change the open scene.

```sh
python3 Tools/prepare_objective_validation.py
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -projectPath /private/tmp/lt-ahmed-objective-validation \
  -executeMethod ObjectivePresentationValidation.Run \
  -logFile /private/tmp/lt-ahmed-objective-validation.log
```

Results are written to
`/private/tmp/lt-ahmed-objective-result.txt`; rendered
previews use `/private/tmp/lt-ahmed-objective-*.png`. Checks cover actual text fit,
input passthrough, reveal, pause, complete fade-out, staying hidden between
objectives, immediate and single-fire gameplay events, handoff after mission
deactivation, inactive HUD delivery, stale
completion calls, reduced motion, rich text, and the older HUD fallback.

Body discoveries now use an independent incident notice below this panel, reusing
the same imported HUD artwork and fonts. It leaves mission text untouched and
passes pointer input through. See `Docs/GuardCoordination.md` for its body-found,
search countdown and post-search guidance states.
