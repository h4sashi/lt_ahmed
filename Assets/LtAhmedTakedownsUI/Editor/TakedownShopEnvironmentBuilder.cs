using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace SixPathStudios.TakedownsUI.Editor
{
    // A small, editable set made entirely from the project's existing game assets.
    public static class TakedownShopEnvironmentBuilder
    {
        const string Output = "Assets/LtAhmedTakedownsUI/Resources";
        const string Battle = "Assets/PolygonBattleRoyale/Prefabs/";
        const string Military = "Assets/PolygonMilitary/Prefabs/";
        public static Material Material(string name, string shader, Color color)
        {
            string path = Output + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader)) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .08f);
            EditorUtility.SetDirty(material);
            return material;
        }
        public static GameObject Build()
        {
            var root = new GameObject("Sunset Outpost");
            try
            {
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = "Outpost concrete apron"; floor.transform.SetParent(root.transform, false);
                floor.transform.localScale = new Vector3(110, .2f, 110); floor.transform.localPosition = Vector3.down * .1f;
                Object.DestroyImmediate(floor.GetComponent<Collider>());
                var concrete = Material("Outpost Concrete", "Universal Render Pipeline/Lit", new Color(.70f, .62f, .51f));
                var concreteSource = AssetDatabase.LoadAssetAtPath<Material>("Assets/UnityTechnologies/ParticlePack/Shared/Environment/Materials/ConcreteFloor.mat");
                concrete.SetTexture("_BaseMap", concreteSource.GetTexture("_MainTex"));
                concrete.SetTexture("_BumpMap", concreteSource.GetTexture("_BumpMap"));
                concrete.SetTextureScale("_BaseMap", new Vector2(22, 22));
                concrete.SetTextureScale("_BumpMap", new Vector2(22, 22));
                concrete.SetFloat("_BumpScale", .35f); concrete.EnableKeyword("_NORMALMAP");
                floor.GetComponent<MeshRenderer>().sharedMaterial = concrete;
                Prop(root, Battle + "Props/SM_Prop_Container_01.prefab", "Left cargo container", -6.5f, 9, 2.8f, 10);
                Prop(root, Battle + "Props/SM_Prop_Container_01.prefab", "Right cargo container", 6.2f, 8, 3.1f, 100);
                Prop(root, Battle + "Props/SM_Prop_Container_Small_01.prefab", "Stacked cargo", 6.2f, 8, 2.2f, 100, 3.1f);
                Prop(root, Battle + "Props/SM_Prop_GuardTower_01.prefab", "Distant guard tower", -9, 18, 8, 20);
                Prop(root, Battle + "Props/SM_Prop_WireFence_01.prefab", "Perimeter fence", -1, 15, 2.6f, 90);
                Prop(root, Battle + "Props/SM_Prop_Crate_Large_01.prefab", "Left storage crates", -4.4f, 2.7f, 1.1f, 16);
                Prop(root, Battle + "Props/SM_Prop_Crate_01.prefab", "Right storage crate", 4.2f, 1.8f, .85f, -12);
                Prop(root, Battle + "Props/SM_Prop_Pallet_Loaded_01.prefab", "Cargo pallets", -7.5f, 8, 1.5f, 5);
                Prop(root, Military + "Props/SM_Prop_Light_Portable_01.prefab", "Outpost floodlight", -5, 11, 4.5f, 0);
                Prop(root, Battle + "Generic/SM_Generic_Tree_03.prefab", "Left tree silhouette", -16, 29, 12, 35);
                Prop(root, Battle + "Generic/SM_Generic_Tree_04.prefab", "Right tree silhouette", 13, 25, 10, 70);
                Prop(root, Battle + "Generic/SM_Generic_Mountains_Soft_01.prefab", "Distant hills", 0, 115, 9, 0);
                Prop(root, Military + "Environment/SM_Env_Rock_04.prefab", "Perimeter rocks", 10, 18, 1.4f, 65);
                Prop(root, Military + "Generic/SM_Generic_Small_Rocks_01.prefab", "Apron edge rubble", -3.8f, 1.5f, .12f, 15);
                Light(root, "Amber sunset key", new Vector3(-5, 6, -4), new Vector3(0, .6f, 0), new Color(1, .66f, .36f), 105, true);
                Light(root, "Soft sky fill", new Vector3(3, 4, 6), Vector3.up, new Color(.72f, .79f, 1), 65, false);
                Light(root, "Warm outpost wash", Position(-3, 8, 5), Position(0, 8, 0), new Color(1, .55f, .25f), 180, false);
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 30;
                return PrefabUtility.SaveAsPrefabAsset(root, Output + "/TakedownPreviewOutpost.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }
        static Vector3 Position(float horizontal, float depth, float height = 0)
        {
            var orientation = Quaternion.Euler(0, 35, 0);
            return orientation * new Vector3(-horizontal, 0, -depth) + Vector3.up * height;
        }
        static void Prop(GameObject root, string path, string name, float horizontal, float depth, float height, float yaw, float elevation = 0)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null) throw new InvalidOperationException("Missing outpost asset: " + path);
            var prop = (GameObject)PrefabUtility.InstantiatePrefab(source);
            PrefabUtility.UnpackPrefabInstance(prop, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            prop.name = name; prop.transform.SetParent(root.transform, false);
            foreach (var component in prop.GetComponentsInChildren<Component>(true))
                if (component != null && !(component is Transform) && !(component is Renderer) && !(component is MeshFilter) && !(component is LODGroup)) Object.DestroyImmediate(component);
            foreach (var group in prop.GetComponentsInChildren<LODGroup>(true)) group.ForceLOD(0);
            prop.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0, yaw + 35, 0));
            Bounds bounds = Bounds(prop);
            prop.transform.localScale *= height / Mathf.Max(.01f, bounds.size.y);
            bounds = Bounds(prop);
            prop.transform.localPosition = Position(horizontal, depth, elevation) - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            foreach (var renderer in prop.GetComponentsInChildren<Renderer>())
            {
                renderer.shadowCastingMode = ShadowCastingMode.On; renderer.receiveShadows = true;
                renderer.lightmapIndex = -1;
            }
        }
        static Bounds Bounds(GameObject prop)
        {
            bool first = true; var bounds = new Bounds();
            foreach (var renderer in prop.GetComponentsInChildren<Renderer>())
            {
                if (first) { bounds = renderer.bounds; first = false; } else bounds.Encapsulate(renderer.bounds);
            }
            return bounds;
        }
        static void Light(GameObject root, string name, Vector3 position, Vector3 target, Color color, float intensity, bool shadows)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(root.transform, false); light.transform.localPosition = position;
            light.transform.localRotation = Quaternion.LookRotation(target - position);
            light.type = LightType.Spot; light.spotAngle = 115; light.innerSpotAngle = 75;
            light.range = 60; light.color = color; light.intensity = intensity; light.cullingMask = 1 << 30;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.GetUniversalAdditionalLightData().usePipelineSettings = false;
            light.shadowBias = .025f; light.shadowNormalBias = .08f; light.shadowCustomResolution = 1024;
        }
    }
}
