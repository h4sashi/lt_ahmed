using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SleepySailor.Economy
{
    /// <summary>Main-menu night lighting, with local fill for readable product previews.</summary>
    public sealed class MenuPreviewLighting : ScriptableObject
    {
        public Material sky;
        public Color ambient = new Color(.12f, .14f, .18f);
        public Vector3 sunAngles = new Vector3(50, -30, 0);
        public Color sunColor = new Color(.16981131f, .15619436f, .15619436f);
        public float sunIntensity = 2, sunTemperature = 6211;
        public Color fillColor = new Color(.735849f, .735849f, .735849f);
        public float fillIntensity = 26.9f;
        public Color rimColor = new Color(.9622642f, .8324349f, .72169816f);
        public float rimIntensity = 38.02f;
        static MenuPreviewLighting cached;
        public static MenuPreviewLighting Settings => cached != null ? cached : cached = Resources.Load<MenuPreviewLighting>("MenuPreviewLighting");

        public static void Ambient(GameObject root)
        {
            var harmonics = new SphericalHarmonicsL2(); harmonics.AddAmbientLight(Settings.ambient);
            var properties = new MaterialPropertyBlock();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                renderer.GetPropertyBlock(properties);
                properties.CopySHCoefficientArraysFrom(new[] { harmonics });
                renderer.lightProbeUsage = LightProbeUsage.CustomProvided;
                renderer.SetPropertyBlock(properties); properties.Clear();
            }
        }

        public static VolumeProfile Apply(GameObject stage, Camera camera, int mask, int volumeLayer = 30)
        {
            var settings = Settings;
            // Replace the prefab's orange studio lights; leave the live menu and RenderSettings alone.
            foreach (var light in stage.GetComponentsInChildren<Light>(true)) light.enabled = false;
            var rig = new GameObject("Main Menu Preview Lighting"); rig.transform.SetParent(stage.transform, false);
            var sun = Light(rig, "Menu directional key", mask, settings.sunColor, settings.sunIntensity);
            sun.type = LightType.Directional; sun.transform.localRotation = Quaternion.Euler(settings.sunAngles);
            sun.useColorTemperature = true; sun.colorTemperature = settings.sunTemperature;
            sun.shadows = LightShadows.Soft; sun.shadowStrength = .85f; sun.shadowBias = .05f; sun.shadowNormalBias = .15f;
            sun.GetUniversalAdditionalLightData().usePipelineSettings = false;
            var fill = Light(rig, "Menu neutral fill", mask, settings.fillColor, settings.fillIntensity);
            fill.type = LightType.Point; fill.range = 18; fill.transform.localPosition = new Vector3(2, 3, 4);
            fill.shadows = LightShadows.Soft; fill.shadowStrength = .7f; fill.shadowBias = .025f; fill.shadowNormalBias = .08f;
            fill.shadowCustomResolution = 512; fill.GetUniversalAdditionalLightData().usePipelineSettings = false;
            var rim = Light(rig, "Menu warm practical", mask, settings.rimColor, settings.rimIntensity);
            rim.type = LightType.Point; rim.range = 18; rim.transform.localPosition = new Vector3(-3, 3, -2);
            Ambient(stage);
            var skybox = camera.GetComponent<Skybox>() ?? camera.gameObject.AddComponent<Skybox>(); skybox.material = settings.sky;
            camera.clearFlags = CameraClearFlags.Skybox; camera.allowHDR = true;
            var data = camera.GetUniversalAdditionalCameraData(); data.volumeLayerMask = 1 << volumeLayer;
            data.renderPostProcessing = true; data.renderShadows = true; data.requiresDepthTexture = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            var volume = stage.AddComponent<Volume>(); stage.layer = volumeLayer;
            volume.isGlobal = true; volume.priority = 100;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>(); volume.sharedProfile = profile;
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.value = .35f; color.contrast.value = 8; color.saturation.value = -7;
            profile.Add<Tonemapping>(true).mode.value = TonemappingMode.Neutral;
            var bloom = profile.Add<Bloom>(true); bloom.intensity.value = .05f; bloom.threshold.value = 1.2f;
            return profile;
        }
        static Light Light(GameObject root, string name, int mask, Color color, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>(); light.transform.SetParent(root.transform, false);
            light.cullingMask = mask; light.color = color; light.intensity = intensity; light.shadows = LightShadows.None;
            return light;
        }
        public static void Release(VolumeProfile profile)
        {
            if (profile == null) return;
            foreach (var component in profile.components) Destroy(component);
            Destroy(profile);
        }
    }
}
