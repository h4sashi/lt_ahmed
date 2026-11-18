# Stone distraction

Hold the existing **Stone** HUD button and drag in the direction you want to throw. The aim uses the camera's horizontal forward/right directions. Drag farther to increase range; a gold arc and surface ring show the flight path and first impact, including walls and ceilings. Release to play **Stone Throw** and launch the stone. Return the drag to the centre before releasing to cancel. A tap also cancels.

The player stops during aiming and the throw animation. The world continues running. Movement, carrying and takedowns resume after the animation. Pause, a cancelled touch, focus loss, death, player disable and hiding the aiming button cancel the gesture. Pause before the stone's release cancels the windup. A stone already in flight continues independently of the player's action and pauses with gameplay time.

The first impact plays a spatial stone tap and emits one `Interesting` sound at the impact position. Enemies within 14 metres use their existing reaction, approach, inspection and return-to-patrol behaviour. Enemies already in combat or assigned to confirmed evidence keep their higher-priority response. A stone alone does not identify the player or confirm a body. There is no ammo inventory; a short cooldown prevents repeated throws.

`PlayerScript` attaches `StoneThrow` at startup, like `BodyCarry`. It binds the existing `StoneBtn` in each mission's HUD; no per-scene button event wiring is needed. To author tuning in Edit mode, add **Stone Throw** to the Player. Its defaults are 3–18 metre range, a 14 metre hearing radius, and a 0.8 second cooldown. Assign an **Impact Sound** to replace the generated dry tap. **Collision Mask** controls both prediction and flight. The animation state and normalized release point are adjustable. Selected roster models inherit the player's animator controller.

`playerAnim` contains a non-looping **Stone Throw** state referencing `Assets/Model/Ahmed New Models/Stone Throw.fbx`. The component enters it directly and returns to Idle when it finishes. Root motion is suspended during throwing to keep the aiming origin stable. `StoneFlight` and the preview share ballistic evaluation and swept sphere collision, so the first contact drives both the visible prediction and AI sound. Moving obstacles can change the actual contact after release.

## Validation

Run `python3 Tools/prepare_stone_throw_validation.py`, then:

```sh
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity -batchmode -nographics -projectPath /private/tmp/lt-ahmed-takedown-validation -executeMethod StoneThrowValidation.Run -logFile /private/tmp/lt-ahmed-stone-validation.log
```

Results: `/private/tmp/lt-ahmed-stone-result.txt`. The disposable fixture uses the real player/enemy scripts, animator clips, NavMesh movement, UI pointer events and sound delivery. Device touch feel and final audio balance still require a physical-device playtest.
