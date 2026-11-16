using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BodyHidingSpot))]
public sealed class BodyHidingSpotEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var spot = (BodyHidingSpot)target;
        if (!spot.HasPlacement)
        {
            EditorGUILayout.HelpBox("Hiding is unavailable until Storage Anchor and Removal Anchor are assigned. " +
                "Storage must be a child of this spot; Removal must be separate from Storage.", MessageType.Warning);
            if (GUILayout.Button("Create Missing Anchors")) CreateMissingAnchors(spot);
        }
        EditorGUILayout.HelpBox("Place Storage Anchor inside the hiding place. Place Removal Anchor on clear, " +
            "reachable ground outside it: Ahmed interacts from this point. Generated positions are starting points; " +
            "check them against the actual cover and NavMesh.", MessageType.Info);
    }

    public static void CreateMissingAnchors(BodyHidingSpot spot)
    {
        var settings = new SerializedObject(spot);
        var storage = settings.FindProperty("storageAnchor");
        var removal = settings.FindProperty("removalAnchor");
        if (storage.objectReferenceValue == null)
            storage.objectReferenceValue = CreateAnchor(spot.transform, "Storage Anchor", Vector3.zero);
        if (removal.objectReferenceValue == null)
            removal.objectReferenceValue = CreateAnchor(spot.transform, "Removal Anchor", Vector3.back * 1.5f);
        settings.ApplyModifiedProperties();
    }

    static Transform CreateAnchor(Transform parent, string name, Vector3 localPosition)
    {
        var anchor = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(anchor, "Create body hiding anchors");
        Undo.SetTransformParent(anchor.transform, parent, "Parent body hiding anchor");
        anchor.transform.localPosition = localPosition;
        anchor.transform.localRotation = Quaternion.identity;
        return anchor.transform;
    }
}
