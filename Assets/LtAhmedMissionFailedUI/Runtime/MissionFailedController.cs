using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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
        private Rect lastSafe;
        private Vector2Int lastSize;
        public bool IsShown => shown;
        void Awake() {
            retry.onClick.AddListener(Retry); mainMenu.onClick.AddListener(MainMenu);
            SetVisible(false); ApplySafeArea();
        }
        void Update() { if (lastSafe != Screen.safeArea || lastSize.x != Screen.width || lastSize.y != Screen.height) ApplySafeArea(); }
        void ApplySafeArea() {
            if (!safeArea || Screen.width == 0 || Screen.height == 0) return;
            lastSafe = Screen.safeArea; lastSize = new Vector2Int(Screen.width, Screen.height);
            safeArea.anchorMin = new Vector2(lastSafe.xMin / Screen.width, lastSafe.yMin / Screen.height);
            safeArea.anchorMax = new Vector2(lastSafe.xMax / Screen.width, lastSafe.yMax / Screen.height);
            safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
        }
        void SetVisible(bool visible) {
            overlay.alpha = visible ? 1 : 0; overlay.interactable = visible; overlay.blocksRaycasts = visible;
        }
        // Call only after the authoritative mission system commits a terminal failure.
        public bool Show(FailureData data) {
            if (shown || data == null) return false;
            shown = true; pending = false;
            missionName.text = string.IsNullOrWhiteSpace(data.missionName) ? "CURRENT OPERATION" : data.missionName;
            reason.text = string.IsNullOrWhiteSpace(data.reason) ? "Operation failed." : data.reason;
            thumbnail.sprite = data.thumbnail; thumbnail.enabled = data.thumbnail != null;
            for (int i=0; i<reportLines.Length; i++) {
                bool has = data.report != null && i < data.report.Length && !string.IsNullOrWhiteSpace(data.report[i]);
                reportLines[i].transform.parent.gameObject.SetActive(has);
                if (has) reportLines[i].text = data.report[i];
            }
            status.text = ""; retry.interactable = mainMenu.interactable = true;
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
        void Request(bool isRetry) {
            if (!shown || pending || !overlay.interactable) return;
            pending=true; retry.interactable=mainMenu.interactable=false; status.text="LOADING...";
            try {
                if (useSceneManagerFallback) {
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
            if (!shown) return; pending=false; retry.interactable=mainMenu.interactable=true; status.text=message;
        }
        // Only call when abandoning/resetting the terminal mission state, never to resume a dead player.
        public void ResetOverlay() {
            if (fade != null) { StopCoroutine(fade); fade=null; }
            if (shown) { if (gameplayHud) gameplayHud.SetActive(hudWasActive); if (failureBlur) failureBlur.SetActive(blurWasActive); }
            shown=pending=false; SetVisible(false);
        }
        void OnDestroy() { if (retry) retry.onClick.RemoveListener(Retry); if (mainMenu) mainMenu.onClick.RemoveListener(MainMenu); }
    }
}
