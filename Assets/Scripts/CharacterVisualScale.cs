using UnityEngine;

// Ahmed's standing mesh height, in actor-root units. Imported renderer
// bounds include animation padding and are not a reliable character height.
public static class CharacterVisualScale
{
    public const float Height = 1.65f;
    // Presentation uses one standing-mesh target, regardless of avatar proportions.
    public const float PreviewHeight = 2.1f;
    // Older mission actors use a 1.8 root; newer Ahmed actors bake that scale
    // into their collider/model and use a unit root. Their bodies must match.
    public const float GameplayHeight = Height * 1.8f;

    public static bool FitStanding(Transform visual, Animator animator, Renderer[] renderers, float height, float floor)
    {
        // Compare the bodies in the same pose: the player's gameplay idle is
        // crouched, whereas an enemy's locomotion idle stands upright.
        EnemyModelReplacement.SetNeutralPose(animator);
        bool measured = CharacterActivator.TryGetVisibleBounds(renderers, out Bounds bounds) && bounds.size.y > .001f;
        if (measured) visual.localScale *= height / bounds.size.y;
        animator.Rebind();
        animator.Update(0f);
        if (measured && CharacterActivator.TryGetVisibleBounds(renderers, out bounds))
            visual.position += Vector3.up * (floor - bounds.min.y);
        return measured;
    }

    public static bool Fit(Transform visual, Renderer[] renderers, float height, float floor)
    {
        if (!CharacterActivator.TryGetVisibleBounds(renderers, out Bounds bounds) || bounds.size.y < .001f)
            return false;
        visual.localScale *= height / bounds.size.y;
        if (CharacterActivator.TryGetVisibleBounds(renderers, out bounds))
            visual.position += Vector3.up * (floor - bounds.min.y);
        return true;
    }
}
