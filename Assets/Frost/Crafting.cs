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
    CraftingSettings Recipes => player.Supplies.Recipes;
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
    static readonly Color Rim=new Color32(149,122,82,255), Slate=new Color32(38,54,66,255);
    static readonly Color Ivory=new Color32(255,239,209,255), Muted=new Color32(183,200,209,255);
    static readonly string[] toolNames={"Топор","Кирка","Мотыга"};
    readonly Texture2D buildings;
    GUIStyle label,small,title;

    public Crafting(ExplorerMotor motor, ValleyRoutes navigation, Camera camera, SurvivalDisplay display)
    {
        buildings=Resources.Load<Texture2D>("BuildIcons");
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

    Vector3 Size(int recipe) => recipe==0 ? new Vector3(1.48f,1,1.48f) :
        recipe==Bed ? new Vector3(1.86f,.14f,1.86f) :
        recipe==1 ? new Vector3(1.99f,.16f,1.99f) : new Vector3(2,2,.22f);

    GameObject Model(int recipe,bool guide)
    {
        var root=new GameObject(names[recipe]);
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
        if(recipe==0)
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
        else if(recipe==Bed)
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
        else if(recipe==1)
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
        preview=null;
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
        preview=Model(selected,true);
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
        var half=Size(selected)*.5f;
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
        if(Current(player)!=null) return "Сначала заверши работу";
        var problem=Occupied(selected,p,rotation);
        if(problem!=null) return problem;
        var cost=Recipes.ForBuilding(selected);
        if(player.Supplies.Twigs<cost.Twigs) return "Не хватает веток";
        if(player.Supplies.Stones<cost.Stones) return "Не хватает камней";
        return null;
    }

    string Occupied(int recipe,Vector3 p,Quaternion rotation)
    {
        var half=Size(recipe)*.5f;
        var d=rotation*Vector3.right;
        if(player.Supplies.HasItem(p,rotation,half)) return "Сначала собери предмет";
        var bounds=new Vector3(half.x-.035f,1,half.z-.015f);
        foreach(var c in Physics.OverlapBox(p+Vector3.up*.88f,bounds,rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
        {
            if(c==land) continue;
            if(c.transform.parent==camp)
            {
                bool floor=c.name==names[1];
                if((recipe==2 && floor) || (recipe==1 && c.name==names[2])) continue;
                if(recipe==2 && c.name==names[2] && Mathf.Abs(Vector3.Dot(c.transform.right,d))<.1f) continue;
            }
            return "Место занято";
        }
        return null;
    }

    void Build()
    {
        if(selected==Bed && !player.Supplies.HasHoe) return;
        StartOrder(selected==Bed ? GardenSlot : selected);
    }

    internal sealed class Order
    {
        public int slot;
        public CraftingSettings.Cost cost;
        public GameObject site;
        public float elapsed;
        public float Remaining => Mathf.Max(0,cost.Seconds-elapsed);
        public float Progress => cost.Seconds>0 ? Mathf.Clamp01(elapsed/cost.Seconds) : 1f;
        public string Activity => IsTool(slot) ? "Крафт" : "Стройка";
    }

    readonly Dictionary<ExplorerMotor,Order> orders=new();
    internal Order Current(ExplorerMotor actor) => orders.TryGetValue(actor,out var order) ? order : null;

    string Blocked(int slot)
    {
        if(Owned(slot)) return "Уже изготовлено";
        if(orders.ContainsKey(player)) return "Сначала заверши работу";
        if(IsTool(slot))
            foreach(var other in orders.Values)
                if(other.slot==slot) return "Уже изготавливается";
        return Affordable(slot) ? null : "Не хватает ресурсов";
    }

    void StartOrder(int slot)
    {
        message=Blocked(slot);
        messageUntil=Time.time+1.7f;
        if(message!=null) return;
        var cost=Price(slot);
        if(!player.Supplies.TrySpend(cost)) return;
        player.Stop();
        var order=new Order { slot=slot,cost=cost,site=preview };
        orders.Add(player,order);
        preview=null; // The construction site stays visible after closing the menu.
        Close();
        if(cost.Seconds==0) Advance(player,0);
    }

    internal void Cancel(ExplorerMotor actor)
    {
        if(!orders.Remove(actor,out var order)) return;
        if(order.site) Object.Destroy(order.site);
        if(actor.Supplies) actor.Supplies.Refund(order.cost);
    }

    internal void Advance(ExplorerMotor actor,float dt)
    {
        var order=Current(actor);
        if(order==null) return;
        order.elapsed+=dt;
        if(order.Remaining>0) return;
        var bag=actor.Supplies;
        if(IsTool(order.slot))
        {
            orders.Remove(actor);
            bag.Notify(bag.FinishTool(Tool(order.slot)));
            return;
        }

        int recipe=Building(order.slot);
        var site=order.site.transform;
        var problem=Occupied(recipe,site.position,site.rotation);
        if(problem!=null)
        {
            Cancel(actor);
            bag.Notify(problem+" · Отмена");
            return;
        }
        PlaceStructure(recipe,site.position,site.rotation,false,0);
        orders.Remove(actor);
        Object.Destroy(order.site);
        Physics.SyncTransforms();
        bag.Notify(names[recipe]+" · Готово");
    }

    internal void SaveBuildings(GameSave data)
    {
        // Unfinished one-off orders are not saved. Return their materials in the snapshot.
        foreach(var order in orders.Values)
        {
            data.twigs+=order.cost.Twigs;
            data.stones+=order.cost.Stones;
        }
        foreach(Transform child in camp)
        {
            if(!child.GetComponent<BoxCollider>()) continue;
            var bush=child.GetComponentInChildren<BerryBush>();
            data.buildings.Add(new GameSave.Building {
                recipe=System.Array.IndexOf(names,child.name),position=child.position,
                rotation=child.rotation,planted=bush!=null,seconds=bush ? bush.SecondsLeft : 0
            });
        }
    }

    internal void RestoreBuilding(GameSave.Building building)
    {
        PlaceStructure(building.recipe,building.position,building.rotation,building.planted,building.seconds);
    }

    void PlaceStructure(int recipe,Vector3 position,Quaternion rotation,bool planted,int seconds)
    {
        var structure=Model(recipe,false);
        structure.transform.SetPositionAndRotation(position,rotation);
        var box=structure.AddComponent<BoxCollider>();
        box.size=Size(recipe);
        box.center=Vector3.up*(recipe==1?.032f:box.size.y*.5f);
        // Keep the low bed walkable so the interaction point at its centre is reachable.
        if(recipe==Bed)
        {
            if(!planted) player.Supplies.RegisterBed(structure.transform);
            else
            {
                var bush=Object.Instantiate(Resources.Load<BerryBush>("Plants/BerryBush"),structure.transform);
                bush.transform.localPosition=Vector3.up*.14f;
                bush.RestoreTimer(seconds,true);
            }
        }
        else if(recipe!=1)
        {
            var obstacle=structure.AddComponent<NavMeshObstacle>();
            obstacle.shape=NavMeshObstacleShape.Box;
            obstacle.size=box.size;
            obstacle.center=box.center;
            obstacle.carveOnlyStationary=false;
            obstacle.carving=true;
        }
        if(recipe==0) survival.fires.Add(structure.transform);
    }

    Rect Header => new Rect(Screen.width/SurvivalDisplay.Scale-263,15,248,49);
    const int FirstTool=3, GardenSlot=6;
    static bool IsTool(int slot) => slot>=FirstTool && slot<GardenSlot;
    static GroundSupplies.Tool Tool(int slot) => (GroundSupplies.Tool)(slot-FirstTool);
    static int Building(int slot) => slot==GardenSlot ? Bed : slot;
    bool toolsTab;
    const float TabsWidth=186;
    int VisibleCount => toolsTab ? toolNames.Length : RecipeCount-toolNames.Length;
    bool Visible(int slot) => slot>=0 && slot<RecipeCount && IsTool(slot)==toolsTab;
    float Pitch => Mathf.Clamp((Screen.width/SurvivalDisplay.Scale-340-TabsWidth)/4,62,88);
    Rect Dock
    {
        get
        {
            float w=Screen.width/SurvivalDisplay.Scale;
            float width=TabsWidth+Pitch*4+24;
            return new Rect(Mathf.Max(303,(w-width)*.5f),Screen.height/SurvivalDisplay.Scale-155,width,140);
        }
    }

    Rect Tab(bool tools) => new Rect(Dock.x+10,Dock.y+(tools?58:10),TabsWidth-20,43);

    bool SwitchTab(Vector2 point)
    {
        bool tools=Tab(true).Contains(point);
        if(!tools && !Tab(false).Contains(point)) return false;
        if(toolsTab!=tools)
        {
            Select(-1);
            toolsTab=tools;
        }
        return true;
    }

    Rect Cell(int slot)
    {
        var dock=Dock;
        int column=IsTool(slot) ? slot-FirstTool : Building(slot);
        float side=Pitch-7;
        float start=dock.x+TabsWidth+15+(4-VisibleCount)*Pitch*.5f;
        return new Rect(start+column*Pitch,dock.y+56-side/2,side,side);
    }

    int RecipeAt(Vector2 point)
    {
        for(int i=0;i<RecipeCount;i++)
            if(Visible(i) && Cell(i).Contains(point)) return i;
        return -1;
    }

    public bool Covers(Vector2 point) => Header.Contains(point) || (open && Dock.Contains(point));

    void Choose(int slot)
    {
        if(slot<0 || slot>=RecipeCount) return;
        toolsTab=IsTool(slot);
        if(!toolsTab) { Select(Building(slot)); return; }
        Select(-1);
        StartOrder(slot);
    }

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
        if(click && SwitchTab(cursor)) return true;
        int slot=click ? RecipeAt(cursor) : -1;
        for(int i=0;k!=null && i<RecipeCount;i++)
            if(k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame) slot=i;
        if(slot>=0)
        {
            Choose(slot);
            return true;
        }
        if(selected<0) return true;
        if(k!=null && k.rKey.wasPressedThisFrame && selected==2) rotated=!rotated;
        if(mouse==null || hud.Covers(mouse.position.ReadValue()) || !view.pixelRect.Contains(mouse.position.ReadValue()))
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

    void Text(Rect rect,string value,Color color,GUIStyle style=null)
    {
        style??=label;
        style.normal.textColor=color;
        GUI.Label(rect,value,style);
    }

    void RecipeIcon(int slot,Rect rect)
    {
        if(IsTool(slot)) hud.Icon(6+slot-FirstTool,rect);
        else GUI.DrawTextureWithTexCoords(rect,buildings,new Rect((Building(slot)+.01f)/4,.01f,.245f,.98f));
    }

    CraftingSettings.Cost Price(int slot) => IsTool(slot) ? Recipes.ForTool(Tool(slot)) : Recipes.ForBuilding(Building(slot));
    bool Owned(int slot) => IsTool(slot) && player.Supplies.Owns(Tool(slot));
    bool Affordable(int slot) => player.Supplies.CanAfford(Price(slot));
    string NameOf(int slot) => IsTool(slot) ? toolNames[slot-FirstTool] : names[Building(slot)];

    void Tile(int slot,bool hover)
    {
        Rect r=Cell(slot);
        bool chosen=!IsTool(slot) && selected==Building(slot);
        bool owned=Owned(slot);
        var edge=chosen ? Gold : hover ? Ivory : owned ? Green : new Color32(75,93,105,255);
        SurvivalDisplay.Box(r.x,r.y,r.width,r.height,edge,7);
        float b=chosen || hover ? 2 : 1;
        Color fill=chosen ? new Color32(96,68,35,255) : hover ? new Color32(62,86,99,255) : (Color32)Slate;
        SurvivalDisplay.Box(r.x+b,r.y+b,r.width-2*b,r.height-2*b,fill,6);
        float size=r.width*.75f;
        RecipeIcon(slot,new Rect(r.center.x-size/2,r.center.y-size/2-2,size,size));
        SurvivalDisplay.Box(r.x+3,r.yMax-21,18,18,Ink,5);
        Text(new Rect(r.x+3,r.yMax-22,18,18),(slot+1).ToString(),Ivory,small);
        if(owned)
        {
            SurvivalDisplay.Box(r.xMax-40,r.yMax-21,37,18,Ink,5);
            Text(new Rect(r.xMax-40,r.yMax-22,37,18),"Есть",Green,small);
        }
        else
        {
            SurvivalDisplay.Box(r.xMax-16,r.yMax-16,13,13,Ink,7);
            SurvivalDisplay.Box(r.xMax-13,r.yMax-13,7,7,Affordable(slot)?Green:Red,4);
        }
    }

    void Tooltip(int slot)
    {
        var bag=player.Supplies;
        var price=Price(slot);
        int wood=price.Twigs,stone=price.Stones;
        float height=wood>0 && stone>0 ? 158 : 129;
        var r=new Rect(Mathf.Clamp(Cell(slot).center.x-126,15,Screen.width/SurvivalDisplay.Scale-267),Dock.y-height-9,252,height);
        SurvivalDisplay.Frame(r,Rim);
        RecipeIcon(slot,new Rect(r.x+12,r.y+8,29,29));
        Text(new Rect(r.x+44,r.y+6,200,32),NameOf(slot),Gold,title);
        SurvivalDisplay.Box(r.x+12,r.y+41,r.width-24,1,Rim,0);
        if(wood==0 && stone==0)
            Text(new Rect(r.x,r.y+43,r.width,29),"Бесплатно",Green);
        int row=0;
        void Cost(int index,string name,int need,int have)
        {
            float y=r.y+46+row++*29;
            hud.Icon(index,new Rect(r.x+12,y,23,23));
            Text(new Rect(r.x+35,y,75,24),name,Ivory);
            Text(new Rect(r.x+110,y,62,24),"Нужно "+need,Ivory,small);
            Text(new Rect(r.x+173,y,73,24),"Есть "+have,have>=need?Green:Red,small);
        }
        if(wood>0) Cost(0,"Ветки",wood,bag.Twigs);
        if(stone>0) Cost(1,"Камни",stone,bag.Stones);
        string duration=price.Seconds>0 ? $"Время · {price.Seconds:0.##} с" : "Мгновенно";
        Text(new Rect(r.x,r.yMax-54,r.width,24),duration,Muted,small);
        string reason=Blocked(slot);
        string hint=reason ?? (IsTool(slot) ? "ЛКМ · Изготовить" : "ЛКМ · Выбрать место");
        Text(new Rect(r.x,r.yMax-30,r.width,26),hint,reason==null || Owned(slot) ? Green : Red,small);
    }

    void DrawTab(bool tools)
    {
        Rect r=Tab(tools);
        bool active=tools==toolsTab;
        bool hover=r.Contains(cursor);
        Color edge=active ? Gold : hover ? Ivory : new Color32(75,93,105,255);
        SurvivalDisplay.Box(r.x,r.y,r.width,r.height,edge,6);
        Color background=active ? new Color32(87,63,36,255) : hover ? new Color32(62,86,99,255) : (Color32)Slate;
        SurvivalDisplay.Box(r.x+1,r.y+1,r.width-2,r.height-2,background,5);
        if(active) SurvivalDisplay.Box(r.x+5,r.y+9,3,r.height-18,Gold,2);
        Text(new Rect(r.x+9,r.y,r.width-40,r.height),tools?"Инструменты":"Строительство",active?Gold:Ivory);
        SurvivalDisplay.Box(r.xMax-29,r.y+10,22,23,Ink,5);
        int count=tools ? toolNames.Length : RecipeCount-toolNames.Length;
        Text(new Rect(r.xMax-29,r.y+10,22,23),count.ToString(),active?Gold:Muted,small);
    }

    public void Draw()
    {
        label??=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,fontSize=14,alignment=TextAnchor.MiddleCenter,padding=new RectOffset()};
        small??=new GUIStyle(label){fontSize=13};
        title??=new GUIStyle(label){fontSize=16};
        Rect header=Header;
        SurvivalDisplay.Frame(header,open||header.Contains(cursor)?Gold:Rim);
        RecipeIcon(0,new Rect(header.x+12,header.y+8,32,32));
        Text(new Rect(header.x+41,header.y,161,49),open?"Закрыть меню":"Крафт и стройка",Gold);
        SurvivalDisplay.Box(header.xMax-41,header.y+10,29,29,Slate,6);
        Text(new Rect(header.xMax-41,header.y+10,29,29),"B",Ivory);
        if(!open) return;

        Rect dock=Dock;
        SurvivalDisplay.Frame(dock,Rim);
        DrawTab(false);
        DrawTab(true);
        SurvivalDisplay.Box(dock.x+TabsWidth,dock.y+10,1,91,Rim,0);
        SurvivalDisplay.Box(dock.x+10,dock.y+107,dock.width-20,1,Slate,0);
        int hover=RecipeAt(cursor);
        for(int i=0;i<RecipeCount;i++)
            if(Visible(i)) Tile(i,hover==i);
        var footer=new Rect(dock.x+9,dock.yMax-31,dock.width-18,24);
        if(selected>=0)
        {
            string hint=message??(names[selected]+"  ·  ЛКМ — построить");
            if(selected==2) hint+="  ·  R — повернуть";
            Text(footer,hint,message==null?Ivory:Red,small);
        }
        else if(Time.time<messageUntil) Text(footer,message,Green);
        else Text(footer,"Наведите на рецепт   ·   Esc или ПКМ — закрыть",Muted,small);
        if(hover>=0) Tooltip(hover);
    }
}
