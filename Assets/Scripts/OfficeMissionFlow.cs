using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Scene-local extraction gate for the redesigned Keyboard Kamikaze office.</summary>
[DisallowMultipleComponent]
public sealed class OfficeMissionFlow : MonoBehaviour
{
    public PlayerScript player;
    public MissionObjective assaultObjective;
    public MissionObjective extractionObjective;
    public GameManager gameManager;
    public Transform extractionPoint;
    public GameObject extractionBeacon;
    public NPCController[] guards;
    [Min(.5f)] public float extractionRadius = 2.2f;
    public bool ExtractionReady { get; private set; }
    public bool Completed { get; private set; }

    public void EnableExtraction()
    {
        if (ExtractionReady || Completed || !GameManager.CanProgressInScene(gameObject.scene)) return;
        // Score events cannot unlock extraction while a living guard remains.
        foreach (var guard in guards)
            if (guard != null && !guard.isDead) return;
        ExtractionReady = true;
        if (extractionBeacon != null) extractionBeacon.SetActive(true);
        if (assaultObjective != null) assaultObjective.gameObject.SetActive(false);
        if (extractionObjective != null) extractionObjective.gameObject.SetActive(true);
    }

    void Update()
    {
        if (Completed || player == null || !player.CanAcceptGameplayInput || Time.timeScale <= 0f) return;
        if (!ExtractionReady) return;
        Vector3 delta = player.transform.position - extractionPoint.position;
        delta.y = 0f;
        if (delta.sqrMagnitude <= extractionRadius * extractionRadius) CompleteExtraction();
    }

    public void CompleteExtraction()
    {
        if (!ExtractionReady || Completed || player == null || !player.CanAcceptGameplayInput || Time.timeScale <= 0f) return;
        Vector3 delta = player.transform.position - extractionPoint.position;
        delta.y = 0f;
        if (delta.sqrMagnitude > extractionRadius * extractionRadius) return;
        Completed = true;
        if (extractionObjective != null) extractionObjective.TaskComplete();
        player.SetCombatPaused(true);
        int index = SceneManager.GetActiveScene().buildIndex;
        // This edited working scene corresponds to the campaign's Keyboard Kamikaze slot.
        if (index < 0) index = SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/KEYBOARD KAMIKAZE.unity");
        if (index >= 0) { PlayerPrefs.SetInt("Level_" + index, 1); PlayerPrefs.Save(); }
        if (gameManager != null) gameManager.MissionComplete();
    }
}
