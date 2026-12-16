using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.Linq;
using static UnityEngine.Mathf;
using R = UnityEngine.Random;

public static class WinterBuilder
{
    const string folder = "Assets/Frost/";
    const string scenePath = "Assets/Scenes/WinterValley.unity";
    static Dictionary<string, Material> palette = new();
    static Transform woods, rocks, grass, camp, bridge;
    static float Rand(float a,float b) => R.Range(a,b);
    static Color Tint(string hex) { ColorUtility.TryParseHtmlString("#"+hex,out var c); return c; }
    static void Paint(string name,string hex)
    {
        string path = folder+"Materials/"+name+".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,path); }
        m.color = Tint(hex);
        m.SetFloat("_Smoothness",name=="River" ? .55f : .06f);
        m.enableInstancing = false;
        if(name=="Flame" || name=="Sun") { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",m.color.linear*1.6f); }
        EditorUtility.SetDirty(m);
        palette[name]=m;
    }
    static float Channel(float z) => 11 - 4*Sin(z*.16f)+3*Sin(z*.29f);
    static float Width(float z) => 3.1f+.53f*Sin(.48f*z)+.27f*Cos(z*1.22f);
    static float Bank(float x,float z) => Abs(x-Channel(z))-Width(z);
    static float Height(float x,float z)
    {
        float d = Bank(x,z);
        float hills = SmoothStep(0,1, (Sqrt(x*x+z*z)-6)/14);
        if(x>4 && x<20) hills*=SmoothStep(0,1,(Abs(z)-1.5f)/3);
        return -.43f + SmoothStep(0,1,(d+.7f)/1.8f)*(.43f+hills*(.13f+2.7f*Pow(PerlinNoise(43+x*.073f,76+z*.073f),2)+.18f*Sin(x+z)));
    }
    static void Landscape()
    {
        var pts = new List<Vector3>();
        var indices = new List<int>[6];
        for(int i=0;i<6;i++) indices[i]=new();
        const int n=200;
        for(int j=0;j<=n;j++)
        for(int i=0;i<=n;i++)
        {
            float z=(j-100)*.8f+Rand(-.19f,.19f), x=(i-100)*.8f+Rand(-.19f,.19f);
            int k=pts.Count;
            pts.Add(new Vector3(x,Height(x,z),z));
            if(i==0||j==0) continue;
            void Tri(int a,int b,int c)
            {
                var p=(pts[a]+pts[b]+pts[c])/3;
                float d=Bank(p.x,p.z);
                float field=PerlinNoise(100+p.x*.15f,100+p.z*.15f);
                int t=d< -1.05f ? (Rand(0,1)<.13f ? 3:2) : d<-.21f ? 4 : d<.52f ? 5 : field>.6f ? 1:0;
                indices[t].AddRange(new[]{a,b,c});
            }
            Tri(k-n-2,k-1,k); Tri(k-n-2,k,k-n-1);
        }
        var mesh = new Mesh {name="Snowfields",vertices=pts.ToArray(),subMeshCount=6};
        for(int i=0;i<6;i++) mesh.SetTriangles(indices[i],i);
        mesh.RecalculateNormals();
        const string path=folder+"Snowfields.asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing) { EditorUtility.CopySerialized(mesh,existing); mesh=existing; }
        else AssetDatabase.CreateAsset(mesh,path);
        var land=new GameObject("Snowfields and frozen river");
        land.AddComponent<MeshFilter>().sharedMesh=mesh;
        land.AddComponent<MeshRenderer>().sharedMaterials=new[]{"Snow","Drift","River","Floe","Shallows","Ice"}.Select(s=>palette[s]).ToArray();
        land.AddComponent<MeshCollider>().sharedMesh=mesh;
    }
    static GameObject Place(string name,Transform group,float x,float z,float scale,float yaw,float offset=0)
    {
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"Models/"+name+".fbx");
        var go=(GameObject)PrefabUtility.InstantiatePrefab(model,group);
        go.transform.SetPositionAndRotation(new Vector3(x,Height(x,z)+offset,z),Quaternion.Euler(0,yaw,0));
        go.transform.localScale=Vector3.one*scale;
        var renderer=go.GetComponentInChildren<MeshRenderer>();
        renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>palette[m.name]).ToArray();
        if(group==woods)
        {
            var col=go.AddComponent<CapsuleCollider>();
            col.height=3; col.radius=.28f; col.center=Vector3.up*1.25f;
        }
        if(group==rocks || name=="Tent")
        {
            var col=renderer.gameObject.AddComponent<MeshCollider>();
            col.sharedMesh=renderer.GetComponent<MeshFilter>().sharedMesh;
            col.convex=true;
        }
        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        return go;
    }
    static void Box(string name,Vector3 center,Vector3 size,string mat,float yaw=0)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name=name; go.transform.SetParent(bridge);
        go.transform.SetPositionAndRotation(center,Quaternion.Euler(0,yaw,0));
        go.transform.localScale=size;
        go.GetComponent<Renderer>().sharedMaterial=palette[mat];
    }
    static void Crossing()
    {
        float x=Channel(0);
        for(int i=-12;i<=12;i++)
            Box("Deck",new Vector3(x+i*.41f,.105f,0),new Vector3(.404f,.19f,Rand(2.42f,2.7f)),i%3==0?"Bark":"Wood",Rand(-1,1));
        foreach(int s in new[]{-1,1})
        {
            Box("Stringer",new Vector3(x,.02f,s*.94f),new Vector3(10,.2f,.21f),"Bark");
            Box("Rail",new Vector3(x,1,s*1.16f),new Vector3(10,.14f,.14f),"Wood");
            for(int j=-2;j<=2;j++)
            {
                var p=new Vector3(x+j*2.35f,.34f,s*1.16f);
                Box("Post",p,new Vector3(.25f,1.76f,.25f),"Bark");
                Box("Snow",p+Vector3.up*.92f,new Vector3(.29f,.1f,.29f),"Snow");
            }
        }
    }
    static bool Clear(float x,float z) => Bank(x,z)<.85f || x*x+z*z<33 || Abs(z)<2.1f && x>0 || Abs(x+2+4*Sin(z*.17f))<1.6f;
    static void Scatter()
    {
        var occupied=new List<Vector3>();
        void Cluster(float x,float z,float size)
        {
            if(Clear(x,z)) return;
            Place(size>1?"Peak":"Crag",rocks,x,z,size,Rand(0,360),-.19f);
            occupied.Add(new Vector3(x,z,size*1.6f));
            for(int j=0;j<7;j++)
            {
                float a=j*2.4f, dx=x+Cos(a)*size*2,dz=z+Sin(a)*size*1.6f;
                if(!Clear(dx,dz)) Place(j%4==0?"Crag":"Boulder",rocks,dx,dz,size*Rand(.24f,.78f),a*57,-.09f);
            }
        }
        Cluster(-10,5,1.22f); Cluster(5,-7,.89f); Cluster(17,7,1.16f);
        Cluster(-15,-9,.82f);
        for(int i=0;i<78;i++)
        {
            float x=Rand(-65,65),z=Rand(-63,63);
            if(x*x+z*z>430) Cluster(x,z,Rand(.66f,1.65f));
        }
        for(int i=0;i<3450;i++)
        {
            float x=Rand(-69,69),z=Rand(-67,67);
            if(Clear(x,z) || PerlinNoise(81+x*.084f,54+z*.084f)<.465f) continue;
            float s=Rand(.7f,1.25f);
            if(occupied.Any(p=>(p.x-x)*(p.x-x)+(p.y-z)*(p.y-z)<Pow(p.z+s,2))) continue;
            occupied.Add(new Vector3(x,z,s));
            Place(new[]{"Fir","Spire","Fir","Sapling"}[R.Range(0,4)],woods,x,z,s,Rand(0,360),-.14f);
        }
        for(int i=0;i<330;i++)
        {
            float x=Rand(-61,61),z=Rand(-60,60);
            if(Bank(x,z)<.5f || x*x+z*z<22 || Abs(z)<2 && x>0) continue;
            for(int j=0;j<5;j++)
                Place("Sedge",grass,x+Rand(-1,1),z+Rand(-.65f,.65f),Rand(.6f,1.45f),Rand(0,360),-.03f);
        }
    }
    public static void Build()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        R.InitState(348);
        foreach(var pair in ("Bark:553939 Wood:ac7047 Pine:164348 Spruce:24615d Needle:30756b Snow:eaf5ff Ice:b6d6ef Slate:45506a Stone:636e83 Granite:8592a3 Gold:de9b49 Straw:ffd380 Canvas:cf4928 Sun:ff8437 Door:421f29 Coal:322937 Flame:ffce47 Drift:d9eafa River:409bab Floe:60b6c4 Shallows:88d2dc").Split(' '))
        {
            var a=pair.Split(':'); Paint(a[0],a[1]);
        }
        woods=new GameObject("Conifers").transform;
        rocks=new GameObject("Outcrops").transform;
        grass=new GameObject("Meadow grass").transform;
        camp=new GameObject("Base camp").transform;
        bridge=new GameObject("Footbridge").transform;
        Landscape(); Crossing(); Scatter();
        Place("Fir",woods,3,9,1.1f,72,-.15f);
        Place("Spire",woods,5,8,1,135,-.15f);
        Place("Sapling",woods,2,7,.94f,13,-.1f);
        Place("Fir",woods,-8,-10,.9f,45,-.15f);
        Place("Sapling",woods,-6,-10,.8f,83,-.1f);
        Place("Boulder",rocks,-8,-8,.6f,55,-.15f);
        Place("Tent",camp,-2,2,1,154);
        Place("Hearth",camp,.5f,-1,1,0);
        foreach(float z in new[]{-2.85f,1.14f})
        {
            var log=Place("Log",camp,1,z,1,0,.2f);
            log.transform.rotation=Quaternion.Euler(0,12,90);
            log.AddComponent<BoxCollider>();
            PrefabUtility.RecordPrefabInstancePropertyModifications(log.transform);
        }
        var tracks=new GameObject("Tracks in snow").transform;
        for(int i=0;i<38;i++)
        {
            float t=i/37f;
            float x=6-11*t+(i%2==0?.14f:-.14f), z=-.34f-12*t*t+.36f*Sin(t*9);
            if((x-.5f)*(x-.5f)+(z+1)*(z+1)<1.9f || (z > -3.4f && z< -2.4f)) continue;
            var mark=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(mark.GetComponent<Collider>());
            mark.name="Footprint"; mark.transform.SetParent(tracks);
            mark.transform.SetPositionAndRotation(new Vector3(x,Height(x,z)+.007f,z),Quaternion.Euler(0,Atan2(11,24*t)*Rad2Deg+Rand(-9,9),0));
            mark.transform.localScale=new Vector3(.135f,.015f,.29f);
            mark.GetComponent<Renderer>().sharedMaterial=palette["Ice"];
        }
        var glow=new GameObject("Firelight").AddComponent<Light>();
        glow.type=LightType.Point; glow.transform.SetParent(camp); glow.transform.position=new Vector3(.5f,1,-1);
        glow.range=4; glow.color=Tint("ff882d"); glow.intensity=5;
        var sun=new GameObject("Winter sun").AddComponent<Light>();
        sun.type=LightType.Directional; sun.transform.rotation=Quaternion.Euler(35,-48,0);
        sun.intensity=1.05f; sun.color=Tint("fff0d9"); sun.shadows=LightShadows.Soft; sun.shadowStrength=.87f;
        RenderSettings.sun=sun; RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=Tint("89a6d1");
        var cam=new GameObject("Main Camera").AddComponent<Camera>();
        cam.tag="MainCamera"; cam.orthographic=true; cam.orthographicSize=12;
        cam.transform.rotation=Quaternion.Euler(56,0,0); cam.transform.position=-cam.transform.forward*35;
        cam.farClipPlane=100; cam.gameObject.AddComponent<AudioListener>(); cam.gameObject.AddComponent<ValleyCamera>();
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,scenePath)) throw new System.Exception("Save failed");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true)}
            .Concat(EditorBuildSettings.scenes.Where(s=>s.path!=scenePath)).ToArray();
        Debug.Log($"Saved {woods.childCount} trees, {rocks.childCount} rocks, {grass.childCount} tufts");
        ExplorerSetup.Install();
        Preview();
    }
    public static void Preview()
    {
        EditorSceneManager.OpenScene(scenePath);
        var cam=Camera.main;
        var rt=new RenderTexture(1600,900,24);
        ShaderUtil.allowAsyncCompilation=false; cam.targetTexture=rt; cam.Render(); cam.Render(); cam.Render(); RenderTexture.active=rt;
        var img=new Texture2D(1600,900,TextureFormat.RGB24,false);
        img.ReadPixels(new Rect(0,0,1600,900),0,0); img.Apply();
        System.IO.File.WriteAllBytes("ArtSource/Valley.png",img.EncodeToPNG());
        cam.targetTexture=null; RenderTexture.active=null; rt.Release();
    }
}




