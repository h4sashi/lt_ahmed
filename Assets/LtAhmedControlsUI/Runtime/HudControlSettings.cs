using System;
using UnityEngine;

namespace SixPathStudios.ControlsUI
{
    public enum HudControl { Joystick, Zoom, Stone }

    // Positions are fractions of the device safe area, shared by all missions.
    public static class HudControlSettings
    {
        public const string SaveKey = "Controls.HudLayout.v1";
        public const float MinScale = .6f, MaxScale = 1.7f;
        [Serializable] public struct Placement
        {
            public bool positioned;
            public Vector2 position;
            public float scale;
        }
        [Serializable] sealed class Data
        {
            public Placement[] controls = new Placement[3];
        }
        static Data data;
        static bool dirty;
        static float saveAt;
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Initialize() { data = null; dirty = false; Changed = null; }

        static Data Current
        {
            get
            {
                if (data != null) return data;
                try { data = JsonUtility.FromJson<Data>(PlayerPrefs.GetString(SaveKey, "")); }
                catch (ArgumentException) { data = null; }
                if (data == null || data.controls == null || data.controls.Length != 3) data = new Data();
                return data;
            }
        }
        static float Finite(float value, float fallback) => float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;
        public static Placement Get(HudControl control)
        {
            var value = Current.controls[(int)control];
            value.scale = Finite(value.scale, 1f);
            value.scale = Mathf.Clamp(value.scale <= 0 ? 1f : value.scale, MinScale, MaxScale);
            value.position = new Vector2(Mathf.Clamp01(Finite(value.position.x, .5f)), Mathf.Clamp01(Finite(value.position.y, .5f)));
            return value;
        }
        public static void Set(HudControl control, Placement value)
        {
            value.scale = Mathf.Clamp(Finite(value.scale, 1f), MinScale, MaxScale);
            value.position = new Vector2(Mathf.Clamp01(Finite(value.position.x, .5f)), Mathf.Clamp01(Finite(value.position.y, .5f)));
            Current.controls[(int)control] = value;
            Commit();
        }
        public static void Reset() { data = new Data(); Commit(); Flush(true); }
        static void Commit()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Current));
            dirty = true; saveAt = Time.realtimeSinceStartup + .4f;
            Changed?.Invoke();
        }
        public static void Flush(bool force = false)
        {
            if (!dirty || (!force && Time.realtimeSinceStartup < saveAt)) return;
            PlayerPrefs.Save(); dirty = false;
        }
        public static Vector2 DefaultPosition(HudControl control) => control == HudControl.Joystick
            ? new Vector2(.097f, .195f) : control == HudControl.Zoom ? new Vector2(.916f, .382f) : new Vector2(.814f, .141f);
    }
}
