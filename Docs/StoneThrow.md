# Stone distraction

Hold the existing **Stone** HUD button and drag in the direction you want to throw. The aim uses the camera's horizontal forward/right directions. Drag farther to increase range; a gold arc and surface ring show the flight path and first impact, including walls and ceilings. Release to play **Stone Throw** and launch the stone. Return the drag to the centre before releasing to cancel. A tap also cancels.

The player stops during aiming and the throw animation. The world continues running. Movement, carrying and takedowns resume after the animation. Pause, a cancelled touch, focus loss, death, player disable and hiding the aiming button cancel the gesture. Pause before the stone's release cancels the windup. A stone already in flight continues independently of the player's action and pauses with gameplay time.

The first impact plays a spatial stone tap and emits one `Interesting` sound at the impact position. Enemies within 14 metres react, approach, then wait at the noise position for **Enemy Wait Duration** (default **2.5 seconds**) before returning to patrol. This timer starts on arrival, excluding reaction and travel time. Change it on the player's **Stone Throw** component in the Inspector (`enemyWaitDuration` in `StoneThrow.cs`); zero returns immediately after arrival. Stone investigations skip extra inspection points and the enemy's additional unresolved-suspicion wait. Other noises retain their usual enemy settings. Enemies already in combat or assigned to confirmed evidence keep their higher-priority response. A stone alone does not identify the player or confirm a body. There is no ammo inventory; a short cooldown prevents repeated throws.

`PlayerScript` attaches `StoneThrow` at startup, like `BodyCarry`. It binds the existing `StoneBtn` in each mission's HUD; no per-scene button event wiring is needed. To author tuning in Edit mode, add **Stone Throw** to the Player. Its defaults are 3–18 metre range, a 14 metre hearing radius, and a 0.8 second cooldown. Assign an **Impact Sound** to replace the generated dry tap. **Collision Mask** controls both prediction and flight. The animation state and normalized release point are adjustable. Selected roster models inherit the player's animator controller.

`playerAnim` contains a non-looping **Stone Throw** state referencing the **Armature|grenade_throw_far** take in `Assets/Model/Ahmed New Models/grenade.fbx`. This is the overhand throw; the close throw, preparation and holding loop are not used by the stone action. The FBX uses its own humanoid avatar for retargeting onto the playable characters. The component enters the 1.5-second throw directly and returns to Idle when it finishes. **Release Time** defaults to **0.27**, around frame 12 of 45, so the projectile launches during the forward arm swing rather than the follow-through. Root rotation and position are baked into the clip, and runtime root motion is suspended during throwing to keep the aiming origin stable. `StoneFlight` and the preview share ballistic evaluation and swept sphere collision, so the first contact drives both the visible prediction and AI sound. Moving obstacles can change the actual contact after release.

## Validation

Run `python3 Tools/prepare_stone_throw_validation.py`, then:

```sh
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity -batchmode -nographics -projectPath /private/tmp/lt-ahmed-takedown-validation -executeMethod StoneThrowValidation.Run -logFile /private/tmp/lt-ahmed-stone-validation.log
```

Results: `/private/tmp/lt-ahmed-stone-result.txt`. The disposable fixture uses the real player/enemy scripts, animator clips, NavMesh movement, UI pointer events and sound delivery. Device touch feel and final audio balance still require a physical-device playtest.
