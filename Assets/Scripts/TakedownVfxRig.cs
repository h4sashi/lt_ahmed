using UnityEngine;
using UnityEngine.Rendering;

// The reusable effects of the secondary takedowns. TakedownVfx makes one per scene and plays it.
// Built by SecondaryTakedownSetup; looks can be tuned on the prefab.
public sealed class TakedownVfxRig : MonoBehaviour
{
    [Tooltip("Lies flat on the floor, so bodies cover it instead of being cut by it.")]
    public ParticleSystem floorDust;
    [Tooltip("Upright puffs, for hits on clothing and a few wisps round a fall.")]
    public ParticleSystem dust;
    public ParticleSystem chips;
    public TrailRenderer[] trails;
    [Tooltip("The slow-motion look: vignette and slightly cool, washed-out colour.")]
    public Volume slowLook;
}
