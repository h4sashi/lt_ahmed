# Joystick movement and camera orbit

`Assets/Scenes/KEYBOARD KAMIKAZE 1.unity` uses joystick controls. On the scene's Player, **PlayerScript → Movement → Enable Click To Move** is off. Turn it on to restore the original ground-click movement and enemy chase; other scenes retain the original default.

- Drag the existing Joystick/Knob to move. Strength controls speed, diagonals are normalized, and the player turns toward movement. Movement stays on the existing NavMesh.
- Movement is relative to the rendered main camera: knob up follows the camera's horizontal forward direction. Tilting the camera does not move the player vertically.
- Drag an empty area on the right half of the screen to orbit. A separate finger can hold the joystick at the same time. In the editor, left-drag either control with the mouse.
- Interactive HUD controls do not start camera gestures. Pause, death, player disable, skill selection and paired takedowns block input. A cancelled gesture requires a fresh press.
- The knob returns smoothly to centre, movement accelerates/decelerates, and camera orbit eases toward the requested angle. Pitch is limited to 20–70 degrees.

`PlayerJoystick` lives on the existing Joystick object and references its Knob and Player. Its dead zone and return speed are adjustable. `PlayerScript` references the joystick and main camera, with adjustable joystick acceleration. Its existing NavMeshAgent speed determines full-stick movement speed.

`PlayerCameraOrbit` lives on Main Camera and writes that Camera's world position, rotation and field of view directly. It has no Cinemachine imports, virtual-camera references or Brain requirement; it works with an ordinary Camera alone. Adjust distance, initial pitch, sensitivity, pitch limits, smoothing and focus height in the Inspector. Following happens in LateUpdate after player movement. Character turning does not rotate the camera. `CameraZoom` now changes the direct camera's stored gameplay FOV (62/73 in this scene), preserving the selected zoom through cinematic handoffs.

The optional **Camera Drivers To Suspend** list prevents other components from writing the same Camera. In this scene it contains the existing Brain, which stays disabled throughout direct gameplay; no virtual camera settings are edited. The existing intro, pause, mission-end and takedown systems still use their original cameras when they own the view. Disabling the player or enabling click-to-move releases the direct camera and restores the drivers' previous enabled states. Takedowns explicitly suspend direct orbit, read the actual rendered gameplay pose, cut into the solved cinematic (avoiding the Brain's stale cached gameplay pose), then return to the saved orbit and zoom. The return blends when the path is clear and cuts when the existing obstruction check finds a wall. Other scripted cinematic systems can use `SuspendForCinematic(owner)` / `ResumeFromCinematic(owner, duration)` for exclusive ownership. Virtual-camera activation by itself does not interrupt direct gameplay.

Direct orbit has no Cinemachine collision extension. It preserves the existing main gameplay camera's unobstructed orbit behavior; wall avoidance for a future closer camera would need a separate physics implementation. Existing takedown collision/framing checks remain in the cinematic system.

## Validation

Run `python3 Tools/prepare_player_controls_validation.py`, then launch the isolated project with Unity 6000.2.6f2, `-batchmode -screen-width 1280 -screen-height 720 -projectPath /private/tmp/lt-ahmed-takedown-validation -executeMethod PlayerControlsValidation.Run -logFile /private/tmp/lt-ahmed-controls-validation.log`.

The harness exercises real NavMesh movement and boundaries, camera-relative directions, knob geometry and pointer ownership, UI exclusion, a Camera without any Brain/virtual cameras, direct zoom, suspension of competing drivers, mode switching, pause/selection blocking, and an actual paired takedown with camera handoff. Results go to `/private/tmp/lt-ahmed-controls-result.txt`. Run `TakedownRadialValidation.Run` on the same fixture for the radial-wheel regression suite. Device touch feel still needs a physical-device playtest.
