# Paired Takedowns

[← Back to the main README](../README.md)

Paired takedowns are configured on the Player's PlayerScript component.

## Controller setup

The controller graph upgrade runs once inside Unity after the editor scripts
compile. It connects the states actually visible in each controller, removes
detached duplicate takedown objects, and saves/reimports both controllers through
Unity's asset database. To run it again, use **Tools > Combat > Repair Paired
Takedown Controllers**. The verification report is saved under
`Library/PairedTakedownGraphUpgrade-v4.txt`.

## Configure takedowns

- **Enable Paired Takedowns** is the master switch. Off uses the original stab/death.
- Each entry in **Takedowns** has its own **Enabled** checkbox. Enable several for
  an equal random choice, or enable just one to use only that type.
- Knife Grab Flip Stab (ID 1), Hand To Hand Grab Flip Head Stomp (ID 2),
  Hand To Hand Reverse DDT (ID 3), and Knife Spin Stab (ID 4) are enabled in GHOSTS & GEARS and configured
  on the Player prefab. Enemies use the matching victim state of the selected pair.
  Reverse DDT pairs `Paired_H2H_Stealth_ReverseDDT_Att` with
  `Paired_H2H_Stealth_ReverseDDT_Vic`; both clips play once.
  Spin Stab pairs `Paired_Knife_Stealth_SpinStab_Att` on the Player with
  `Paired_Knife_Stealth_SpinStab_Vic` on the enemy; both clips play once.
- **Camera Angle** defaults to Automatic: Head Stomp uses a higher, 38-degree
  downward view; Knife Grab Flip Stab retains its original camera angle. Select
  Standard or Elevated to override the view for an individual takedown. The
  TakedownCamera component's Elevated View Angle controls the elevated pitch.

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

## Related documentation

- [Optional break-neck takedown and validation](../Docs/BreakNeckTakedown.md)
