using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using static UnityEngine.Mathf;

public static class Biomes
{
    const string root="Assets/Frost/";
    static Material Mat(string key) => AssetDatabase.LoadAssetAtPath<Material>(root+"Materials/"+key+".mat");
    static void Make(string key, string hex, bool unlit=false)
    {
        var m=Mat(key);
        if(!m)
        {
            m=new Material(Shader.Find("Universal Render Pipeline/"+(unlit?"Unlit":"Lit")));
            AssetDatabase.CreateAsset(m,root+"Materials/"+key+".mat");
        }
        ColorUtility.TryParseHtmlString("#"+hex,out var c);
        m.color=c;
        if(!unlit) m.SetFloat("_Smoothness",.09f);
        EditorUtility.SetDirty(m);
    }

    public static void Apply(GameObject player)
    {
        foreach(string entry in "Meadow:839f46 Clover:729440 Hay:b5b755 Moss:65753c Bough:367646 Bud:508949 Gravel:a5916d Loam:926341 Trail:c09b69 Stream:227787 Foam:4babb0 Ford:5caaa0 Lichen:97a475 Leaf:476b2a Petal:fff1c8".Split(' '))
        {
            var a=entry.Split(':'); Make(a[0],a[1]);
        }
        Make("Flurry","eefaff",true);
        player.AddComponent<NorthWeather>().snow=Mat("Flurry");
        var ground=GameObject.Find("Snowfields and frozen river");
        var mf=ground.GetComponent<MeshFilter>();
        var source=mf.sharedMesh;
        var mesh=Object.Instantiate(source);
        var verts=mesh.vertices;
        var names=new[]{"Snow","Drift","River","Floe","Shallows","Ice","Meadow","Clover","Hay","Moss","Gravel","Loam","Trail","Stream","Foam","Ford","Lichen"};
        var groups=names.Select(_=>new List<int>()).ToArray();
        for(int s=0;s<6;s++)
        {
            var tris=source.GetTriangles(s);
            for(int i=0;i<tris.Length;i+=3)
            {
                var p=(verts[tris[i]]+verts[tris[i+1]]+verts[tris[i+2]])/3;
                float depth=NorthWeather.SnowDepth(p);
                float noise=PerlinNoise(p.x*.22f+70,p.z*.22f+50);
                float trail=Abs(p.x+2+4*Sin(p.z*.17f));
                float camp=Sqrt(p.x*p.x+p.z*p.z);
                int t=s;
                if(depth<0)
                {
                    if(s>=2 && s<=4) t=s+11;
                    else if(s==5) t=10;
                    else if(depth>-3 && noise>.57f) t=1;
                    else if(depth>-5) t=noise>.45f?16:9;
                    else if(camp<2.8f+noise || trail<.54f+noise || (p.x>0 && Abs(p.z)<.62f+noise)) t=noise>.6f?11:12;
                    else if(camp<3.6f+noise || trail<1.6f || noise>.72f) t=8;
                    else t=s==1 ? 7:noise<.29f ? 9:6;
                }
                groups[t].Add(tris[i]); groups[t].Add(tris[i+1]); groups[t].Add(tris[i+2]);
            }
        }
        mesh.name="Valley and northern pass";
        mesh.subMeshCount=names.Length;
        for(int i=0;i<names.Length;i++) mesh.SetTriangles(groups[i],i);
        const string path=root+"Valley.asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing) {EditorUtility.CopySerialized(mesh,existing); mesh=existing;}
        else AssetDatabase.CreateAsset(mesh,path);
        mf.sharedMesh=mesh;
        ground.GetComponent<MeshCollider>().sharedMesh=mesh;
        ground.GetComponent<Renderer>().sharedMaterials=names.Select(Mat).ToArray();
        ground.name="Green valley and northern pass";
        var mats=new[]{"Bough","Bud","Moss","Granite","Leaf","Hay","Loam","Iron","Petal","Gold"}.ToDictionary(n=>n,Mat);
        foreach(string group in new[]{"Conifers","Outcrops","Meadow grass","Footbridge","Tracks in snow"})
        {
            var parent=GameObject.Find(group);
            foreach(var r in parent.GetComponentsInChildren<MeshRenderer>())
            {
                var p=r.transform.position;
                if(NorthWeather.SnowDepth(p)>=0) continue;
                var slots=r.sharedMaterials;
                for(int j=0;j<slots.Length;j++)
                {
                    string key=slots[j].name;
                    if(group=="Conifers" && (key=="Snow" || key=="Ice"))
                        slots[j]=mats[key=="Ice" || p.x%3>1?"Bough":"Bud"];
                    if(group=="Outcrops" && (key=="Snow" || key=="Ice"))
                        slots[j]=mats[key=="Snow" && p.x%2>0?"Moss":"Granite"];
                    if(group=="Meadow grass") slots[j]=mats[key=="Gold"?"Leaf":"Hay"];
                    if(group=="Tracks in snow") slots[j]=mats["Loam"];
                    if(group=="Footbridge" && key=="Snow") { slots[j]=mats["Iron"];r.name="Post cap"; }
                }
                r.sharedMaterials=slots;
                if(PrefabUtility.IsPartOfPrefabInstance(r)) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            if(group=="Tracks in snow") parent.name="Footprints";
        }
        var flowers=new GameObject("Wildflowers").transform;
        var flower=AssetDatabase.LoadAssetAtPath<GameObject>(root+"Models/Yarrow.fbx");
        var rng=new System.Random(58);
        var terrain=ground.GetComponent<MeshCollider>();
        for(int i=0;i<740;i++)
        {
            float x=(float)(rng.NextDouble()-.5)*(i<90?25:130);
            float z=(float)(rng.NextDouble()-.5)*(i<90?20:95)- (i<90?0:19);
            if(x*x+z*z<18 || NorthWeather.SnowDepth(new Vector3(x,0,z))>-6 || Abs(x+2+4*Sin(z*.17f))<1.7f || x>0 && Abs(z)<1.9f) continue;
            if(!terrain.Raycast(new Ray(new Vector3(x,10,z),Vector3.down),out var hit,20) || hit.point.y<-.05f) continue;
            var go=(GameObject)PrefabUtility.InstantiatePrefab(flower,flowers);
            go.transform.position=hit.point;
            go.transform.rotation=Quaternion.Euler(0,i*137,0);
            go.transform.localScale=Vector3.one*(.58f+.54f*(float)rng.NextDouble());
            var r=go.GetComponentInChildren<MeshRenderer>();
            r.sharedMaterials=r.sharedMaterials.Select(m=>mats[m.name=="Tunic"?"Leaf":m.name=="Cream"?"Petal":"Gold"]).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
    }
}
