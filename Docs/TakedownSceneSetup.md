# Takedown camera prerequisites

All 29 gameplay scenes directly in `Assets/Scenes` have their paired-takedown and
cinematic-camera flags enabled. This includes both `PAPER TRAIL PROTOCOL` scenes
and `Voicebox Vale`. Individual skill selections remain authored per scene.

`Assets/Prefabs/Player.prefab` now owns an enabled `TakedownCamera` component.
`PlayerScript.takedownCamera` references that component, and its `virtualCamera`
references an inactive **Player Takedown Camera** child. The child activates during
an execution and deactivates when the shot finishes. The runtime-created camera
fallback remains available for actors created entirely through code.

Validation passed **939 checks** covering 29 scene configurations, 613 enemy
contracts, 221 cinematic entries, and a complete manual attack with camera return
and exactly one mission-completion event.

`PAPER TRAIL PROTOCOL 1` had a scene-added camera and its main Cinemachine Brain
saved as disabled. Its existing component identity was promoted to the inherited
prefab camera, retaining its settings and avoiding duplicate helpers. The Brain
is now enabled in the saved scene. `Voicebox Vale` also needed its paired-takedown
master flag enabled. `GHOSTS & GEARS` retains its unpacked Player and authored rig.

The main camera's Cinemachine Brain must be enabled in the saved setup.
`PlayerCameraOrbit` temporarily disables it while direct gameplay owns the view,
then restores it when `TakedownCamera` takes control. A Brain that starts disabled
cannot perform that handoff. A disabled Brain during ordinary joystick gameplay
is therefore expected; its saved Inspector setting should be enabled.

The prerequisite audit checks the camera binding, inactive virtual camera,
paired/cinematic enable flags, main camera Brain, player Animator, navigation
agent, collider, enabled skill entries, and baked NavMesh references. The enemy
audit covers 612 instances of the shared Terrorist prefab and one unpacked NPC;
their victim controller and navigation components resolve. The actual shared
Animator graphs are checked in Unity for selectors, connected states, immediate
entry routes, and non-looping clips. World geometry, transforms, mission data,
existing UI, and authored individual skill toggles are preserved.

```sh
python3 Tools/repair_takedown_setup.py          # audit/propose
python3 Tools/repair_takedown_setup.py --apply  # back up, repair, verify
python3 Tools/prepare_takedown_setup_validation.py
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics \
  -projectPath /private/tmp/lt-ahmed-takedown-validation \
  -executeMethod TakedownSetupValidation.Run \
  -logFile /private/tmp/lt-ahmed-takedown-setup-validation.log
```

The isolated Unity fixture imports the actual camera serialization, checks the
saved Player-to-camera binding, exercises enabled skill states and camera
entry/midpoint/return under all 29 scene configurations, then runs a complete
manual attack through camera handoff, death, and mission completion. These are
configuration and integration checks in a controlled navigable arena; they do not
replay every level's intro or test every collision location in each map.

The report is `/private/tmp/lt-ahmed-takedown-setup-report.json`; Unity writes
`/private/tmp/lt-ahmed-takedown-setup-result.txt`. Original files are backed up in
`/private/tmp/lt-ahmed-takedown-setup-before-e0qwgw_o`.
