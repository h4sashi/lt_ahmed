using System;
using UnityEngine;

// How likely a takedown is to fail against one particular enemy.
[Serializable]
public sealed class TakedownResistance
{
    public enum Mode { UseSharedChance, NeverFails, AlwaysFails, CustomChance }

    [Tooltip("Use Shared Chance follows Fail Chance on the SecondaryTakedowns asset.")]
    public Mode mode;
    [Tooltip("0 never fails, 1 fails every time.")]
    [Range(0f, 1f)] public float chance = 0.5f;
}
