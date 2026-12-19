using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class GameplayCameraValidation
{
    const string Request="Library/GameplayCamera-RevertOpen.request";
    static GameplayCameraValidation(){EditorApplication.update+=Poll;}
    static string PathOf(Transform target)=>target.parent==null?target.name:PathOf(target.parent)+"/"+target.name;
    static void Poll()
    {
        if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.isPlaying=false;return;}
        File.Delete(Request);
        int restored=0;
        try
        {
            for(int i=0;i<SceneManager.sceneCount;i++)
            {
                var open=SceneManager.GetSceneAt(i);
                if(!open.isLoaded||EditorSceneManager.IsPreviewScene(open)||!open.path.StartsWith("Assets/Scenes/",StringComparison.Ordinal))continue;
                var targets=open.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<PlayerCameraOrbit>(true)).ToArray();
                if(targets.Length==0)continue;
                var saved=EditorSceneManager.OpenPreviewScene(open.path);
                try
                {
                    var originals=saved.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<PlayerCameraOrbit>(true)).ToArray();
                    foreach(var target in targets)
                    {
                        var original=originals.Single(o=>PathOf(o.transform)==PathOf(target.transform));
                        var from=new SerializedObject(original);var to=new SerializedObject(target);
                        foreach(var field in new[]{"distance","initialFieldOfView","initialPitch","focusHeight"})
                            to.FindProperty(field).floatValue=from.FindProperty(field).floatValue;
                        to.ApplyModifiedProperties();
                        var player=(PlayerScript)to.FindProperty("player").objectReferenceValue;
                        var originalPlayer=(PlayerScript)from.FindProperty("player").objectReferenceValue;
                        var zoom=player!=null?player.GetComponent<CameraZoom>():null;
                        var originalZoom=originalPlayer!=null?originalPlayer.GetComponent<CameraZoom>():null;
                        if(zoom!=null&&originalZoom!=null)
                        {
                            var settings=new SerializedObject(zoom);settings.FindProperty("secondZoom").floatValue=originalZoom.secondZoom;settings.ApplyModifiedProperties();
                        }
                        restored++;
                    }
                }
                finally{EditorSceneManager.ClosePreviewScene(saved);}
            }
            File.WriteAllText("Library/GameplayCamera/RevertOpen.txt","PASS: Restored "+restored+" open gameplay camera(s) from their original saved scene settings; unrelated unsaved changes preserved.\n");
        }
        catch(Exception error){File.WriteAllText("Library/GameplayCamera/RevertOpen.txt","FAIL: "+error);Debug.LogException(error);}
    }
}
