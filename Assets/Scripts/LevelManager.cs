using UnityEngine;

// Retained for serialized scene bindings. Entry/activation never grants progress.
public class LevelManager : MonoBehaviour
{
    public void CompleteLevel()
    {
        // Only a verified scene terminal callback can authorize MissionComplete.
        var manager = GameManager.ForScene(gameObject.scene);
        if (manager != null) manager.MissionComplete();
    }
}
