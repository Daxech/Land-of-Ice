using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed class GroundSupplies : MonoBehaviour
{
    public enum Kind { Twig, Stone, Bush, Bed, Rescue }
    public sealed class Item
    {
        public Transform model;
        public Kind kind;
        public BerryBush bush;
        public Settlement rescue;
        public bool consumed;
        public bool Available => !consumed && model && (kind!=Kind.Bush || (bush && bush.isActiveAndEnabled && bush.IsRipe));
        public string Name => kind==Kind.Rescue ? "Помощь" : kind==Kind.Bed ? "Посадить куст" : kind==Kind.Bush ? "Ягоды" : kind==Kind.Twig ? "Ветка" : "Камень";
        public Vector3 Position => model.position;
    }

    public int Twigs { get; private set; }
    public int Stones { get; private set; }
    public int Rations { get; private set; } = 3;
    public int Berries { get; private set; }

    internal Item RegisterRescue(Settlement party)
    {
        var item=new Item{model=party.Recruit.transform,kind=Kind.Rescue,rescue=party};
        items.Add(item);
        return item;
    }

    internal bool GiveFood()
    {
        if(Berries>0) Berries--;
        else if(Rations>0) Rations--;
        else { Notify("Нужна еда"); return false; }
        return true;
    }

    public float Eat(float hunger)
    {
        if(hunger<1) Notify("Викинг сыт");
        else if(Berries>0)
        {
            Berries--;
            Notify("Съедены ягоды");
            return Mathf.Max(0,hunger-20);
        }
        else if(Rations>0)
        {
            Rations--;
            Notify("Съеден паёк");
            return Mathf.Max(0,hunger-40);
        }
        else Notify("Еда закончилась");
        return hunger;
    }

    public string Notice { get; private set; }
    public float NoticeUntil { get; private set; }
    readonly List<Item> items = new();
    internal IEnumerable<Item> Items => items;
    readonly Dictionary<string,Material> palette = new();
    Transform group;
    BerryBush bushPrefab;

    internal void Restore(GameSave data)
    {
        Twigs=data.twigs; Stones=data.stones; Berries=data.berries; Rations=data.rations;
        HasAxe=data.axe; HasPick=data.pick; HasHoe=data.hoe;
        for(int i=items.Count-1;i>=0;i--)
        {
            var item=items[i];
            if(item.kind==Kind.Rescue && data.joined) items.RemoveAt(i);
            if(item.bush)
            {
                foreach(var fruit in data.bushes)
                    if((fruit.position-item.Position).sqrMagnitude<.01f) item.bush.RestoreTimer(fruit.seconds,false);
            }
            if(item.kind!=Kind.Twig && item.kind!=Kind.Stone) continue;
            if(data.remaining.Exists(p=>(p-item.Position).sqrMagnitude<.01f)) continue;
            items.RemoveAt(i);
            Destroy(item.model.gameObject);
        }
    }

    internal void RegisterBed(Transform bed)
    {
        items.Add(new Item{model=bed,kind=Kind.Bed});
    }

    void Plant(Item bed)
    {
        if(!HasHoe || !items.Contains(bed)) return;
        if(Berries<1) { Notify("Нужна 1 порция ягод"); return; }
        if(!bushPrefab) { Notify("Куст недоступен"); return; }
        var bush=Instantiate(bushPrefab,bed.model);
        bush.transform.localPosition=Vector3.up*.14f;
        bush.PlantInBed();
        bed.consumed=true;
        items.Remove(bed);
        Berries--;
        Notify("Куст посажен");
    }

    internal void RegisterBush(BerryBush bush)
    {
        items.Add(new Item{model=bush.transform,kind=Kind.Bush,bush=bush});
    }

    internal void UnregisterBush(BerryBush bush) => items.RemoveAll(item=>item.bush==bush);

    public void Populate(ValleyRoutes routes, Shader shader)
    {
        var twig=Resources.Load<GameObject>("Gather/Twig");
        var stone=Resources.Load<GameObject>("Gather/Pebble");
        bushPrefab=Resources.Load<BerryBush>("Plants/BerryBush");
        foreach(var existing in FindObjectsByType<BerryBush>())
            existing.Register(this);
        group=new GameObject("Ground supplies").transform;
        foreach(string value in "Bark:6b341c Wood:b45a2a Straw:ffd58a Slate:364255 Granite:96a3b5".Split(' '))
        {
            var pair=value.Split(':');
            ColorUtility.TryParseHtmlString("#"+pair[1],out var color);
            var mat=new Material(shader){color=color,enableInstancing=true};
            mat.SetFloat("_Smoothness",.08f);
            palette.Add(pair[0],mat);
        }
        var rng=new System.Random(247);
        void Place(float x,float z,Kind kind)
        {
            var origin=new Vector3(x,12,z);
            if(!Physics.Raycast(origin,Vector3.down,out var hit,20,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                || !(hit.collider is MeshCollider land) || land.convex || routes.IsWater(hit)
                || hit.normal.y<.94f || !NavMesh.SamplePosition(hit.point,out var nav,.24f,1)
                || !NavMesh.FindClosestEdge(nav.position,out var edge,1) || edge.distance<.36f) return;
            if(kind==Kind.Bush && NorthWeather.SnowDepth(hit.point)>-3) return;
            foreach(var other in items)
            {
                float spacing=kind==Kind.Bush && other.kind==Kind.Bush ? 64f : 3.5f;
                if((other.Position-hit.point).sqrMagnitude<spacing) return;
            }
            if(kind==Kind.Bush && routes.Route(transform.position,hit.point)==null) return;
            var rotation=Quaternion.FromToRotation(Vector3.up,hit.normal)*Quaternion.Euler(0,rng.Next(180),0);
            var position=hit.point+hit.normal*.012f;
            if(kind==Kind.Bush)
            {
                Instantiate(bushPrefab,position,rotation,group);
                return;
            }
            var go=Instantiate(kind==Kind.Twig?twig:stone,position,rotation,group);
            var renderer=go.GetComponentInChildren<MeshRenderer>();
            var slots=renderer.sharedMaterials;
            for(int i=0;i<slots.Length;i++) slots[i]=palette[slots[i].name];
            renderer.sharedMaterials=slots;
            items.Add(new Item{model=go.transform,kind=kind});
        }
        Place(4.5f,1.3f,Kind.Twig);
        Place(4.4f,-3.6f,Kind.Stone);
        Place(-2.8f,-2.5f,Kind.Twig);
        Place(.5f,4.2f,Kind.Stone);
        Place(6.6f,-3.3f,Kind.Twig);
        Place(-5.3f,.6f,Kind.Stone);
        for(int i=0;i<450;i++)
        {
            float span=i<45 ? 16 : 59;
            float x=((float)rng.NextDouble()*2-1)*span;
            float z=((float)rng.NextDouble()*2-1)*span;
            if(x*x+z*z>40) Place(x,z,i%2==0?Kind.Twig:Kind.Stone);
        }

        int target=items.Count+12;
        Place(1,-1,Kind.Bush);
        for(int i=0;i<300 && items.Count<target;i++)
            Place(rng.Next(-54,55),rng.Next(-54,20),Kind.Bush);
    }

    public Item Pick(Camera view, Vector2 mouse)
    {
        Item best=null;
        float pixels=view.pixelHeight/(2*view.orthographicSize);
        float score=float.PositiveInfinity;
        foreach(var item in items)
        {
            var point=view.WorldToScreenPoint(item.Position+Vector3.up*(item.kind==Kind.Rescue?.42f:item.kind==Kind.Bush?.55f:.12f));
            if(point.z<=0) continue;
            float distance=((Vector2)point-mouse).sqrMagnitude;
            float radius=Mathf.Max(13,pixels*(item.kind==Kind.Rescue?1.14f:item.kind==Kind.Bed?1f:item.kind==Kind.Bush?.87f:item.kind==Kind.Twig?.68f:.49f));
            if(distance<=radius*radius && distance<score) { score=distance; best=item; }
        }
        return best;
    }

    public bool HasAxe { get; private set; }
    public bool HasPick { get; private set; }
    public bool Equipped(bool tree) => tree ? HasAxe : HasPick;
    public bool HasHoe { get; private set; }
    public enum Tool { Axe, Pick, Hoe }
    public bool Owns(Tool tool) => tool==Tool.Hoe ? HasHoe : tool==Tool.Axe ? HasAxe : HasPick;
    internal CraftingSettings Recipes { get; private set; }

    void Awake()
    {
        Recipes=Resources.Load<CraftingSettings>("CraftingSettings");
        if(!Recipes)
        {
            Debug.LogWarning("CraftingSettings не найден. Используются стандартные цены.");
            Recipes=ScriptableObject.CreateInstance<CraftingSettings>();
        }
    }

    internal string FinishTool(Tool tool)
    {
        if(Owns(tool)) return "Уже изготовлено";
        if(tool==Tool.Hoe) { HasHoe=true; return "Мотыга готова"; }
        if(tool==Tool.Axe) { HasAxe=true; return "Топор готов"; }
        HasPick=true;
        return "Кирка готова";
    }

    public void Notify(string message)
    {
        Notice=message;
        NoticeUntil=Time.time+1.6f;
    }

    public void Harvest(bool tree,int amount)
    {
        if(tree) Twigs+=amount; else Stones+=amount;
        string resource=tree ? "Ветки" : "Камни";
        Notify($"{resource} +{amount}");
    }

    internal bool CanAfford(CraftingSettings.Cost cost) => Twigs>=cost.Twigs && Stones>=cost.Stones;

    internal bool TrySpend(CraftingSettings.Cost cost)
    {
        if(!CanAfford(cost)) return false;
        Twigs-=cost.Twigs;
        Stones-=cost.Stones;
        return true;
    }

    internal void Refund(CraftingSettings.Cost cost)
    {
        Twigs+=cost.Twigs;
        Stones+=cost.Stones;
    }

    public bool HasItem(Vector3 center,Quaternion rotation,Vector3 half)
    {
        var inverse=Quaternion.Inverse(rotation);
        foreach(var item in items)
        {
            var p=inverse*(item.Position-center);
            if(Mathf.Abs(p.x)<half.x+.18f && Mathf.Abs(p.z)<half.z+.18f) return true;
        }
        return false;
    }

    public void Collect(Item item,Vector3 actorPosition)
    {
        if(!item.Available || (item.Position-actorPosition).sqrMagnitude>1.44f) return;
        if(item.kind==Kind.Rescue)
        {
            item.rescue.Rescue();
            if(item.rescue.Joined) { item.consumed=true; items.Remove(item); }
            return;
        }
        if(item.kind==Kind.Bed) { Plant(item); return; }
        if(item.kind==Kind.Bush)
        {
            if(!item.bush.TryHarvest()) return;
            Berries+=2;
            Notify("+2 порции ягод");
            return;
        }
        if(!items.Remove(item)) return;
        item.consumed=true;
        if(item.kind==Kind.Twig) Twigs++;
        else Stones++;
        Notify("+1  "+item.Name);
        Destroy(item.model.gameObject);
    }

    void OnDestroy()
    {
        if(group) Destroy(group.gameObject);
        foreach(var mat in palette.Values) Destroy(mat);
    }
}
