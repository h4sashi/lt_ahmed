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
`Library/PairedTakedownGraphUpgrade-v6.txt`.

## Configure takedowns

- **Enable Paired Takedowns** is the master switch. Off uses the original stab/death.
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

The list is checked against each target's controller before random selection.
Disabled entries, missing states, and unreachable alignment positions are
excluded. If no pair is usable, the original stab/death runs. The chosen pair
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
