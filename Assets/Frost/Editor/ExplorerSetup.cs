using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ExplorerSetup
{
    [MenuItem("Tools/Land of Ice/Add explorer")]
    public static void Install()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path!="Assets/Scenes/WinterValley.unity" || EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty)
        {
            Debug.LogWarning("Explorer setup needs a saved WinterValley scene in edit mode.");
            return;
        }
        var cam=Camera.main;
        var follow=cam.GetComponent<ValleyCamera>();
        if(!follow.target || !follow.target.GetComponent<NorthWeather>())
        {
            var player=follow.target ? follow.target.gameObject : new GameObject("Viking");
            if (!follow.target) {
            player.tag="Player";
            player.transform.SetPositionAndRotation(new Vector3(3.35f,.04f,-1.6f),Quaternion.Euler(0,153,0));
            }
            var oldMotor=player.GetComponent<ExplorerMotor>();
            if(oldMotor && oldMotor.body) Undo.DestroyObjectImmediate(PrefabUtility.GetOutermostPrefabInstanceRoot(oldMotor.body.gameObject));
            player.name="Viking";
            var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Frost/Models/Viking.fbx");
            var art=(GameObject)PrefabUtility.InstantiatePrefab(model,player.transform);
            art.name="Outfit";
            var materialMap=new System.Collections.Generic.Dictionary<string,Material>();
            foreach(string item in "Tunic:16556a Cloak:ad2524 Fold:761d26 Brass:ffc35a Leather:713c2d Boot:262139 Wool:283751 Fur:967157 Cream:e2be86 Skin:e59965 Iron:69798b Steel:a8bdc6 Beard:ad431a Braid:e37b2a".Split(' '))
            {
                var a=item.Split(':');
                string path="Assets/Frost/Materials/"+a[0]+".mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat)
                {
                    ColorUtility.TryParseHtmlString("#"+a[1],out var color);
                    mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=color};
                    mat.SetFloat("_Smoothness",a[0]=="Steel"?.8f:.08f);
                    AssetDatabase.CreateAsset(mat,path);
                }
                materialMap.Add(a[0],mat);
            }
            foreach(var renderer in art.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>materialMap[m.name]).ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            var cc=player.GetComponent<CharacterController>() ?? player.AddComponent<CharacterController>();
            cc.height=2.06f; cc.center=Vector3.up*1.03f; cc.radius=.35f;
            cc.skinWidth=.035f; cc.stepOffset=.32f; cc.slopeLimit=50; cc.minMoveDistance=0;
            var motor=oldMotor ? oldMotor : player.AddComponent<ExplorerMotor>();
            Transform Part(string name)=>art.GetComponentsInChildren<Transform>().First(t=>t.name==name);
            motor.body=Part("Torso"); motor.armL=Part("ArmL"); motor.armR=Part("ArmR");
            motor.legL=Part("LegL"); motor.legR=Part("LegR");
            var hearth=GameObject.Find("Base camp/Hearth");
            if(hearth && !hearth.GetComponent<Collider>())
            {
                var stone=hearth.AddComponent<CapsuleCollider>();
                stone.radius=.84f; stone.height=1.68f;
            }
            follow.target=player.transform;
            Biomes.Apply(player);
            AttachSurvival(player);
            cam.orthographicSize=5.5f;
            follow.Follow(player.transform.position);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save WinterValley");
        }
        AssetDatabase.SaveAssets();

        Render(cam,"ArtSource/Viking.png");
    }
    public static void AttachSurvival(GameObject player)
    {
        if (!player.TryGetComponent<VikingSurvival>(out var survival))
            survival=player.AddComponent<VikingSurvival>();
        survival.hearth=GameObject.Find("Base camp/Hearth").transform;
        EditorUtility.SetDirty(survival);
    }
    public static void Render(Camera cam,string path)
    {
        var rt=RenderTexture.GetTemporary(1280,720,24);
        var old=RenderTexture.active;
        var asyncAllowed=ShaderUtil.allowAsyncCompilation;
        try
        {
            ShaderUtil.allowAsyncCompilation=false;
            cam.targetTexture=rt; cam.Render(); cam.Render(); RenderTexture.active=rt;
            var img=new Texture2D(1280,720,TextureFormat.RGB24,false);
            img.ReadPixels(new Rect(0,0,1280,720),0,0); img.Apply();
            File.WriteAllBytes(path,img.EncodeToPNG());
            Object.DestroyImmediate(img);
        }
        finally
        {
            cam.targetTexture=null; RenderTexture.active=old; RenderTexture.ReleaseTemporary(rt);
            ShaderUtil.allowAsyncCompilation=asyncAllowed;
        }
    }
}




