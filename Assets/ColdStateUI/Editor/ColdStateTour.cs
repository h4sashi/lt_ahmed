using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using LtAhmed.Missions;
using LtAhmed.Progression;
using SixPathStudios.ControlsUI;
using SixPathStudios.SettingsUI;
using SixPathStudios.TakedownsUI;
using SleepySailor.Economy;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SleepySailor.ColdStateUI.EditorTools
{
    /// <summary>Walks through the redesigned screens in Play mode, saves a picture of each and lists small buttons and cut words.</summary>
    [InitializeOnLoad]
    public static class ColdStateTour
    {
        const string Key = "ColdStateTour", Request = "Library/ColdState/Tour.request", Folder = "Logs/cold-state/tour", Report = Folder + "/tour.txt";
        static readonly StringBuilder lines = new StringBuilder();
        static Stack<IEnumerator> steps; static double deadline; static int problems;

        static ColdStateTour()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredEditMode || SessionState.GetString(Key, "") == "") return;
                EditorSceneManager.playModeStartScene = null; steps = null; SessionState.SetString(Key, "");
                PlayModeWindow.SetCustomRenderingResolution((uint)SessionState.GetInt(Key + ".w", 1920), (uint)SessionState.GetInt(Key + ".h", 1080), "Restored Game view");
                EditorSettings.unityRemoteDevice = SessionState.GetString(Key + ".remote", "None");
            };
        }
        [MenuItem("Tools/Cold State/4. Tour the Menu in Play Mode")] static void Menu() { Directory.CreateDirectory("Library/ColdState"); File.WriteAllText(Request, "menu"); }
        [MenuItem("Tools/Cold State/5. Tour the Mission HUD in Play Mode")] static void Hud() { Directory.CreateDirectory("Library/ColdState"); File.WriteAllText(Request, "hud"); }

        static void Tick()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(Request) && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                string what = File.ReadAllText(Request).Trim(); File.Delete(Request); Directory.CreateDirectory(Folder);
                string scene = "Assets/Scenes/" + (what.StartsWith("hud") ? (what.Length > 4 ? what.Substring(4) : "LARYNX LABYRINTH") : what.StartsWith("login") ? "Login_Screen" : "Game_Menu") + ".unity";
                PlayModeWindow.GetRenderingResolution(out uint w, out uint h); SessionState.SetInt(Key + ".w", (int)w); SessionState.SetInt(Key + ".h", (int)h);
                SessionState.SetString(Key + ".remote", EditorSettings.unityRemoteDevice); EditorSettings.unityRemoteDevice = "None";
                SessionState.SetString(Key, what); SessionState.SetBool(Key + ".done", false);
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(scene); EditorApplication.isPlaying = true; return;
            }
            string now = SessionState.GetString(Key, ""); if (now == "" || !EditorApplication.isPlaying || SessionState.GetBool(Key + ".done", false)) return;
            Application.runInBackground = true; EditorApplication.QueuePlayerLoopUpdate();
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Repaint();
            if (steps != null) return;
            lines.Clear(); problems = 0; lines.AppendLine(now + " " + DateTime.Now.ToString("s")); Application.logMessageReceived += Logged;
            deadline = EditorApplication.timeSinceStartup + 170; steps = new Stack<IEnumerator>();
            steps.Push(now.StartsWith("icons") ? IconTour() : now.StartsWith("hud") ? HudTour() : now.StartsWith("fire") ? FireTour() : now.StartsWith("login") ? LoginTour() : MenuTour());
            var host = new GameObject("Cold State Tour"); Object.DontDestroyOnLoad(host); host.AddComponent<ControlLayoutValidationDriver>().run = Step;
        }
        static void Logged(string text, string stack, LogType type)
        {
            if (type == LogType.Warning || type == LogType.Log) return;
            problems++; if (problems < 25) lines.AppendLine("CONSOLE " + type + ": " + text.Split('\n')[0] + " @ " + (stack ?? "").Split('\n').FirstOrDefault(line => line.Contains("Assets/")));
        }
        static void Step()
        {
            if (steps == null || SessionState.GetBool(Key + ".done", false)) return;
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new Exception("The tour ran out of time.");
                while (steps.Count > 0)
                {
                    if (!steps.Peek().MoveNext()) { steps.Pop(); continue; }
                    if (steps.Peek().Current is IEnumerator inner) { steps.Push(inner); continue; }
                    return;
                }
                End("DONE");
            }
            catch (Exception error) { End("STOPPED " + error); }
        }
        static void End(string result)
        {
            Application.logMessageReceived -= Logged; SessionState.SetBool(Key + ".done", true);
            lines.AppendLine(result); File.WriteAllText(Report, lines.ToString()); EditorApplication.isPlaying = false;
        }

        // ---------------------------------------------------------------- helpers

        static IEnumerator Wait(float seconds) { double end = EditorApplication.timeSinceStartup + seconds; int frames = 0; while (EditorApplication.timeSinceStartup < end || frames++ < 3) yield return null; }
        static IEnumerator Until(Func<bool> ready, float most, string what)
        {
            double end = EditorApplication.timeSinceStartup + most;
            while (!ready()) { if (EditorApplication.timeSinceStartup > end) { problems++; lines.AppendLine("TIMEOUT " + what); yield break; } yield return null; }
        }
        /// <summary>A size at the end of the request, such as "menu 1920x1080", tours that shape. Its pictures get the size in their names.</summary>
        static void Size()
        {
            string last = SessionState.GetString(Key, "").Split(' ').Last(); var parts = last.Split('x'); suffix = "";
            if (parts.Length == 2 && uint.TryParse(parts[0], out uint w) && uint.TryParse(parts[1], out uint h)) { suffix = "-" + last; PlayModeWindow.SetCustomRenderingResolution(w, h, "Cold State " + last); }
            else PlayModeWindow.SetCustomRenderingResolution(1688, 780, "Cold State");
        }
        static string suffix = "";
        static IEnumerator Shot(string name)
        {
            name += suffix;
            Audit(name); string file = Folder + "/" + name + ".png"; if (File.Exists(file)) File.Delete(file);
            ScreenCapture.CaptureScreenshot(file); double end = EditorApplication.timeSinceStartup + 6; while (!File.Exists(file) && EditorApplication.timeSinceStartup < end) yield return null;
            lines.AppendLine((File.Exists(file) ? "shot " : "NO PICTURE ") + name); yield return null;
        }
        static bool Seen(Graphic item)
        {
            if (!item.isActiveAndEnabled || item.color.a < .05f || item.canvas == null || !item.canvas.isActiveAndEnabled) return false;
            for (Transform at = item.transform; at != null; at = at.parent) if (at.TryGetComponent(out CanvasGroup group) && group.enabled && group.alpha < .05f) return false;
            var screen = new Rect(0, 0, Screen.width, Screen.height); return screen.Overlaps(Area(item.rectTransform, item.canvas));
        }
        static Rect Area(RectTransform rect, Canvas canvas)
        {
            var corners = new Vector3[4]; rect.GetWorldCorners(corners); var camera = canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(camera, corners[0]), b = RectTransformUtility.WorldToScreenPoint(camera, corners[2]); return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }
        /// <summary>Tap targets under 88 and words that do not fit, in design units.</summary>
        static void Audit(string page)
        {
            float unit = Screen.height / ColdTheme.Reference.y;
            foreach (var button in Object.FindObjectsByType<Selectable>(FindObjectsSortMode.None))
            {
                if (!button.IsInteractable()) continue;
                var parts = button.GetComponentsInChildren<Graphic>().Where(item => item.raycastTarget && Seen(item) && item.GetComponentInParent<Selectable>() == button).ToArray(); if (parts.Length == 0) continue;
                float w = 0, h = 0;
                foreach (var part in parts) { var area = Area(part.rectTransform, part.canvas); var more = part.raycastPadding * part.rectTransform.lossyScale.x; w = Mathf.Max(w, (area.width - more.x - more.z) / unit); h = Mathf.Max(h, (area.height - more.y - more.w) / unit); }
                var frame = button.GetComponentInParent<ColdFrame>(); if (frame != null) { float own = unit / frame.transform.lossyScale.x; w *= own; h *= own; }
                if (w < 87 || h < 87) lines.AppendLine("  " + page + ": small target " + PathOf(button.transform) + " " + w.ToString("F0") + "x" + h.ToString("F0"));
            }
            foreach (var text in Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None))
                if (Seen(text) && !string.IsNullOrWhiteSpace(text.text) && (text.isTextTruncated || text.isTextOverflowing)) lines.AppendLine("  " + page + ": words do not fit " + PathOf(text.transform) + " \"" + text.text + "\"");
        }
        static string PathOf(Transform item) { string path = item.name; for (int i = 0; i < 3 && item.parent != null; i++) { item = item.parent; path = item.name + "/" + path; } return path; }
        static bool Press(string name, Transform under = null)
        {
            var button = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(item => item.name == name && item.IsInteractable() && (under == null || item.transform.IsChildOf(under)));
            if (button == null) { problems++; lines.AppendLine("MISSING BUTTON " + name); return false; }
            button.onClick.Invoke(); return true;
        }

        // ---------------------------------------------------------------- the tours

        static IEnumerator LoginTour()
        {
            Size(); yield return Wait(4); yield return Shot("01-login");
        }

        /// <summary>The campfire at eight moments, to see that everybody moves and nobody bends the wrong way.</summary>
        /// <summary>Keeps the campfire's own picture as the still behind the menu. Only at the design shape.</summary>
        static void SaveStill()
        {
            var view = Object.FindFirstObjectByType<ColdBackdrop>(); if (view == null || !(view.live.texture is RenderTexture drawn) || Mathf.Abs(drawn.width / (float)drawn.height - 1688f / 780) > .01f) return;
            var before = RenderTexture.active; var pixels = new Texture2D(drawn.width, drawn.height, TextureFormat.RGB24, false);
            RenderTexture.active = drawn; pixels.ReadPixels(new Rect(0, 0, drawn.width, drawn.height), 0, 0); RenderTexture.active = before;
            File.WriteAllBytes(ColdScreenBuilder.Root + ColdKitBuilder.LiveCampfire, pixels.EncodeToJPG(92)); Object.Destroy(pixels); lines.AppendLine("still saved " + drawn.width + "x" + drawn.height);
        }
        static IEnumerator FireTour()
        {
            Size(); yield return Until(() => Object.FindFirstObjectByType<ColdGathering>() != null, 25, "campfire"); yield return Wait(1.5f); SaveStill();
            for (int i = 0; i < 8; i++) { yield return Shot("fire-" + i); var group = Object.FindFirstObjectByType<ColdGathering>(); if (group != null) lines.AppendLine("talking: " + (group.Speaker < 0 ? "nobody" : group.people[group.Speaker].body.name)); yield return Wait(1.7f); }
        }

        static IEnumerator MenuTour()
        {
            Size();
            NewMenuManager menu = null; yield return Until(() => (menu = Object.FindFirstObjectByType<NewMenuManager>()) != null, 20, "menu"); if (menu == null) yield break;
            yield return Wait(5); lines.AppendLine("page " + menu.CurrentPage + ", account window open " + PlayerIdentityView.BlocksMenuActions); yield return Shot("02-main-menu");
            IEnumerator Go(string action)
            {
                menu.OnAction(action); yield return null; yield return Until(() => !menu.IsTransitioning, 10, action); yield return Wait(1.6f);
                lines.AppendLine(action + " -> " + menu.CurrentPage);
            }
            yield return Go("Missions"); yield return Shot("03-missions"); yield return Go("Back");
            yield return Go("Character"); yield return Shot("18-character"); yield return Go("Back");
            yield return Go("ShopBundles"); yield return Shot("19-shop-bundles"); Object.FindFirstObjectByType<SixPathStudios.BundlesUI.BundleShopView>().SelectBundle(2); yield return Wait(1); yield return Shot("19-shop-bundles-last");
            yield return Go("Shop"); yield return Shot("20-shop-takedowns");
            yield return Go("ShopWeapons"); yield return Shot("21-shop-weapons"); yield return Go("Back"); lines.AppendLine("after shop back: " + menu.CurrentPage);
            yield return Go("Rewards"); yield return Shot("22-daily-rewards"); yield return Go("Back");
            yield return Go("Settings"); var settings = Object.FindFirstObjectByType<SettingsAudioView>();
            if (settings != null)
            {
                yield return Shot("25-settings-audio"); settings.RequestControls(); yield return Wait(.6f); yield return Shot("26-settings-controls");
                settings.RequestGraphics(); yield return Wait(.6f); yield return Shot("27-settings-graphics");
            }
            yield return Go("Back"); bool closed = false; float scale = Time.timeScale;
            MissionLoadoutScreen.Show(CampaignProgressionManager.Catalog.Ordered.First().scenePath, () => closed = true); yield return Wait(2.5f);
            var deploy = Object.FindFirstObjectByType<MissionLoadoutScreen>(); yield return Shot("04-deploy");
            foreach (var page in new[] { ("OPERATIVE", "05-deploy-operative"), ("WEAPON", "06-deploy-weapon"), ("TAKEDOWNS", "07-deploy-takedowns") })
            {
                if (!Press(page.Item1, deploy.transform)) continue; yield return Wait(1.8f); yield return Shot(page.Item2); Press("BACK", deploy.transform); yield return Wait(.3f);
            }
            var loading = typeof(MissionLoadoutScreen).GetMethod("LoadingScreen", BindingFlags.Instance | BindingFlags.NonPublic); var parts = new object[2]; var cover = (GameObject)loading.Invoke(deploy, parts);
            ((RectTransform)parts[0]).localScale = new Vector3(.62f, 1, 1); ((RawImage)parts[1]).color = new Color(1, 1, 1, .38f); yield return Wait(.4f); yield return Shot("08-loading"); Object.Destroy(cover);
            deploy.GetComponentsInChildren<CanvasGroup>().First().alpha = 1; Press("BACK", deploy.transform); yield return Wait(.4f);
            lines.AppendLine("deploy closed " + closed + ", time restored " + (Time.timeScale == scale) + ", 3D scenes left " + Object.FindObjectsByType<ColdStage>(FindObjectsSortMode.None).Length);
            PlayModeWindow.SetCustomRenderingResolution(1024, 768, "Cold State tablet"); yield return Wait(.8f); yield return Shot("tablet-main-menu");
        }

        // Draws the wheel's two-tone figures from the paired animations, at three moments to choose from.
        static IEnumerator IconTour()
        {
            Size(); yield return Wait(2);
            var page = new GameObject("Icons", typeof(Canvas)); page.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; page.GetComponent<Canvas>().sortingOrder = 32000;
            var lane = ColdLane.Build(page.transform); var shop = Resources.Load<GameObject>("LtAhmedTakedownShop").GetComponent<TakedownShopPreview>();
            var moves = page.AddComponent<TakedownShopPreview>(); moves.attackerPrefab = shop.attackerPrefab; moves.victimPrefab = shop.victimPrefab; moves.Initialize(lane);
            Material Flat(string color) { var made = new Material(Shader.Find("Universal Render Pipeline/Unlit")); made.SetColor("_BaseColor", ColdTheme.Hex(color)); return made; }
            var front = Flat("#F5F0E4"); var back = Flat("#A79E8D"); const int size = 256; var target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; var pixels = new Texture2D(size, size, TextureFormat.RGBA32, false); Directory.CreateDirectory(Folder + "/moves");
            foreach (var move in Resources.Load<TakedownShopCatalog>("TakedownShopCatalog").packs.SelectMany(pack => pack.moves).GroupBy(item => item.animatorId).Select(group => group.First()))
            {
                moves.Show(move); yield return null; var pair = GameObject.Find("Takedown Pair").transform;
                for (int who = 0; who < 2; who++) foreach (var part in pair.GetChild(who).GetComponentsInChildren<Renderer>()) part.sharedMaterials = Enumerable.Repeat(who == 0 ? front : back, part.sharedMaterials.Length).ToArray();
                var stage = lane.Stage; var eye = new GameObject("Icon Camera").AddComponent<Camera>(); eye.transform.SetParent(pair.parent.parent, false); eye.enabled = false; eye.cullingMask = ColdStage.Mask; eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = Color.clear; eye.orthographic = true; eye.allowHDR = false; eye.targetTexture = target;
                foreach (var part in stage.GetComponentsInChildren<Renderer>(true)) if (!part.transform.IsChildOf(pair)) part.enabled = false;
                foreach (float moment in new[] { .25f, .4f, .55f, .7f })
                {
                    moves.Seek(moment); yield return null; Vector3 centre = pair.parent.position + Vector3.up; float half = 1.7f;
                    for (int pass = 0; pass < 2; pass++)
                    {
                        eye.transform.position = centre + Vector3.forward * 8; eye.transform.rotation = Quaternion.LookRotation(Vector3.back); eye.orthographicSize = half; bool fog = RenderSettings.fog; RenderSettings.fog = false; eye.Render(); RenderSettings.fog = fog;
                        RenderTexture.active = target; pixels.ReadPixels(new Rect(0, 0, size, size), 0, 0); pixels.Apply(); RenderTexture.active = null; if (pass == 1) break;
                        var dots = pixels.GetPixels32(); int x0 = size, x1 = 0, y0 = size, y1 = 0; for (int i = 0; i < dots.Length; i++) if (dots[i].a > 40) { x0 = Mathf.Min(x0, i % size); x1 = Mathf.Max(x1, i % size); y0 = Mathf.Min(y0, i / size); y1 = Mathf.Max(y1, i / size); }
                        if (x1 < x0) break; float dot = half * 2 / size; centre += Vector3.left * (((x0 + x1) * .5f - size * .5f) * dot) + Vector3.up * (((y0 + y1) * .5f - size * .5f) * dot); half = Mathf.Max(x1 - x0, y1 - y0) * .5f * dot * 1.06f;
                    }
                    File.WriteAllBytes(Folder + "/moves/" + move.animatorId + "-" + Mathf.RoundToInt(moment * 100) + ".png", pixels.EncodeToPNG());
                }
                Object.Destroy(eye.gameObject); lines.AppendLine("drew " + move.animatorId + " " + move.title);
            }
        }

        static IEnumerator HudTour()
        {
            Size();
            PlayerScript player = null; yield return Until(() => (player = Object.FindFirstObjectByType<PlayerScript>()) != null, 30, "player"); if (player == null) yield break;
            // The opening conversation is skipped the way a player would.
            yield return Until(() => { foreach (var film in Object.FindObjectsByType<MissionCinematicController>(FindObjectsSortMode.None)) film.Skip(); return player.CanUseTakedownControls; }, 25, "controls"); yield return Wait(3); yield return Shot("09-hud");
            var guard = Object.FindObjectsByType<NPCController>(FindObjectsSortMode.None).Where(item => item.isActiveAndEnabled).OrderBy(item => Vector3.Distance(item.transform.position, player.transform.position)).FirstOrDefault(); if (guard == null) { lines.AppendLine("no guard"); yield break; }
            var agent = player.GetComponent<NavMeshAgent>(); var wheel = Object.FindFirstObjectByType<TakedownRadialWheel>(); var mind = guard.GetComponent<NavMeshAgent>();
            // Steps up behind the guard until the button lights up.
            yield return Until(() =>
            {
                if (mind != null && mind.isOnNavMesh) mind.isStopped = true;
                if (NavMesh.SamplePosition(guard.transform.position - guard.transform.forward * .95f, out var hit, 1.2f, NavMesh.AllAreas) && Vector3.Distance(hit.position, player.transform.position) > .25f) agent.Warp(hit.position);
                player.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(guard.transform.position - player.transform.position, Vector3.up)); return wheel != null && wheel.IsTakedownReady;
            }, 8, "takedown ready"); yield return Wait(.15f);
            lines.AppendLine("takedown ready " + (wheel != null && wheel.IsTakedownReady)); yield return Shot("10-takedown-ready");
            if (wheel != null)
            {
                var data = new PointerEventData(EventSystem.current) { pointerId = 77, button = PointerEventData.InputButton.Left, position = RectTransformUtility.WorldToScreenPoint(null, wheel.transform.position) };
                wheel.OnPointerDown(data); yield return Wait(1.6f); lines.AppendLine("wheel open " + wheel.IsOpen); yield return Shot("11-takedown-wheel"); wheel.Cancel(); yield return Wait(.5f);
            }
            var secondary = Resources.FindObjectsOfTypeAll<SecondaryTakedowns>().FirstOrDefault() ?? AssetDatabase.FindAssets("t:SecondaryTakedowns").Select(id => AssetDatabase.LoadAssetAtPath<SecondaryTakedowns>(AssetDatabase.GUIDToAssetPath(id))).FirstOrDefault();
            if (secondary != null)
            {
                var moves = (IReadOnlyList<SecondaryTakedowns.Move>)typeof(SecondaryTakedowns).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Select(field => field.GetValue(secondary)).First(value => value is IReadOnlyList<SecondaryTakedowns.Move>);
                var prompt = TakedownHoldPrompt.Create(secondary, moves); for (int i = 0; i < 20; i++) { prompt.Show(.6f, .55f); yield return null; }
                lines.AppendLine("secondary choices " + prompt.OptionCount); Audit("12-secondary-takedown"); string file = Folder + "/12-secondary-takedown.png"; if (File.Exists(file)) File.Delete(file); ScreenCapture.CaptureScreenshot(file);
                for (int i = 0; i < 8; i++) { prompt.Show(.6f, .55f); yield return null; } Object.Destroy(prompt.gameObject);
            }
            guard.enabled = true; player.GetComponent<PlayerHealth>().TakeDamage(35); yield return null; var alarm = GuardAlertCoordinator.For(guard);
            alarm.Report(guard, new GuardIncident(987654, GuardEvidence.Body, guard.transform.position)); yield return Wait(1.6f); yield return Shot("13-body-found");
            var pause = Object.FindFirstObjectByType<PauseScript>(); var hud = GameObject.Find("PauseButton"); if (hud != null && hud.TryGetComponent(out Button open)) { open.onClick.Invoke(); yield return Wait(1); yield return Shot("14-pause"); } else lines.AppendLine("no pause button");
        }
    }
}
