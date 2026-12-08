using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Shared by the UI builders and the migration, so rebuilding a screen keeps its font family.
public static class BarlowTypographyFonts
{
    public static TMP_FontAsset Get(string weight)
    {
        foreach (string folder in new[] { "Assets/LtAhmedTakedownsUI/Resources/", "Assets/LtAhmedPauseUI/Generated/", "Assets/Typography/Fonts/" })
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(folder + "BarlowCondensed-" + weight + " SDF.asset");
            if (font != null) return font;
        }
        string sourcePath = "Assets/Sprites/All New/Desktop Fonts/Barlow Condensed/BarlowCondensed-" + weight + ".ttf";
        var source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
        if (source == null) throw new InvalidOperationException("Missing Barlow Condensed " + weight);
        Directory.CreateDirectory("Assets/Typography/Fonts");
        var created = TMP_FontAsset.CreateFontAsset(source);
        created.name = "BarlowCondensed-" + weight + " SDF";
        AssetDatabase.CreateAsset(created, "Assets/Typography/Fonts/" + created.name + ".asset");
        AssetDatabase.AddObjectToAsset(created.material, created);
        foreach (var atlas in created.atlasTextures) AssetDatabase.AddObjectToAsset(atlas, created);
        created.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,!?&:;'-/()$%+*=<>[]\"@#_–—…•");
        EditorUtility.SetDirty(created);
        return created;
    }

    public static string Weight(string name)
    {
        string n = name.ToLowerInvariant();
        bool italic = n.Contains("italic") || n.Contains("oblique") || n.Contains("_ital");
        if (n.Contains("black")) return italic ? "BlackItalic" : "Black";
        if (n.Contains("extrabold") || n.Contains("heavy") || n.Contains("army") || n.Contains("gunplay") || n.Contains("action comic") || n.Contains("condbold")) return italic ? "ExtraBoldItalic" : "ExtraBold";
        if (n.Contains("semibold")) return italic ? "SemiBoldItalic" : "SemiBold";
        if (n.Contains("bold") || n.Contains("bld") || n.Contains("anton") || n.Contains("orbitron")) return italic ? "BoldItalic" : "Bold";
        return italic ? "MediumItalic" : "Medium";
    }

    public static bool IsCondensed(string name) => name.Replace(" ", "").StartsWith("BarlowCondensed", StringComparison.OrdinalIgnoreCase);
    public static bool IsIcon(string name) => name.IndexOf("icon", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("awesome", StringComparison.OrdinalIgnoreCase) >= 0;
}

[InitializeOnLoad]
public static class BarlowTypographySetup
{
    const string Request = "Library/BarlowTypography-Install.request";
    const string Report = "Logs/barlow-typography-install.txt";
    static readonly Regex Reference = new Regex(@"\{fileID: (-?\d+), guid: ([a-f0-9]{32}),\s*type: (\d+)\}");
    static readonly Dictionary<string, string> replacements = new Dictionary<string, string>();
    static readonly Dictionary<Texture, TMP_FontAsset> oldAtlases = new Dictionary<Texture, TMP_FontAsset>();
    static readonly Dictionary<TMP_FontAsset, TMP_FontAsset> fonts = new Dictionary<TMP_FontAsset, TMP_FontAsset>();
    static readonly StringBuilder log = new StringBuilder();
    static BarlowTypographySetup() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try { Install(); }
        catch (Exception error) { Directory.CreateDirectory("Logs"); File.WriteAllText(Report, "FAIL: " + error + "\n" + log); Debug.LogException(error); }
    }
    static string Key(Object asset)
    {
        if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long id)) throw new InvalidOperationException("Unsaved typography asset: " + asset);
        return guid + ":" + id;
    }
    static string Ref(Object asset)
    {
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long id);
        return "{fileID: " + id + ", guid: " + guid + ", type: " + (asset is Font ? 3 : 2) + "}";
    }
    static TMP_FontAsset ConvertFont(TMP_FontAsset source)
    {
        if (source == null || BarlowTypographyFonts.IsCondensed(source.name) || BarlowTypographyFonts.IsIcon(source.name)) return source;
        if (fonts.TryGetValue(source, out var target)) return target;
        target = BarlowTypographyFonts.Get(BarlowTypographyFonts.Weight(source.name));
        fonts.Add(source, target); replacements[Key(source)] = Ref(target);
        foreach (var atlas in source.atlasTextures) if (atlas != null) oldAtlases[atlas] = source;
        log.AppendLine(source.name + " -> " + target.name);
        return target;
    }
    static Material ConvertMaterial(Material source, TMP_FontAsset target)
    {
        if (replacements.TryGetValue(Key(source), out _)) return source;
        // Retain authored face, outline and shadow effects while binding the new glyph atlas.
        string suffix = Key(source).Replace(':', '_');
        string path = "Assets/Typography/Materials/" + target.name + "_" + suffix + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(source) { name = target.name + " - " + source.name };
            material.mainTexture = target.material.mainTexture;
            foreach (string property in new[] { "_TextureWidth", "_TextureHeight", "_GradientScale", "_WeightNormal", "_WeightBold" })
                if (material.HasProperty(property) && target.material.HasProperty(property)) material.SetFloat(property, target.material.GetFloat(property));
            AssetDatabase.CreateAsset(material, path);
        }
        replacements[Key(source)] = Ref(material);
        return material;
    }
    public static string[] GameAssets()
    {
        var scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes", "Assets/ZDomain/Scenes" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
        var assets = new HashSet<string>(AssetDatabase.GetDependencies(scenes, true).Where(p => p.EndsWith(".unity") || p.EndsWith(".prefab")));
        foreach (string folder in AssetDatabase.GetSubFolders("Assets").Where(p => p.StartsWith("Assets/LtAhmed", StringComparison.Ordinal)).Concat(new[] { "Assets/Prefabs", "Assets/Resources" }))
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder })) assets.Add(AssetDatabase.GUIDToAssetPath(guid));
        return assets.OrderBy(p => p).ToArray();
    }
    [MenuItem("Tools/Lt. Ahmed/UI/Use Barlow Condensed Throughout Game")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Install typography outside Play mode.");
        replacements.Clear(); oldAtlases.Clear(); fonts.Clear(); log.Clear();
        Directory.CreateDirectory("Assets/Typography/Materials");
        var paths = GameAssets();
        var texts = paths.ToDictionary(p => p, File.ReadAllText);
        var referencedPaths = texts.Values.SelectMany(t => Reference.Matches(t).Cast<Match>()).Select(m => m.Groups[2].Value).Distinct().Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".asset") || p.EndsWith(".mat") || p.EndsWith(".ttf") || p.EndsWith(".otf")).ToArray();
        var fontPaths = new HashSet<string>(AssetDatabase.FindAssets("t:TMP_FontAsset").Select(AssetDatabase.GUIDToAssetPath));
        var objects = referencedPaths.Where(p => fontPaths.Contains(p) || p.EndsWith(".ttf") || p.EndsWith(".otf") ||
            (p.EndsWith(".mat") && File.ReadAllText(p).Contains("_GradientScale:"))).SelectMany(AssetDatabase.LoadAllAssetsAtPath).ToArray();
        foreach (var font in objects.OfType<TMP_FontAsset>()) ConvertFont(font);
        foreach (var material in objects.OfType<Material>())
            if (material.HasProperty("_MainTex") && material.GetTexture("_MainTex") != null && oldAtlases.TryGetValue(material.GetTexture("_MainTex"), out var source)) ConvertMaterial(material, fonts[source]);
        foreach (var source in objects.OfType<Font>())
        {
            if (BarlowTypographyFonts.IsCondensed(source.name) || BarlowTypographyFonts.IsIcon(source.name)) continue;
            var target = BarlowTypographyFonts.Get(BarlowTypographyFonts.Weight(source.name));
            replacements[Key(source)] = Ref(target.sourceFontFile);
        }
        replacements["0000000000000000e000000000000000:12800000"] = Ref(BarlowTypographyFonts.Get("Medium").sourceFontFile);
        int changed = 0, refs = 0;
        foreach (var pair in texts)
        {
            string migrated = Reference.Replace(pair.Value, match =>
            {
                if (!replacements.TryGetValue(match.Groups[2].Value + ":" + match.Groups[1].Value, out string value)) return match.Value;
                refs++; return value;
            });
            if (migrated == pair.Value) continue;
            File.WriteAllText(pair.Key, migrated); changed++;
        }
        // New runtime TMP labels and generated scene signage inherit the same family.
        var settings = new SerializedObject(TMP_Settings.instance);
        var defaultFont = settings.FindProperty("m_defaultFontAsset");
        var previousDefault = defaultFont.objectReferenceValue as TMP_FontAsset;
        defaultFont.objectReferenceValue = BarlowTypographyFonts.Get("Medium");
        var fallbacks = settings.FindProperty("m_fallbackFontAssets");
        if (previousDefault != null && !BarlowTypographyFonts.IsCondensed(previousDefault.name) &&
            !Enumerable.Range(0, fallbacks.arraySize).Any(i => fallbacks.GetArrayElementAtIndex(i).objectReferenceValue == previousDefault))
        {
            fallbacks.InsertArrayElementAtIndex(fallbacks.arraySize);
            fallbacks.GetArrayElementAtIndex(fallbacks.arraySize - 1).objectReferenceValue = previousDefault; // Symbols absent from Barlow only.
        }
        settings.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Directory.CreateDirectory("Logs");
        File.WriteAllText(Report, "PASS: " + changed + " game assets updated; " + refs + " font/material references converted.\nAudited " + paths.Length + " game scene/prefab dependencies.\n" + log);
        fonts.Clear(); oldAtlases.Clear(); replacements.Clear();
        var activeScene = SceneManager.GetActiveScene();
        if (SceneManager.sceneCount == 1 && !activeScene.isDirty && !string.IsNullOrEmpty(activeScene.path))
            EditorSceneManager.OpenScene(activeScene.path); // Refresh the clean editing scene as well as the assets on disk.
    }
}
