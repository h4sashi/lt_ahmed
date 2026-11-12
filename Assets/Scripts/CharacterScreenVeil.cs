using UnityEngine;
using UnityEngine.UI;

/// <summary>Soft, code-native readability vignette over the outpost artwork.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class CharacterScreenVeil : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float[] x = {0,.25f,.37f,.48f,.66f,.73f,.81f,1};
        float[] alpha = {.68f,.57f,.4f,.08f,.03f,.60f,.86f,.93f};
        Rect rect=rectTransform.rect;
        for(int i=0;i<x.Length;i++)
        {
            float px=rect.xMin+rect.width*x[i];
            var color=new Color(0,0,0,alpha[i]);
            mesh.AddVert(new Vector3(px,rect.yMin),color,Vector2.zero);
            mesh.AddVert(new Vector3(px,rect.yMax),color,Vector2.zero);
            if(i>0){int k=i*2;mesh.AddTriangle(k-2,k-1,k);mesh.AddTriangle(k,k-1,k+1);}
        }
    }
}
