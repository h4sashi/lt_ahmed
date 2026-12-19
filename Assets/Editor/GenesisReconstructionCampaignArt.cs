using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public static partial class GenesisReconstruction
{
    static void CampaignSurfaceDetail(Transform root)
    {
        var random=new System.Random(284971);var parent=Group("Settled paving / soil wear / leaf litter",root);
        var vertices=Enumerable.Range(0,5).Select(_=>new List<Vector3>()).ToArray();var triangles=Enumerable.Range(0,5).Select(_=>new List<int>()).ToArray();
        const float step=2.35f;
        // Small original irregular pavement facets share the unchanged foundation collider.
        // Meshes are batched by palette rather than instantiating individual stones.
        for(float x=-31.8f;x<31;x+=step)for(float z=-87.8f;z<19;z+=step){
            var center=new Vector3(x+step*.5f,.012f,z+step*.5f);
            if(Wings.Any(w=>center.x>w.x-.1f&&center.x<w.x+w.w+.1f&&center.z>w.z-.1f&&center.z<w.z+w.d+.1f))continue;
            int band=random.Next(5);var vs=vertices[band];var ts=triangles[band];int n=vs.Count;vs.Add(center);
            var corners=new[]{new Vector3(x+.06f,.012f,z+.07f),new Vector3(x+step-.07f,.012f,z+.05f),new Vector3(x+step-.04f,.012f,z+step-.08f),new Vector3(x+.07f,.012f,z+step-.04f)};
            for(int j=0;j<4;j++){corners[j]+=new Vector3(((float)random.NextDouble()-.5f)*.4f,0,((float)random.NextDouble()-.5f)*.4f);vs.Add(corners[j]);}
            for(int j=0;j<4;j++)ts.AddRange(new[]{n,n+1+(j+1)%4,n+1+j});
        }
        for(int i=0;i<5;i++){
            float tint=.31f+i*.018f;
            MeshObject("Batched weathered paving / "+i,parent,SaveMesh("GenesisWeatheredPaving"+i,vertices[i],triangles[i]),CampaignMaterial("Weathered paving "+i,new Color(tint*.93f,tint*.98f,tint)));
        }
        var leaf=new List<Vector3>();var index=new List<int>();
        for(int i=0;i<2400;i++){
            float x=-35+(float)random.NextDouble()*70,z=-91+(float)random.NextDouble()*114;
            // Wind leaves collect in wall eddies and at the valley edge rather than carpet rooms.
            if(Wings.Any(w=>x>w.x+1&&x<w.x+w.w-1&&z>w.z+1&&z<w.z+w.d-1))continue;
            if(Mathf.Abs(x)<24&&i%4!=0)continue;
            var point=new Vector3(x,.034f,z);var axis=new Vector3((float)random.NextDouble()-.5f,0,(float)random.NextDouble()-.5f).normalized*(.08f+(float)random.NextDouble()*.15f);
            var cross=Vector3.Cross(axis,Vector3.up)*.4f;int n=leaf.Count;leaf.Add(point-axis);leaf.Add(point+cross);leaf.Add(point+axis);leaf.Add(point-cross);index.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
        MeshObject("Batched windblown leaf litter / noncolliding",parent,SaveMesh("GenesisLeafLitter",leaf,index),CampaignMaterial("Dry ochre leaf litter",new Color(.43f,.34f,.16f)));
        // Flattened existing terrain patches show worn dirt where people cut between entries.
        foreach(var p in new[]{new Vector3(0,0,-6),new Vector3(0,0,-15),new Vector3(2,0,-25),new Vector3(1,0,-38),new Vector3(-9,0,-43),new Vector3(22,0,-43),new Vector3(29,0,-53),new Vector3(-29,0,-57)}){
            var patch=Fit("SM_Env_Ground_Round_02",parent,p+Vector3.up*.015f,new Vector3(3.5f,.012f,5.4f),random.Next(30)-15,false);
            foreach(var r in patch.GetComponentsInChildren<Renderer>())r.sharedMaterial=CampaignMaterial("Worn path soil",new Color(.28f,.26f,.2f));
        }
        // The reference uses deciduous canopies near the post; the distant tree line may vary.
        var forest=root.GetComponentsInChildren<Transform>().Single(t=>t.name=="Olive woodland / brush / dry grass");
        for(int i=0;i<42;i++){
            float x=-66+i%14*10+(float)random.NextDouble()*4,z=i<14?-103:i<28?31:-117;
            if(z>20&&Mathf.Abs(x)<25)continue;
            float y=MountainHeight(x,z);
            Fit(i%7==0?"SM_Generic_TreeDead_01":"SM_Env_Tree_Round_03",forest,new Vector3(x,y+4.8f,z),new Vector3(8+i%3,9+i%4,8+i%3),i*71%360,false);
            Fit("SM_Env_Bush_Large_02",forest,new Vector3(x+2,y+.8f,z+2),new Vector3(4,2,4),i*53%360,false);
        }
        foreach(var p in new[]{new Vector3(-42,0,-72),new Vector3(46,0,-35),new Vector3(43,0,6)}){
            float y=MountainHeight(p.x,p.z);Fit("SM_Bld_Ruins_03",root,p+Vector3.up*(y+2.7f),new Vector3(8,5.4f,6),22,false);
        }
        // Fill the blank exterior margin with brush, rock chips and grass at human scale.
        for(int i=0;i<110;i++){
            float x=(i%2==0?-1:1)*(34+(float)random.NextDouble()*7),z=-94+(float)random.NextDouble()*118;
            if(z>18&&Mathf.Abs(x)<25)continue;
            Fit(i%4==0?"SM_Env_Rock_02":"SM_Env_Bush_Large_02",root,new Vector3(x,MountainHeight(x,z)+.55f,z),new Vector3(2+i%3,1.3f,2+i%2),random.Next(360),false);
        }
    }
}
