using System;
using UnityEngine;

/// <summary>Humanoid visuals only; mission actors retain their gameplay components.</summary>
public sealed class EnemyModelCatalog : ScriptableObject
{
    public const string ResourcePath = "EnemyModels";

    [Serializable]
    public sealed class Entry
    {
        public string id;
        public GameObject model;
        public Vector3 riflePosition;
        public Quaternion rifleRotation = Quaternion.identity;
        public Vector3 rifleScale = Vector3.one;
    }

    public Entry[] models = Array.Empty<Entry>();
}
