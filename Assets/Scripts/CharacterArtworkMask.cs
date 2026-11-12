using UnityEngine;
using UnityEngine.UI;

/// <summary>Meshes the atlas illustration around its silhouette so neighbouring packed
/// UI pieces never appear inside the rectangular image crop. No bitmap is modified.</summary>
[RequireComponent(typeof(RawImage))]
public class CharacterArtworkMask : BaseMeshEffect
{
    // A loose atlas-space polygon retains the illustration's own antialiased
    // alpha edge while excluding the panels and labels packed alongside it.
    static readonly Vector2[] Outline = {
        new Vector2(10,335),new Vector2(279,335),new Vector2(279,568),
        new Vector2(319,600),new Vector2(319,780),new Vector2(334,810),
        new Vector2(334,942),new Vector2(10,942)
    };

    public override void ModifyMesh(VertexHelper vertices)
    {
        if (!IsActive()) return;
        var image = (RawImage)graphic;
        Rect rect = image.rectTransform.rect;
        Rect crop = new Rect(11,335,322,607);
        vertices.Clear();
        Add(vertices,new Vector2(150,650),image,rect,crop);
        foreach (var point in Outline) Add(vertices,point,image,rect,crop);
        for(int i=0;i<Outline.Length;i++) vertices.AddTriangle(0,i+1,(i+1)%Outline.Length+1);
    }
    static void Add(VertexHelper vertices,Vector2 pixel,RawImage image,Rect rect,Rect crop)
    {
        float x=(pixel.x-crop.x)/crop.width, y=1-(pixel.y-crop.y)/crop.height;
        var position=new Vector3(rect.xMin+x*rect.width,rect.yMin+y*rect.height);
        var uv=new Vector2(image.uvRect.x+x*image.uvRect.width,image.uvRect.y+y*image.uvRect.height);
        vertices.AddVert(position,image.color,uv);
    }
}
