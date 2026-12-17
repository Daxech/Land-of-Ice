using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public sealed class Crafting : System.IDisposable
{
    ExplorerMotor player;
    readonly VikingSurvival survival;
    readonly ValleyRoutes routes;
    readonly Camera view;
    SurvivalDisplay hud;
    readonly MeshCollider land;
    readonly Vector3 spawn;
    readonly string[] names={"Костёр","Деревянный пол","Стена","Грядка"};
    readonly int[] price={3,2,3,0};
    const int Bed=3;
    int RecipeCount => player.Supplies.HasHoe ? 7 : 6;
    readonly List<Material> materials=new();
    readonly Material oak, pine, dark, soil, ridge, valid, invalid;
    readonly Transform camp;
    readonly Mesh cube;
    GameObject preview;
    Renderer[] ghost;
    Material ghostTint;
    bool open, rotated;
    int selected=-1;
    Vector2 cursor;
    string message;
    float messageUntil;
    static readonly Color Ink=new Color32(16,25,34,244), Gold=new Color32(255,194,88,255);
    static readonly Color Green=new Color32(135,236,163,255), Red=new Color32(255,131,112,255);
    GUIStyle label;

    public Crafting(ExplorerMotor motor, ValleyRoutes navigation, Camera camera, SurvivalDisplay display)
    {
        player=motor;
        survival=motor.GetComponent<VikingSurvival>();
        routes=navigation;
        view=camera;
        hud=display;
        spawn=motor.transform.position;
        land=GameObject.Find("Green valley and northern pass").GetComponent<MeshCollider>();
        camp=new GameObject("Player buildings").transform;
        var block=GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.SetActive(false);
        cube=block.GetComponent<MeshFilter>().sharedMesh;
        Object.Destroy(block);
        Material Paint(Color color)
        {
            var m=new Material(motor.body.GetComponentInChildren<MeshRenderer>().sharedMaterial.shader){color=color};
            m.SetFloat("_Smoothness",.08f);
            materials.Add(m);
            return m;
        }
        oak=Paint(new Color32(158,90,52,255));
        pine=Paint(new Color32(192,127,72,255));
        dark=Paint(new Color32(92,54,39,255));
        soil=Paint(new Color32(65,40,34,255));
        ridge=Paint(new Color32(115,72,48,255));
        valid=Paint(Green);
        invalid=Paint(Red);
    }

    Vector3 Size => selected==0 ? new Vector3(1.48f,1,1.48f) :
        selected==Bed ? new Vector3(1.86f,.14f,1.86f) :
        selected==1 ? new Vector3(1.99f,.16f,1.99f) : new Vector3(2,2,.22f);

    GameObject Model(bool guide)
    {
        var root=new GameObject(names[selected]);
        root.transform.SetParent(camp);
        void Board(Vector3 p,Vector3 scale,Material material,float angle=0)
        {
            var part=new GameObject("Plank");
            part.transform.SetParent(root.transform,false);
            part.transform.localPosition=p;
            part.transform.localScale=scale;
            part.transform.localRotation=Quaternion.Euler(0,0,angle);
            part.AddComponent<MeshFilter>().sharedMesh=cube;
            part.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
        if(selected==0)
        {
            var visual=Object.Instantiate(survival.hearthPrefab,root.transform);
            visual.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            visual.transform.localScale=Vector3.one*.73f;
            foreach(var c in visual.GetComponentsInChildren<Collider>()) c.enabled=false;
            if(!guide)
            {
                var light=new GameObject("Glow").AddComponent<Light>();
                light.transform.SetParent(root.transform,false);
                light.transform.localPosition=Vector3.up*.83f;
                light.type=LightType.Point;
                light.color=new Color32(255,129,47,255);
                light.range=4; light.intensity=4;
            }
        }
        else if(selected==Bed)
        {
            Board(Vector3.zero,new Vector3(1.76f,.24f,1.76f),soil);
            for(int i=-2;i<=2;i++)
                Board(new Vector3(0,.12f,i*.32f),new Vector3(1.58f,.065f,.21f),ridge);
            foreach(float side in new[]{-1f,1f})
            {
                Board(new Vector3(side*.87f,.035f,0),new Vector3(.12f,.29f,1.86f),oak);
                Board(new Vector3(0,.035f,side*.87f),new Vector3(1.62f,.29f,.12f),pine);
                foreach(float end in new[]{-1f,1f})
                    Board(new Vector3(side*.84f,.07f,end*.84f),new Vector3(.17f,.34f,.17f),dark);
            }
        }
        else if(selected==1)
        {
            Board(new Vector3(0,-.045f,0),new Vector3(1.97f,.15f,1.97f),dark);
            for(int i=0;i<8;i++)
                Board(new Vector3(0,.068f,(i-3.5f)*.25f),new Vector3(1.99f,.09f,.241f),i%3==0?oak:pine);
        }
        else
        {
            for(int i=0;i<8;i++)
                Board(new Vector3((i-3.5f)*.25f,.93f,0),new Vector3(.244f,2.1f+(i%3)*.035f,.14f),i%3==0?pine:oak);
            foreach(float side in new[]{-1f,1f})
            {
                foreach(float y in new[]{.38f,1.64f})
                    Board(new Vector3(0,y,.09f*side),new Vector3(1.98f,.15f,.065f),dark);
                Board(new Vector3(0,1.01f,.09f*side),new Vector3(2.12f,.135f,.06f),dark,35);
            }
        }
        return root;
    }

    void Select(int recipe)
    {
        if(preview) Object.Destroy(preview);
        open=true;
        if(recipe==0 && !survival.hearthPrefab)
        {
            selected=-1;
            message="Костёр недоступен";
            messageUntil=Time.time+2;
            return;
        }
        if(recipe==Bed && !player.Supplies.HasHoe) recipe=-1;
        selected=recipe;
        messageUntil=0;
        if(recipe<0) return;
        preview=Model(true);
        ghost=preview.GetComponentsInChildren<Renderer>();
        ghostTint=null;
        preview.SetActive(false);
    }
    public bool IsOpen => open;

    public void Bind(ExplorerMotor actor)
    {
        player=actor;
        hud=actor.GetComponent<SurvivalDisplay>();
    }
    public void Close()
    {
        if(preview) Object.Destroy(preview);
        preview=null;
        selected=-1;
        rotated=open=false;
    }
    public void Dispose()
    {
        if(camp) Object.Destroy(camp.gameObject);
        foreach(var m in materials) Object.Destroy(m);
    }

    // Floor centres are two metres apart. Wall centres snap to the nearest tile edge.
    string Locate(Ray ray)
    {
        preview.SetActive(false);
        if(!land.Raycast(ray,out var hit,100)) return "Выбери участок земли";
        var p=hit.point;
        if(selected!=0)
        {
            float dx=selected==2 && rotated ? 1:0;
            float dz=selected==2 && !rotated ? 1:0;
            p.x=2*Mathf.Round((p.x-dx)/2)+dx;
            p.z=2*Mathf.Round((p.z-dz)/2)+dz;
        }
        var rotation=Quaternion.Euler(0,rotated?90:0,0);
        preview.transform.SetPositionAndRotation(p,rotation);
        preview.SetActive(true);
        if(routes.IsWater(hit)) return "Вода или лёд";
        if(Mathf.Abs(p.x)>59 || Mathf.Abs(p.z)>59 || Vector3.Distance(p,player.transform.position)>5)
            return "Подойди ближе (до 5 м)";
        var half=Size*.5f;
        float high=float.MinValue,low=float.MaxValue;
        for(int x=-2;x<=2;x++)
        for(int z=-2;z<=2;z++)
        {
            var q=p+rotation*new Vector3(half.x*x*.5f,0,half.z*z*.5f);
            if(!land.Raycast(new Ray(q+Vector3.up*6,Vector3.down),out var sample,12) || routes.IsWater(sample))
                return "Вода или лёд";
            high=Mathf.Max(high,sample.point.y);
            low=Mathf.Min(low,sample.point.y);
        }
        p.y=(high+low)*.5f;
        preview.transform.position=p;
        if(high-low>(selected==2?.4f:.21f)) return "Нужна ровная площадка";
        var d=rotation*Vector3.right;
        var spawnOffset=spawn-p;
        if(Mathf.Abs(Vector3.Dot(spawnOffset,d))<half.x+.42f &&
           Mathf.Abs(Vector3.Dot(spawnOffset,rotation*Vector3.forward))<half.z+.42f)
            return "Место возрождения";
        var secondSpawn=player.Party.RecruitHome-p;
        if(Mathf.Abs(Vector3.Dot(secondSpawn,d))<half.x+.42f &&
           Mathf.Abs(Vector3.Dot(secondSpawn,rotation*Vector3.forward))<half.z+.42f)
            return "Место возрождения";
        if(player.Supplies.HasItem(p,rotation,half)) return "Сначала собери предмет";
        var bounds=new Vector3(half.x-.035f,1,half.z-.015f);
        foreach(var c in Physics.OverlapBox(p+Vector3.up*.88f,bounds,rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
        {
            if(c==land) continue;
            if(c.transform.parent==camp)
            {
                bool floor=c.name==names[1];
                if((selected==2 && floor) || (selected==1 && c.name==names[2])) continue;
                if(selected==2 && c.name==names[2] && Mathf.Abs(Vector3.Dot(c.transform.right,d))<.1f) continue;
            }
            return "Место занято";
        }
        if(player.Supplies.Twigs<price[selected]) return "Не хватает веток";
        return null;
    }

    void Build()
    {
        if(selected==Bed && !player.Supplies.HasHoe) return;
        if(price[selected]>0 && !player.Supplies.TrySpendTwigs(price[selected])) return;
        var structure=Model(false);
        structure.transform.SetPositionAndRotation(preview.transform.position,preview.transform.rotation);
        var box=structure.AddComponent<BoxCollider>();
        box.size=Size;
        box.center=Vector3.up*(selected==1?.032f:Size.y*.5f);
        // Keep the low bed walkable so the interaction point at its centre is reachable.
        if(selected==Bed) player.Supplies.RegisterBed(structure.transform);
        else if(selected!=1)
        {
            var obstacle=structure.AddComponent<NavMeshObstacle>();
            obstacle.shape=NavMeshObstacleShape.Box;
            obstacle.size=box.size;
            obstacle.center=box.center;
            obstacle.carveOnlyStationary=false;
            obstacle.carving=true;
        }
        if(selected==0) survival.fires.Add(structure.transform);
        Physics.SyncTransforms();
        message=names[selected]+"  ·  Готово";
        Select(-1);
        messageUntil=Time.time+1.1f;
    }

    Rect Header => new Rect(Screen.width/SurvivalDisplay.Scale-263,15,248,39);
    public bool OverHeader(Vector2 point) => Header.Contains(point);
    Rect Row(int i) => new Rect(Header.x,60+i*39,248,36);

    public bool HandleInput()
    {
        var mouse=Mouse.current;
        var k=Keyboard.current;
        if(mouse!=null) cursor=new Vector2(mouse.position.x.ReadValue(),Screen.height-mouse.position.y.ReadValue())/SurvivalDisplay.Scale;
        bool click=mouse!=null && mouse.leftButton.wasPressedThisFrame;
        bool toggle=(k!=null && k.bKey.wasPressedThisFrame) || (click && Header.Contains(cursor));
        if(toggle || (open && ((k!=null && k.escapeKey.wasPressedThisFrame) || (mouse!=null && mouse.rightButton.wasPressedThisFrame))))
        {
            if(open) Close(); else Select(-1);
            return true;
        }
        if(!open) return Header.Contains(cursor) && click;
        for(int i=0;i<RecipeCount;i++)
        {
            if((click && Row(i).Contains(cursor)) || (k!=null && k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame))
            {
                if(i<3) Select(i);
                else if(i==6) Select(Bed);
                else
                {
                    Select(-1);
                    message=player.Supplies.MakeTool((GroundSupplies.Tool)(i-3));
                    messageUntil=Time.time+1.7f;
                }
                return true;
            }
        }
        if(selected<0) return true;
        if(k!=null && k.rKey.wasPressedThisFrame && selected==2) rotated=!rotated;
        if(mouse==null || hud.Covers(mouse.position.ReadValue()) || !view.pixelRect.Contains(mouse.position.ReadValue())
            || new Rect(Header.x,15,248,Row(RecipeCount+1).yMax-15).Contains(cursor))
        {
            preview.SetActive(false);
            message=null;
            return true;
        }
        string problem=Locate(view.ScreenPointToRay(mouse.position.ReadValue()));
        var tint=problem==null?valid:invalid;
        if(preview.activeSelf && ghostTint!=tint)
        {
            ghostTint=tint;
            foreach(var r in ghost)
            {
                var slots=r.sharedMaterials;
                for(int i=0;i<slots.Length;i++) slots[i]=tint;
                r.sharedMaterials=slots;
            }
        }
        message=problem;
        if(click && problem==null) Build();
        return true;
    }

    public void Draw()
    {
        label??=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,fontSize=14,alignment=TextAnchor.MiddleCenter};
        void Button(Rect r,string value,Color color,bool active=false)
        {
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,active?new Color32(49,75,79,250):Ink,0,7);
            label.normal.textColor=color;
            GUI.Label(r,value,label);
        }
        Button(Header,open?"[B]  Закрыть крафт":"[B]  Крафт и стройка",Gold);
        if(!open) return;
        for(int i=0;i<3;i++)
            Button(Row(i),$"[{i+1}]  {names[i]}   ·   {price[i]} ветки",player.Supplies.Twigs>=price[i]?Color.white:Red,selected==i||Row(i).Contains(cursor));
        for(int i=3;i<6;i++)
        {
            var tool=(GroundSupplies.Tool)(i-3);
            var bag=player.Supplies;
            int cost=GroundSupplies.StoneCost(tool);
            bool owned=bag.Owns(tool);
            string title=i==3?"Топор":i==4?"Кирка":"Мотыга";
            string priceText=owned?(i==3?"Готов":"Готова"):$"{GroundSupplies.ToolTwigs} ветки, {cost} "+(cost==1?"камень":"камня");
            bool enough=bag.Twigs>=GroundSupplies.ToolTwigs && bag.Stones>=cost;
            Button(Row(i),$"[{i+1}] {title}  ·  {priceText}",owned?Green:enough?Color.white:Red,Row(i).Contains(cursor));
        }
        if(player.Supplies.HasHoe)
            Button(Row(6),"[7]  Грядка   ·   Бесплатно",Green,selected==Bed||Row(6).Contains(cursor));
        if(selected>=0)
        {
            Button(Row(RecipeCount),message??"ЛКМ  ·  Построить",message==null?Green:Red);
            Button(Row(RecipeCount+1),selected==2?"R  ·  Поворот     ПКМ  ·  Отмена":"ПКМ  ·  Отмена",Gold);
        }
        else if(Time.time<messageUntil) Button(Row(RecipeCount),message,Green);
    }
}
