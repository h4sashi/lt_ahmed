# Paired Takedowns

[← Back to the main README](../README.md)

Paired takedowns are configured on the Player's PlayerScript component.

## Controller setup

The controller graph upgrade runs once inside Unity after the editor scripts
compile. It connects the states actually visible in each controller, removes
detached duplicate takedown objects, and saves/reimports both controllers through
Unity's asset database. Missing built-in states are created from the matching imported
attacker/victim clips. To run it again, use **Tools > Combat > Repair Paired
Takedown Controllers**. The verification report is saved under
`Library/PairedTakedownGraphUpgrade-v7.txt`.

## Configure takedowns

- **Enable Paired Takedowns** enables optional equipped moves. Default Stab remains
  available and uses the aligned neck-stab attacker/victim pair (internal selector 9).
  Both clips play once; the victim holds the fallen final pose for pickup.
- Each entry in **Takedowns** has its own **Enabled** checkbox. Enable several for
  an equal random choice, or enable just one to use only that type.
- Knife Grab Flip Stab (ID 1), Hand To Hand Grab Flip Head Stomp (ID 2),
  Hand To Hand Reverse DDT (ID 3), Knife Spin Stab (ID 4), and Hand To Hand Neck Break
  (ID 5) are configured on the Player prefab and in GHOSTS & GEARS. Each entry's
  Enabled checkbox controls selection. Enemies use the matching victim state of the selected pair.
  Reverse DDT pairs `Paired_H2H_Stealth_ReverseDDT_Att` with
  `Paired_H2H_Stealth_ReverseDDT_Vic`; both clips play once.
  Spin Stab pairs `Paired_Knife_Stealth_SpinStab_Att` on the Player with
  `Paired_Knife_Stealth_SpinStab_Vic` on the enemy; both clips play once.
  Neck Break pairs `Paired_H2H_Stealth_NeckBreak_Att` on the Player with
  `Paired_H2H_Stealth_NeckBreak_Vic` on the enemy; both clips play once and use
  the standard cinematic view with Automatic camera angle.
- Karate Chop KO (ID 6), Sleeper Choke (ID 7), and Knife Clavicle Stab Down
  (ID 8) are also available on the Player prefab and enabled in GHOSTS & GEARS.
  They pair the matching `_Att` and `_Vic` clips named
  `Paired_H2H_Stealth_KarateChopKO`, `Paired_H2H_Stealth_SleeperChoke`, and
  `Paired_Knife_Stealth_ClavicleStabDown`. All six clips play once. Sleeper Choke
  uses the original full-length clips. Each option uses the standard cinematic
  view with Automatic camera angle. ARCANE BREEZE and MEMO MELTDOWN keep their
  existing single-type selections; enable the new entries there to include them.
  Sleeper Choke fits the neck inside the choking arm's bend, lowers the player's
  stance while preserving planted feet, and brings the support hand onto the wrist.
  The victim's head eases inward during the final hold, with a bounded neck
  adjustment that fully releases before the fall. Paused poses do not accumulate it.
- **Camera Angle** defaults to Automatic: Head Stomp uses a higher, 38-degree
  downward view; Knife Grab Flip Stab retains its original camera angle. Select
  Standard or Elevated to override the view for an individual takedown. The
  TakedownCamera component's Elevated View Angle controls the elevated pitch.
- **Player Top (Zoomed)** copies the active gameplay camera's heading, downward
  tilt, and lens, recenters on both actors, and brings the view 15% closer. Adjust
  **Player Top Distance Scale** on TakedownCamera to change this zoom. The camera
  pulls back when necessary to keep both bodies in frame. Orthographic gameplay
  views also receive the corresponding lens zoom.
- **Player Front** uses the gameplay lens while looking toward both actors from
  ahead of the Player. **Player Front View Angle** controls its downward pitch
  (10 degrees by default). It automatically fits both actors in the view.
  Both new choices track the animation, avoid obstacles, suspend during pause,
  and return to the live gameplay camera afterwards. Choose them per takedown
  under **Player → PlayerScript → Takedowns → Camera Angle**.

## Add a takedown type

1. Import its attacker/victim clips as humanoid animations and disable Loop Time
   on both. Use corresponding frame ranges for the paired action.
2. Add the attacker state to the Player's animator controller, and the victim
   state to the enemy controller. Assign the corresponding clips.
3. Add an entry to the Player's Takedowns list. Set Display Name, Enabled,
   Attacker State, and Victim State. State names on Base Layer can be entered
   without the layer prefix; nested states need their full path on layer zero.
4. Click **Sync Takedown Animator Transitions** beneath the PlayerScript inspector.
   This assigns unique Animator IDs, adds the Takedown bool and TakedownId integer
   parameters, and connects Any State to each matching state in the Player and
   scene enemy controllers. It also adds the Player's return transition to Idle.
   Transitions require Takedown = true and that entry's TakedownId, with no exit
   delay and no self-transition. Victim states hold their final pose until cleanup.
   Repeat this step after adding states or changing state names.
5. If the animation needs different spacing, check Override Alignment and set
   Attacker Offset in the victim's facing direction (negative Z is behind).
   Otherwise it uses the Player's existing Takedown Offset.
6. Optionally set Sound and Hit Text. Sound uses the Player's Takedown Sfx
   AudioSource; an empty Sound retains that source's default clip.

## Runtime behavior

The equipped choice is checked against each target's controller. Disabled optional
entries, missing states, and unreachable contact positions are rejected before
reserving either actor. Default Stab also requires a reachable paired contact. The chosen pair
remains fixed until completion or cancellation, including across pause/resume.
Both clips start together, playback accounts for clip length and state speed,
and the victim holds that pair's final pose. All pairs use the cinematic camera.

### Confined spaces

Standard and Elevated check the complete pair's framing volume against the lens,
screen aspect, walls, furniture, and ceilings. If the preferred side cannot fit,
the camera checks other directions and heights and widens the lens only as needed
(up to **Maximum Confined Field Of View**, 95 degrees by default). Body visibility
is checked at the head, hips, hands, and feet of both characters.

The shot reserves room for animation, retains the occupied framing envelope as
the victim falls, and stops its orbit near obstructions. A working angle is held;
another angle is selected only when that view becomes obstructed. Small transient
changes to the proposed placement use **Obstruction Hold Time** while the current
view remains clear; an obscured body triggers immediate replanning. Alternate
views also favor separation between the two actors in the image. Camera
clearance also applies to transitions: a blocked entry path cuts directly to the
safe shot instead of blending through the wall. These checks use obstacle colliders
on **Obstruction Layers** and ignore the two actors and trigger volumes.

If solid geometry leaves no clear full-body view within the allowed lens range,
the takedown continues using the existing gameplay camera. It never forces the
cinematic camera into a wall or interrupts the attack to obtain a shot.

## Related documentation

- [Optional break-neck takedown and validation](../Docs/BreakNeckTakedown.md)

## Retargeted character alignment

The six current playable rigs and Insurgent Urban use
`Assets/Resources/PairedTakedownAlignment.asset`. It stores contact positions
sampled from each avatar's paired states. Automatic placement uses those points
in Animator space, so nested character models, actor scale and the victim's
heading are accounted for. **Override Alignment** continues to use the entry's
explicit world-space offset. Avatars and states without calibration retain the
existing Takedown Offset behavior.

Replacing Ahmed's FBX can preserve the Avatar GUID while changing its bone
measurements. Calibration now records the Avatar source dependency hash, and
`EnsureCharacter` rebuilds contacts when that source changes. **Tools > Combat >
Calibrate Ahmed Takedowns** forces a targeted refresh; **Refresh Ahmed Model and
Hair** also checks calibration. Other characters' existing contact entries retain
their values and ordering.

The replacement regression is `TakedownValidation.RunAhmedReplacementRegression`.
It exercises each of Ahmed's eight selected pairs through the actual click chase,
including an enemy near the NavMesh boundary where obsolete contact data caused
the player to reach the rear approach and wait indefinitely. It also checks
contact placement, phase recovery, pause, cancellation, completion and scoring.

The playable model is grounded using evaluated skinned vertices, including skin
scale, rather than the importer's padded renderer bounds. Its floor is the
navigation surface: the player's negative agent base offset lowers the root and
collider, so the collider bottom must not set the visible boot height. This shared
setup covers the prefab players and the standalone players in all 31 missions.
`PlayerFootPlacement` caches boot geometry once and applies foot IK in Idle/Walk
to stop retargeted heels and toes clipping through the floor during a stride.
The Player controller's base layer enables the IK pass. Paired attacks bypass
this correction, retaining their authored poses and contact timing.

Entry into a paired state preserves the
player's opening foot height. Both navigation agents stop writing root position
and rotation during the pair; stopped agents alone can still push close actors
apart through avoidance. Navigation flags and the temporary model offset are
restored on completion, cancellation and disable. Victim animation phase is
corrected against the attacker when their normalized times differ by more than
0.002, with pause and cancellation respected.

After replacing a shipped avatar or editing its paired animations, run
**Tools > Combat > Calibrate Takedowns For Character Roster** outside Play mode.
The eight contact intervals and anatomical anchors are defined in
`Assets/Editor/PairedTakedownAlignmentSetup.cs`. They exclude anticipation and
release, and retain the original clips and timing.

Prepare native regression checks with:

```sh
python3 Tools/prepare_takedown_alignment_validation.py
```

Run Unity against `/private/tmp/lt-ahmed-takedown-validation` with
`-executeMethod TakedownValidation.RunRosterAlignmentRegression`. This exercises
all 48 model/pair combinations with actual combat scripts: physical grounding,
contact error versus the old fixed spacing, deliberate phase drift, pause/resume,
cancellation cleanup, completion and a single score award. The original suite
remains available as `TakedownValidation.Run`.

Run `-executeMethod PlayerGroundingValidation.Run` in the same isolated project
to check all six models at both mission scales, negative/zero/positive navigation
offsets, three floor elevations, startup and live activation, agent movement and
warps, and sampled idle/walk cycles. It measures the evaluated skin against the
floor geometry, with 1.5 cm penetration and 15 cm clearance limits. The fixture's
flat baked NavMesh sits approximately 5 cm above the physical floor.
The grounding follow-up passed **7,777 grounding checks** and **654 roster/takedown
checks** in Unity 6000.2.6f2. Across the sampled idle/walk cycles, the lowest
evaluated skin stayed at least 1.9 cm above the physical floor.

Validation for this rollout: **606 roster checks** across all 48 combinations
and **1,180 existing combat checks** passed in Unity 6000.2.6f2. At the authored
1.8 actor scale, mean horizontal contact RMS over the calibrated intervals fell
from 0.674 m to 0.094 m (worst combination: 0.218 m). These measurements cover
the selected anatomical anchors and contact intervals; they are not a claim of
zero mesh intersection throughout every animation. The eight Ahmed contact poses
were also rendered and visually inspected in the isolated fixture.

Current contact, Default Stab, roster playback and campaign concealment validation:
[contact and physical concealment](../Docs/TakedownAndConcealmentFixes.md).
