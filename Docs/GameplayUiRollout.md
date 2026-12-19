# Gameplay UI rollout

The 28 uppercase `.unity` filenames directly in `Assets/Scenes` share the gameplay
UI from `KEYBOARD KAMIKAZE 1`. The other 27 scenes receive its health and operative
counter styling, pause button, joystick, takedown button and skill wheel, stone
button, zoom labels and selection indicators, minimap, dialogue presentation, and
objective panel. Existing pause, game-over, and mission-complete prefab menus keep
their gameplay callbacks while receiving the reference's visual overrides.

`Voicebox Vale`, `Game_Menu`, `Login_Screen`, `LoadingScene`, `fov`, and `fovStencil`
are excluded because their scene filenames are not uppercase. Folder names do
not determine eligibility. Subdirectories and `Assets/ZDomain/Scenes` are excluded.

The migration preserves mission text, stage timers, mission callbacks, kill-count
targets, scene startup visibility gates, minimap render textures, camera field of view,
world geometry, player spawns, and per-scene takedown availability. Player, camera,
pause, dialogue, and zoom references point to objects in their destination scenes.
The unpacked player in `GHOSTS & GEARS`, alternate player prefab instance in
`GENESIS OF BREATH`, and different objective-text ID in `MEMO MELTDOWN` are handled.

Joystick movement is enabled and the direct camera driver uses the reference's
15-unit distance and look limits. The shared camera setup uses an explicit 74.18°
FOV for 1x and 42° for 2x. Reapply it independently with
`python3 Tools/tune_gameplay_camera.py --apply`. Paired takedowns are enabled for the skill wheel; existing individual
skill toggles remain authored per scene. The older stealth/adrenaline controls are
replaced with the reference control bar. Tutorial copy in the two `PAPER TRAIL
PROTOCOL` scenes now describes joystick movement, camera look, and manual takedowns.
The stone button is wired automatically for drag-to-aim throwing; see [StoneThrow.md](StoneThrow.md).

Objectives reveal, remain readable for their authored timer, then fade completely
over 1.2 seconds. Completed objectives show a short confirmation before the next
briefing. Reopening the HUD does not revive an already dismissed briefing.

To preview or repeat the migration:

```sh
python3 Tools/sync_gameplay_ui.py
python3 Tools/sync_gameplay_ui.py --apply
python3 Tools/sync_gameplay_ui.py --check
```

`--apply` validates every destination before writing any scene and stores complete
original scene backups in `/private/tmp/lt-ahmed-ui-rollout-before-*`. It checks
mission data, local reference integrity, UI hierarchy, and repeatability. The
report is `/private/tmp/lt-ahmed-ui-rollout-report.json`.

For Unity validation against the actual migrated hierarchy and artwork:

```sh
python3 Tools/prepare_gameplay_ui_validation.py
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -screen-width 1280 -screen-height 720 \
  -projectPath /private/tmp/lt-ahmed-takedown-validation \
  -executeMethod GameplayUiRolloutValidation.Run \
  -logFile /private/tmp/lt-ahmed-ui-rollout-unity.log
```

The isolated fixture imports all 28 scene HUDs and checks script/art references,
screen bounds, joystick input, pause entry, zoom and selection markers, hold/cancel
skill-wheel interactions, adjacent-button restoration, and every mission's text
fit. It uses the real player, navigation, animations, and UI runtime scripts. Level
maps, intro sequences, and progression are preserved by the migration and are not
loaded by the isolated HUD fixture. Physical-device touch feel needs device QA.
Results go to `/private/tmp/lt-ahmed-ui-rollout-unity-result.txt`; representative
renders use `/private/tmp/lt-ahmed-hud-*.png`.

Validation passed 337 checks across all 28 scene HUDs. Rendered reviews also
confirmed that legacy health-bar groups follow the reference's hidden state.
The original rollout backups are in
`/private/tmp/lt-ahmed-ui-rollout-before-hhpwn39f`; the later visibility adjustment
backups are in `/private/tmp/lt-ahmed-ui-rollout-before-ge46op9u`.
