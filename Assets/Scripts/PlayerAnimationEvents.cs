using UnityEngine;

// Animation events are delivered to the Animator's GameObject, not its parent.
[DisallowMultipleComponent]
public sealed class PlayerAnimationEvents : MonoBehaviour
{
    PlayerScript player;
    public void Initialize(PlayerScript owner) => player = owner;
    public void Stab()
    {
        if (player == null) player = GetComponentInParent<PlayerScript>();
        if (player != null) player.Stab();
    }
}
