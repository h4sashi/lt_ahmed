using System;
using UnityEngine;

public enum TakedownCameraAngle
{
    Automatic = 0,
    Standard = 1,
    Elevated = 2,
    [InspectorName("Player Top (Zoomed)")] PlayerTop = 3,
    [InspectorName("Player Front")] PlayerFront = 4
}

[Serializable]
public class PairedTakedown
{
    // The free stab uses the authored neck-stab pair, including the victim reaction.
    // Selector 9 is internal; the loadout still exposes Default Stab as id 0.
    public static PairedTakedown DefaultStab => new PairedTakedown {
        displayName = "Default Stab", animatorId = 9,
        attackerState = "Paired_Knife_Stealth_NeckStab_Att",
        victimState = "Paired_Knife_Stealth_NeckStab_Vic", hitText = "Stab!"
    };
    public const string ActiveParameter = "Takedown";
    public const string SelectionParameter = "TakedownId";

    public string displayName;
    [Tooltip("Unique positive Animator selector shared by this pair. Use Sync Takedown Animator Transitions on the Player after adding entries.")]
    [Min(0)] public int animatorId;
    [Tooltip("Include this type in random selection. Enable only this entry to always use this takedown.")]
    public bool enabled = true;
    [Tooltip("Matching Player state: a short name on Base Layer, or a full Animator state path.")]
    public string attackerState;
    [Tooltip("Matching enemy state: a short name on Base Layer, or a full Animator state path.")]
    public string victimState;
    public bool overrideAlignment;
    [Tooltip("Optional attacker position relative to the victim, in world metres.")]
    public Vector3 attackerOffset = new Vector3(0f, 0f, -0.7f);
    [Tooltip("Optional sound played through the Player's Takedown Sfx AudioSource.")]
    public AudioClip sound;
    public string hitText = "Takedown!";
    [Tooltip("Automatic gives Head Stomp an elevated view and other takedowns the standard view. Player Top copies the gameplay view with a small zoom; Player Front faces the actors from ahead.")]
    public TakedownCameraAngle cameraAngle;

    public string AttackerStatePath => StatePathFor(attackerState);
    public string VictimStatePath => StatePathFor(victimState);
    public TakedownCameraAngle ResolvedCameraAngle => cameraAngle != TakedownCameraAngle.Automatic
        ? cameraAngle
        : AttackerStatePath.EndsWith(".Paired_H2H_Stealth_GrabFlipHeadStomp_Att", StringComparison.Ordinal)
            ? TakedownCameraAngle.Elevated : TakedownCameraAngle.Standard;
    public bool UseElevatedCamera => ResolvedCameraAngle == TakedownCameraAngle.Elevated;

    public static void SetAnimatorSelection(Animator animator, bool active, int selection = 0)
    {
        if (animator == null)
            return;
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == SelectionParameter && parameter.type == AnimatorControllerParameterType.Int)
                animator.SetInteger(SelectionParameter, selection);
            else if (parameter.name == ActiveParameter && parameter.type == AnimatorControllerParameterType.Bool)
                animator.SetBool(ActiveParameter, active);
        }
    }

    public static string StatePathFor(string state)
    {
        if (string.IsNullOrWhiteSpace(state))
            return "";
        state = state.Trim();
        return state.Contains(".") ? state : "Base Layer." + state;
    }
}
