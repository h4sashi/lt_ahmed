using SleepySailor.ColdStateUI;
using UnityEngine;

namespace SleepySailor.Economy
{
    /// <summary>The operative or weapon on the Deploy screen, standing in the container lane. No gameplay behaviours run.</summary>
    public sealed class DeploymentPreview : MonoBehaviour
    {
        DeploymentCatalog catalog;
        public ColdLane Lane { get; private set; }
        public void Initialize(DeploymentCatalog data, ColdLane lane) { catalog = data; Lane = lane; }
        public void Show(GameObject model, bool weapon)
        {
            if (weapon) Lane.ShowWeapon(model); else Lane.ShowOperatives(catalog != null ? catalog.idle : null, model);
        }
        public void Rotate(float degrees) => Lane.Rotate(degrees);
        public void Clear() => Lane.Clear();
    }
}
