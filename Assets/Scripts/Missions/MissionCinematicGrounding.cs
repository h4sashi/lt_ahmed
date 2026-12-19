using System.Collections.Generic;
using UnityEngine;

namespace LtAhmed.Missions
{
    // Used only while a replacement cutscene actor is being staged. Reuse the
    // bake buffer and vertex storage across frames, including on non-readable imports.
    public sealed class MissionCinematicGrounding : MonoBehaviour
    {
        Animator actor;
        SkinnedMeshRenderer[] skins;
        Mesh baked;
        readonly List<Vector3> vertices=new List<Vector3>();

        public void Initialize(Animator animator,SkinnedMeshRenderer[] renderers)
        {
            actor=animator;skins=renderers;
            if(baked==null)baked=new Mesh {name="Cinematic grounding buffer",hideFlags=HideFlags.HideAndDontSave};
        }
        public void Ground(float floor)
        {
            if(actor==null || baked==null || skins==null)return;
            float bottom=float.PositiveInfinity;
            foreach(var skin in skins)
            {
                if(skin==null || !skin.enabled || !skin.gameObject.activeInHierarchy || skin.sharedMesh==null)continue;
                skin.BakeMesh(baked,false);
                baked.GetVertices(vertices);
                var matrix=skin.localToWorldMatrix;
                foreach(var vertex in vertices)bottom=Mathf.Min(bottom,matrix.MultiplyPoint3x4(vertex).y);
            }
            if(!float.IsInfinity(bottom))actor.transform.position+=Vector3.up*(floor-bottom);
        }
        void OnDestroy()
        {
            if(baked==null)return;
            if(Application.isPlaying)Destroy(baked);else DestroyImmediate(baked);
        }
    }
}
