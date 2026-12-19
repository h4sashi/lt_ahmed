using UnityEngine;
using UnityEngine.UI;

namespace LtAhmed.Missions
{
    // Scene opt-in binding for the existing HUD artwork. Canvas visibility remains owned
    // by the cinematic/pause/mission UI; this component only presents health.
    public sealed class MissionHealthDisplay : MonoBehaviour
    {
        public PlayerHealth playerHealth;
        public Image fill;

        void OnEnable()=>Refresh();
        void LateUpdate()=>Refresh();
        void Refresh()
        {
            if(playerHealth!=null&&fill!=null)
                fill.fillAmount=Mathf.Clamp01(playerHealth.health/Mathf.Max(1,playerHealth.maxHealth));
        }
    }
}
