# Takedown skill wheel

All 28 scenes with uppercase filenames in `Assets/Scenes` have a
`TakedownRadialWheel` component on `TakedownBtn`, referencing that scene's Player
and artwork in `Assets/Sprites/Ahmed/Radial_HUD`. `KEYBOARD KAMIKAZE 1` is the
reference layout; each destination retains its authored skill availability.

- Tap TAKEDOWN to perform the selected skill on the nearest eligible enemy in
  rear melee range. If none qualifies, the button displays a positioning hint.
- The button gains a pulsing gold rim and halo when a manual takedown is available.
  Walk behind the enemy with the joystick, wait for the glow, then tap TAKEDOWN.
  Walking into range alone does not execute a skill in joystick mode.
- The entire button dims when no eligible target is available. Holding still
  opens skill selection; carrying a body, attacking, pause, death or having no
  enabled skills also disables interaction. Availability restores automatically.
- The stone button supports hold, drag and release aiming; see [StoneThrow.md](StoneThrow.md).
- Hold for **0.35 seconds** to open the four choices: **Head Stomp (2)**,
  **Reverse DDT (3)**, **Sleeper Choke (7)** and **Neck Break (5)**.
- Drag onto a skill and release to select it. Alternatively, release over the
  main button to keep the wheel open, then tap a skill.
- Tap outside, release a drag outside the wheel, or press Escape to cancel.
  Pause, loss of focus, touch cancellation and hiding the HUD also cancel.

The selected skill updates the main button icon and remains selected for later
attacks, including attacks triggered by approaching a targeted enemy. Selection
itself does not attack. Disabled entries in the Player's takedown list are dimmed
and cannot be selected. The wheel also checks for a matching attacker state;
the victim state and reachable alignment are validated for both the glow and the tap. An explicit
choice never falls back to another animation or to stabbing.

`PlayerScript.TryGetSelectedTakedownTarget` is the shared, read-only readiness query.
It checks horizontal distance, height difference, the enemy's facing direction,
clear NavMesh contact and selected-skill alignment. Joystick mode uses a
**160-degree rear cone** (within **80 degrees** of directly behind). Its reach
is calculated from both distance and approach angle:

- Base contact reach: `max(stoppingDistance, combined scaled agent radii) + meleeContactTolerance`.
- Rear alignment: normalize the dot product of the enemy's backward direction and
  the horizontal direction to the player, from the cone edge to directly behind.
- Extra reach: `manualTakedownExtraReach * lerp(0.5, 1, rearAlignment)`.
- Final reach: `min(killDistance, baseContactReach + extraReach)`.

The default extra reach is **1.25 metres** directly behind, falling to **0.625
metres** at the cone's edges. This allows a more forgiving manual approach while
requiring the player to get closer near the sides. Front/side positions, different
floors, blocked paths, unsupported animations and dead/inactive enemies still do
not qualify. The glow and actual tap share this calculation, with a fresh check
on the tap in case the enemy has moved or turned.

Only the entry window expands: the attacker still aligns to the selected pair's
authored offset and the victim's facing before both animations begin together at
time zero. Their existing duration synchronization remains intact. Walking into
this window alone never auto-executes a joystick takedown.

Tune **Manual Rear Attack Angle** and **Manual Takedown Extra Reach** under
PlayerScript's **Manual Takedown Entry** section. Click-to-move retains its existing
120-degree cone and base contact reach (0.35m contact tolerance).

The readiness effect uses the supplied Selected Rim sprite, stays centred on the
button under scaling/rotation, and does not intercept touches. Its color and pulse
speed are adjustable under **Takedown availability** on the radial-wheel component.
The effect clears during hold/skill selection, pause, attack and HUD disable.

The wheel suspends the player's navigation while held/open and blocks gameplay
pointer input. The rest of the world continues running. Opening, closing,
selection highlights and the hold-progress rim use unscaled time; the default
fan transition is **0.22 seconds**. The fan scales to fit the device safe area.
The progress ring follows the takedown button bounds, including its pivot, scale
and rotation. There is no idle "Hold to choose" prompt. StoneBtn and
switchCameraButton are inactive while the wheel is open; closing or cancelling
restores their previous active states. Configure these references in Buttons To Hide.

Configure the four Animator IDs, their plate/icon sprites, timing, radius and
size on `TakedownBtn > Takedown Radial Wheel`. UI labels come from the actual
Player entries; the supplied Arm Lock / Rear Choke / Shoulder Throw / Leg Sweep
art is reused as the skill silhouettes. Existing paired animation synchronization,
camera settings, damage and kill bookkeeping remain in PlayerScript.

## Validation

Run `python3 Tools/prepare_radial_validation.py`, then run Unity on the prepared
`/private/tmp/lt-ahmed-takedown-validation` project with
`-batchmode -screen-width 1280 -screen-height 720 -executeMethod TakedownRadialValidation.Run`.
The fixture uses the project's real PlayerScript, Animator controllers, paired
clips and HUD artwork. It checks the hold/drag/tap/cancel flow, disabled skills,
UI input blocking, pause/disable cleanup, rear-angle and range boundaries, target
turning and selection, blocked contact, readiness effects, and execution of all four selected pairs.
Results are written to `/private/tmp/lt-ahmed-radial-result.txt`; the open-wheel
preview is `/private/tmp/lt-ahmed-radial-preview.png`.
