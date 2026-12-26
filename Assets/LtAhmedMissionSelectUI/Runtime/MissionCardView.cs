using SleepySailor.ColdStateUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LtAhmed.MissionSelectUI
{
    /// <summary>One picture in the mission carousel. The selected mission's words and button sit below it, on the page.</summary>
    public sealed class MissionCardView : MonoBehaviour
    {
        [Header("Cold State design")] public ColdArt picture;
        [Header("Optional: a card that carries its own words")]
        public Image art, border, lockIcon; public TMP_Text number, title, objective, state, actionLabel;
        public Button select, deploy; public Sprite normal, selected, locked;

        public static bool Blocked(MissionSelectData d) => d.access == MissionAccess.Locked || d.access == MissionAccess.Unknown;

        public void Render(MissionSelectData d, bool active, bool canLaunch)
        {
            bool blocked = Blocked(d);
            var tint = blocked ? new Color(.34f, .34f, .34f) : active ? Color.white : new Color(.5f, .5f, .5f);
            if (picture != null) { picture.Set(d.thumbnail); picture.enabled = d.thumbnail != null; picture.color = tint; }
            if (art != null) { art.sprite = d.thumbnail; art.enabled = d.thumbnail != null; art.color = tint; }
            if (border != null) border.sprite = active ? selected : blocked ? locked : normal;
            if (lockIcon != null) lockIcon.enabled = blocked;
            if (number != null) number.text = d.levelNumber.ToString("00");
            if (title != null) title.text = d.title;
            if (objective != null) objective.text = d.objective;
            if (state != null) state.text = d.reward;
            if (actionLabel != null) actionLabel.text = d.access == MissionAccess.Completed ? "REPLAY" : "DEPLOY";
            if (deploy != null) { deploy.gameObject.SetActive(active && !blocked); deploy.interactable = canLaunch && !blocked; }
        }
    }
}
