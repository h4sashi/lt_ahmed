using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

public static class TakedownLegacyEventValidation
{
    // Also covers old custom controllers/previews still playing the original clip.
    public static void RunThenConcealment()
    {
        int count = 0; string failure = null;
        Application.LogCallback capture = (message, stack, type) => {
            if (message.Contains("Stab") && message.Contains("no receiver")) failure = message;
        };
        Application.logMessageReceived += capture;
        try
        {
            foreach (string path in Directory.GetFiles("Assets/Prefabs/PlayableCharacters", "*.prefab"))
            {
                var root = new GameObject("Event validation player");
                try
                {
                    var agent = root.AddComponent<NavMeshAgent>(); agent.enabled = false;
                    var player = root.AddComponent<PlayerScript>(); player.enabled = false;
                    var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), root.transform, false);
                    var animator = model.GetComponentInChildren<Animator>();
                    player.SetCharacterAnimator(animator);
                    animator.fireEvents = true; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    animator.Play("Base Layer.Stabbing",0,0); animator.Update(0); animator.Update(.3f);
                    if (animator.GetComponent<PlayerAnimationEvents>() == null || failure != null) throw new Exception(failure ?? "No child event relay");
                    count++;
                }
                finally { Object.DestroyImmediate(root); }
            }
            File.WriteAllText("/private/tmp/lt-ahmed-legacy-stab-events.txt", "PASS: original Stab animation event on all " + count + " selectable character Animators.\n");
        }
        finally { Application.logMessageReceived -= capture; }
        EvidenceConcealmentValidation.Run();
    }
}
