using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SleepySailor.ColdStateUI;

namespace LtAhmed.MissionFailedUI {
    public sealed class MissionFailedController : MonoBehaviour {
        [Serializable] public sealed class FailureData {
            public string missionName;
            public Sprite thumbnail;
            public string reason;
            public string[] report;
        }
        public CanvasGroup overlay;
        public RectTransform safeArea;
        [Tooltip("The four below are optional: the current design shows only the reason.")]
        public TMP_Text missionName, reason, status;
        public TMP_Text[] reportLines;
        public Image thumbnail;
        public Button retry, mainMenu;
        [Tooltip("Optional dedicated post-processing volume object; never assign the camera or gameplay root.")]
        public GameObject failureBlur;
        [Tooltip("Optional HUD root, not a parent of this controller.")]
        public GameObject gameplayHud;
        public UnityEvent onFailure = new UnityEvent();
        public UnityEvent onRetryRequested = new UnityEvent();
        public UnityEvent onMainMenuRequested = new UnityEvent();
        public bool useSceneManagerFallback;
        public string mainMenuScene;
        public float fadeSeconds = .22f;
        public bool reducedMotion;
        private bool shown, pending, blurWasActive, hudWasActive;
        private Coroutine fade;
        public bool IsShown => shown;
        public Button loadout;
        public Button Loadout => loadout;
        UnityAction loadoutRequested;
        public void AddLoadout(UnityAction request) {
            loadoutRequested = request;
            Link(retry, null, loadout, null, null); Link(loadout, retry, null, null, mainMenu); Link(mainMenu, retry, null, loadout, null);
        }
        void ChangeLoadout() => Request(false, loadoutRequested ?? (() => NavigationFailed("Loadout unavailable. Try again.")));
        /// <summary>A checkpoint is saved: Continue leads, and Retry steps down beside the other two.</summary>
        public Button AddContinue(string continueLabel, string restartLabel) {
            var lead = Instantiate(retry, retry.transform.parent); lead.name = "Continue"; lead.interactable = true;
            Restyle(lead, continueLabel, 88, 450, 620, 108, 48, true);
            Restyle(retry, restartLabel, 88, 572, 370, 92, 38, false);
            Restyle(loadout, null, 472, 572, 370, 92, 38, false); Restyle(mainMenu, null, 856, 572, 290, 92, 38, false);
            Link(lead, null, retry, null, null); Link(retry, lead, null, null, loadout);
            Link(loadout, lead, null, retry, mainMenu); Link(mainMenu, lead, null, loadout, null);
            return lead;
        }
        static void Restyle(Button button, string words, float x, float y, float width, float height, float size, bool main) {
            ColdTheme.Place((RectTransform)button.transform, x, y, width, height);
            var label = button.transform.Find("Label").GetComponent<TMP_Text>();
            ColdTheme.PaintButton(button.GetComponent<ColdShape>(), label, main);
            if (words != null) label.text = words;
            label.fontSize = size;
            // The text sits 44 units in and centred, whatever plate it is on.
            ColdTheme.Place(label.rectTransform, 44, 0, width - 68, height);
        }
        static void Link(Button button, Button up, Button down, Button left, Button right) {
            button.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right };
        }
        void SetButtons(bool on) { retry.interactable = mainMenu.interactable = on; if (loadout != null) loadout.interactable = on; }
        void Awake() {
            retry.onClick.AddListener(Retry); mainMenu.onClick.AddListener(MainMenu);
            if (loadout) loadout.onClick.AddListener(ChangeLoadout);
            SetVisible(false);
        }
        void SetVisible(bool visible) {
            overlay.alpha = visible ? 1 : 0; overlay.interactable = visible; overlay.blocksRaycasts = visible;
        }
        // Call only after the authoritative mission system commits a terminal failure.
        public bool Show(FailureData data) {
            if (shown || data == null) return false;
            shown = true; pending = false;
            if (missionName) missionName.text = string.IsNullOrWhiteSpace(data.missionName) ? "CURRENT OPERATION" : data.missionName;
            reason.text = string.IsNullOrWhiteSpace(data.reason) ? "Operation failed." : data.reason;
            if (thumbnail) { thumbnail.sprite = data.thumbnail; thumbnail.enabled = data.thumbnail != null; }
            for (int i=0; reportLines != null && i<reportLines.Length; i++) {
                bool has = data.report != null && i < data.report.Length && !string.IsNullOrWhiteSpace(data.report[i]);
                reportLines[i].transform.parent.gameObject.SetActive(has);
                if (has) reportLines[i].text = data.report[i];
            }
            status.text = ""; SetButtons(true);
            if (gameplayHud) { hudWasActive = gameplayHud.activeSelf; gameplayHud.SetActive(false); }
            if (failureBlur) { blurWasActive = failureBlur.activeSelf; failureBlur.SetActive(true); }
            overlay.blocksRaycasts = true; overlay.interactable = false;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            if (fade != null) StopCoroutine(fade);
            if (reducedMotion || fadeSeconds <= 0) FinishShow(); else fade = StartCoroutine(FadeIn());
            onFailure.Invoke(); return true;
        }
        IEnumerator FadeIn() {
            float elapsed=0; overlay.alpha=0;
            while (elapsed < fadeSeconds) { elapsed += Time.unscaledDeltaTime; overlay.alpha=Mathf.Clamp01(elapsed/fadeSeconds); yield return null; }
            FinishShow(); fade=null;
        }
        void FinishShow() { SetVisible(true); if (EventSystem.current) EventSystem.current.SetSelectedGameObject(retry.gameObject); }
        public void Retry() => Request(true);
        public void MainMenu() => Request(false);
        void Request(bool isRetry, UnityAction other = null) {
            if (!shown || pending || !overlay.interactable) return;
            pending=true; SetButtons(false); status.text="Loading";
            try {
                if (other != null) other();
                else if (useSceneManagerFallback) {
                    string path=isRetry ? gameObject.scene.path : mainMenuScene;
                    if (string.IsNullOrEmpty(path) || !Application.CanStreamedLevelBeLoaded(path)) { NavigationFailed("Scene unavailable. Try again."); return; }
                    Time.timeScale=1; if (SceneManager.LoadSceneAsync(path,LoadSceneMode.Single)==null) NavigationFailed("Unable to load scene.");
                } else {
                    // Existing scene/mission manager must call NavigationFailed if it cannot transition.
                    (isRetry ? onRetryRequested : onMainMenuRequested).Invoke();
                }
            } catch (Exception ex) { Debug.LogException(ex,this); NavigationFailed("Unable to continue. Try again."); }
        }
        public void NavigationFailed(string message) {
            if (!shown) return; pending=false; SetButtons(true); status.text=message;
        }
        // Only call when abandoning/resetting the terminal mission state, never to resume a dead player.
        public void ResetOverlay() {
            if (fade != null) { StopCoroutine(fade); fade=null; }
            if (shown) { if (gameplayHud) gameplayHud.SetActive(hudWasActive); if (failureBlur) failureBlur.SetActive(blurWasActive); }
            shown=pending=false; SetVisible(false);
        }
        void OnDestroy() { if (retry) retry.onClick.RemoveListener(Retry); if (mainMenu) mainMenu.onClick.RemoveListener(MainMenu); if (loadout) loadout.onClick.RemoveListener(ChangeLoadout); }
    }
}
