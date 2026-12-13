using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SleepySailor.Studio
{
    [DisallowMultipleComponent]
    public sealed class StudioSplashController : MonoBehaviour
    {
        public enum BackgroundMode { Black, White, Transparent, Custom }
        [Header("References")]
        [SerializeField] Animator animator;
        [SerializeField] RectTransform motion;
        [SerializeField] Image background;
        [Header("Appearance")]
        public BackgroundMode backgroundMode = BackgroundMode.Black;
        public Color customBackground = Color.black;
        [Min(0.01f)] public float logoScale = 0.5f;
        [Header("Playback")]
        public bool playOnAwake = true;
        public bool allowSkip = false;
        [Header("Optional scene transition")]
        [Tooltip("Scene name or full project-relative scene path. Empty means no automatic transition.")]
        public string nextScene = "";
        public bool preloadNextScene = true;
        [Header("Events")]
        public UnityEvent onCompleted = new UnityEvent();
        bool running, skipRequested;
        AsyncOperation pendingLoad;
        Coroutine playback;
        public bool IsPlaying => running;
        public const float Duration = 4.5f;

        // Called by the installer; references remain serialized in the prefab.
        public void Configure(Animator target, RectTransform container, Image backdrop)
        { animator = target; motion = container; background = backdrop; ApplyAppearance(); }

        void Awake()
        {
            ApplyAppearance();
            if (animator != null) { animator.updateMode = AnimatorUpdateMode.UnscaledTime; animator.enabled = false; }
        }
        void Start() { if (playOnAwake && !running) Play(); }
        void OnValidate() { logoScale = Mathf.Max(0.01f, logoScale); }

        public void ApplyAppearance()
        {
            if (motion != null)
            {
                motion.anchorMin = motion.anchorMax = motion.pivot = Vector2.one * 0.5f;
                motion.anchoredPosition = Vector2.zero;
                motion.localScale = Vector3.one * Mathf.Max(0.01f, logoScale);
            }
            if (background == null) return;
            background.enabled = backgroundMode != BackgroundMode.Transparent;
            background.color = backgroundMode == BackgroundMode.White ? Color.white :
                backgroundMode == BackgroundMode.Custom ? customBackground : Color.black;
        }

        public void Play()
        {
            if (!isActiveAndEnabled || running || pendingLoad != null) return;
            if (animator == null || animator.runtimeAnimatorController == null)
            { Debug.LogError("Sleepy Sailor: missing Animator or controller.", this); return; }
            ApplyAppearance();
            running = true;
            skipRequested = false;
            playback = StartCoroutine(Run());
        }

        public void Skip() { if (allowSkip && running) skipRequested = true; }

        IEnumerator Run()
        {
            // Let Start callbacks finish, then discard the following frame's
            // startup-sized unscaled delta before enabling animation and its watchdog.
            yield return null;
            yield return null;

            string destination = nextScene == null ? "" : nextScene.Trim();
            bool load = destination.Length > 0;
            if (load && (!Application.CanStreamedLevelBeLoaded(destination) ||
                SceneManager.GetActiveScene().path == destination || SceneManager.GetActiveScene().name == destination))
            { Debug.LogWarning("Sleepy Sailor: invalid or current destination; animation only: " + destination, this); load = false; }
            animator.enabled = true;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.speed = 1f;
            animator.Rebind();
            animator.Play("Base Layer.Intro", 0, 0f);
            animator.Update(0f);
            if (load && preloadNextScene) BeginLoad(destination, false);
            float deadline = Time.realtimeSinceStartup + Duration + 2f;
            yield return null;
            while (!skipRequested && Time.realtimeSinceStartup < deadline)
            {
                if (animator.GetCurrentAnimatorStateInfo(0).IsName("Intro") &&
                    animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f) break;
                yield return null;
            }
            // Settle on the exact final pose, including after an optional skip.
            animator.Play("Base Layer.Intro", 0, 1f);
            animator.Update(0f);
            animator.speed = 0f; // Keep the final pose visible without looping.
            running = false;
            playback = null;
            if (load)
            {
                if (pendingLoad != null) pendingLoad.allowSceneActivation = true;
                else BeginLoad(destination, true);
            }
            onCompleted?.Invoke();
        }

        void BeginLoad(string destination, bool activate)
        {
            try
            {
                pendingLoad = SceneManager.LoadSceneAsync(destination, LoadSceneMode.Single);
                if (pendingLoad != null) pendingLoad.allowSceneActivation = activate;
                else Debug.LogWarning("Sleepy Sailor: scene load did not start.", this);
            }
            catch (Exception ex) { Debug.LogWarning("Sleepy Sailor: scene load failed: " + ex.Message, this); }
        }

        void OnDisable()
        {
            if (playback != null) StopCoroutine(playback);
            playback = null;
            running = false;
            // Unity cannot cancel a queued scene load. Never leave its activation gate closed.
            if (pendingLoad != null) pendingLoad.allowSceneActivation = true;
            if (animator != null) animator.enabled = false;
        }
    }
}
