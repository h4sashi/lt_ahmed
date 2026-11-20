The body-discovery follow-up adds a 30-second default search, periodic return
visits, and player guidance on the existing imported Lt. Ahmed main HUD.

Automatic scene coordinators use **Search Duration = 30** and **Body Revisit
Interval = 8**. An authored coordinator keeps its serialized duration; set it to
30 if it was explicitly set to 12. Nearby/Wider Search's lead body inspector
alternates reachable local checks with visits to the first heard death-sound
position. Travel and inspection can delay a visit. If nobody heard the death,
the first visually observed position is used. Exit watchers keep their posts.
These visits end with the finite search; ordinary patrol routes remain intact.
LocalInvestigation keeps its existing finite authored route and can finish early.

The main HUD automatically adds an independent notice below the objective panel,
using its imported panel, reticle, rail, and fonts. **BODY FOUND** appears only
following visual body confirmation, with the actual shared search countdown and
“Break sightlines. Leave the area or stay concealed.” When searching ends, the
notice explains heightened patrols, then advises careful progress. It does not
replace mission objectives, intercept touches, or declare the player safe.

The body-found feedback uses this existing screen HUD only. It does not change
world-space guard dialogue or introduce a replacement overlay.

In **PAPER TRAIL PROTOCOL 1**, the MinimapCanvas used Constant Pixel Size while
the main imported HUD used Scale With Screen Size at 1280 × 720. The notice's
fixed top offset (about 393 pixels) put it completely below a 640 × 360 Game view.
Its CanvasScaler now matches the main HUD (1280 × 720, width/height match 0.5),
so the minimap, objectives and incident notice resize together. The shared
objective presenter also repairs older Constant Pixel Size canvases at runtime;
custom canvases that already scale with the screen keep their settings.

During melee executions, `TakedownUI` suppresses the player's actor canvases
(including world-space health) and all guards' actor canvases, including inactive
reaction bubbles and newly spawned guards. Canvas objects and AI continue running.
Completion or cancellation restores each Canvas's original enabled state; a dead
guard's bubble remains inactive. Pause keeps suppression in place until the
execution resumes and finishes. No scene references are required.

No new Inspector references are required for levels already using
`ObjectivePresentation`. A static source scan found this presenter in 29 scenes;
that is not a runtime playthrough of those levels. The notice respects its HUD
parent's scaling and visibility and preserves the UI layer. Legacy text-only HUDs
need the existing presenter configured to receive this notice.

The original sound snapshot is attached to the dead guard's sound event by
identity, and remembered only through actual hearing callbacks. Hearing alone
still does not confirm a body or recruit the wider response group. Moving/hiding
or destroying the body cannot move this target or erase confirmed knowledge.
Repeated reports do not restart searches or replay the notification.

The native Unity fixture checks cover fixed sound snapshots, actual hearing
range, return visits with a moved emitter, reachable distinct jobs, stable exit
watchers, report deduplication, the 30-second timer, pause, post-search patrols,
real imported HUD artwork/text fit/input passthrough, source-HUD cleanup, and
existing stealth/carry/concealment/serialization/objective/takedown regressions.
Actual results and limitations are in [BodyDiscoveryFeedback-validation.txt](BodyDiscoveryFeedback-validation.txt).
A rendered isolated-fixture HUD preview is in [BodyFoundHUD.png](BodyFoundHUD.png).

Run the disposable fixture with:

```sh
python3 Tools/prepare_patrol_investigation_validation.py
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -job-worker-count 2 \
  -projectPath /private/tmp/lt-ahmed-patrol-investigation-validation \
  -executeMethod GuardCoordinationValidation.Run \
  -logFile /private/tmp/lt-ahmed-body-feedback-coordination.log
```

The focused UI regression uses the same disposable project with
`-executeMethod StealthFeedbackValidation.Run` after copying
`Tools/StealthFeedbackValidation.cs` into its `Assets/Editor` directory. It exercises
actual perception, animation completion/cancellation/pause, actor canvas visibility,
new guards, actual scene CanvasScaler settings, and rendered viewport bounds. Results are recorded in
[StealthFeedback-validation.txt](StealthFeedback-validation.txt). The corrected
640 × 360 panel is shown in [PaperTrailBodyFoundHUD.png](PaperTrailBodyFoundHUD.png).

Use graphics mode as above to produce `/private/tmp/lt-ahmed-body-found-hud.png`;
`-nographics` runs the behavioural assertions and skips rendering the preview.
`ObjectivePresentationValidation.Run` exercises the actual objective handoffs.
Other existing regression methods and full setup are in [GuardCoordination.md](GuardCoordination.md).

In the authored Editor project and on a supported phone, play these encounters:

1. Kill behind cover with one guard inside hearing range and another outside it.
   Move the body before arrival. Only hearers investigate the fixed noise target;
   no BODY FOUND notice appears until visual discovery.
2. Let a patrol discover the body. Verify BODY FOUND, a roughly 30-second search,
   readable guidance, and unchanged mission objectives/mobile controls.
3. Leave Ahmed unseen. Watch the lead inspector return to the original sound
   position between local checks. Relocate/hide the corpse and check that the
   remembered origin remains fixed. Exit watchers retain their reserved stops.
4. Discover a body whose death nobody heard: circulation should return to its
   first observed position. Block a candidate detour or sound origin and verify
   the inspector keeps a valid assignment instead of getting stuck.
5. Keep several guards observing one stationary body. The timer must keep falling;
   hiding it after discovery must not clear the notice or confirmed knowledge.
6. Pause during travel, then resume. The HUD countdown and search deadline must
   freeze through the pause transition, and the reserved route must resume.
7. Complete the search unseen. Verify heightened-patrol guidance, then intended
   normal patrol restoration and SEARCH ENDED / INCIDENT STILL KNOWN feedback.
8. Check the complete HUD on target aspect ratios/notches with mission text,
   minimap, joystick and takedown controls visible. Profile bursts of discoveries
   and circulation paths on the lowest supported phone. Tune the 8-second interval,
   response speeds, NavMesh markers, view masks and panel spacing as needed.

No full game build, authored-level interactive playthrough or phone profiling is
claimed. The rendered preview uses the real HUD assets in an isolated fixture.
