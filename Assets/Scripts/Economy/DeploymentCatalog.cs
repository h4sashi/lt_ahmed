using UnityEngine;

namespace SleepySailor.Economy
{
    /// <summary>Shared Shop art and stable gameplay models for mission preparation in any scene.</summary>
    [CreateAssetMenu(menuName = "Lt Ahmed/Deployment Presentation")]
    public sealed class DeploymentCatalog : ScriptableObject
    {
        public const string ResourcePath = "DeploymentCatalog";
        public PlayableCharacterCatalog characters;
        public WeaponDetails[] weapons;
        public GameObject environment;
        public Material sky;
        public RuntimeAnimatorController idle;
        public Sprite primaryButton, secondaryButton, tabActive, tabInactive, card, cardSelected, panel, lockIcon, checkIcon, defaultStabArt, chokeArt;
    }
}
