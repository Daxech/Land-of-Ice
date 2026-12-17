using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed class GroundSupplies : MonoBehaviour
{
    public sealed class Item
    {
        public Transform model;
        public bool twig;
        public string Name => twig ? "Ветка" : "Камень";
        public Vector3 Position => model.position;
    }

    public int Twigs { get; private set; }
    public int Stones { get; private set; }
    public string Notice { get; private set; }
    public float NoticeUntil { get; private set; }
    readonly List<Item> items = new();
    readonly Dictionary<string,Material> palette = new();
    Transform group;

    public void Populate(ValleyRoutes routes, Shader shader)
    {
        var twig=Resources.Load<GameObject>("Gather/Twig");
        var stone=Resources.Load<GameObject>("Gather/Pebble");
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
        void Place(float x,float z,bool branch)
        {
            var origin=new Vector3(x,12,z);
            if(!Physics.Raycast(origin,Vector3.down,out var hit,20,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                || !(hit.collider is MeshCollider land) || land.convex || routes.IsWater(hit)
                || hit.normal.y<.94f || !NavMesh.SamplePosition(hit.point,out var nav,.24f,1)
                || !NavMesh.FindClosestEdge(nav.position,out var edge,1) || edge.distance<.36f) return;
            foreach(var other in items)
                if((other.Position-hit.point).sqrMagnitude<3.5f) return;
            var rotation=Quaternion.FromToRotation(Vector3.up,hit.normal)*Quaternion.Euler(0,rng.Next(180),0);
            var go=Instantiate(branch?twig:stone,hit.point+hit.normal*.012f,rotation,group);
            var renderer=go.GetComponentInChildren<MeshRenderer>();
            var slots=renderer.sharedMaterials;
            for(int i=0;i<slots.Length;i++) slots[i]=palette[slots[i].name];
            renderer.sharedMaterials=slots;
            items.Add(new Item{model=go.transform,twig=branch});
        }
        Place(4.5f,1.3f,true);
        Place(4.4f,-3.6f,false);
        Place(-2.8f,-2.5f,true);
        Place(.5f,4.2f,false);
        Place(6.6f,-3.3f,true);
        Place(-5.3f,.6f,false);
        for(int i=0;i<450;i++)
        {
            float span=i<45 ? 16 : 59;
            float x=((float)rng.NextDouble()*2-1)*span;
            float z=((float)rng.NextDouble()*2-1)*span;
            if(x*x+z*z>40) Place(x,z,i%2==0);
        }
    }

    public Item Pick(Camera view, Vector2 mouse)
    {
        Item best=null;
        float pixels=view.pixelHeight/(2*view.orthographicSize);
        float score=float.PositiveInfinity;
        foreach(var item in items)
        {
            var point=view.WorldToScreenPoint(item.Position+Vector3.up*.12f);
            if(point.z<=0) continue;
            float distance=((Vector2)point-mouse).sqrMagnitude;
            float radius=Mathf.Max(13,pixels*(item.twig?.68f:.49f));
            if(distance<=radius*radius && distance<score) { score=distance; best=item; }
        }
        return best;
    }

    public bool HasAxe { get; private set; }
    public bool HasPick { get; private set; }
    public bool Equipped(bool tree) => tree ? HasAxe : HasPick;
    public static int StoneCost(bool axe) => axe ? 1 : 2;
    public const int ToolTwigs=2;

    public string MakeTool(bool axe)
    {
        if(Equipped(axe)) return "Уже изготовлено";
        if(Twigs<ToolTwigs || Stones<StoneCost(axe)) return "Не хватает ресурсов";
        Twigs-=ToolTwigs;
        Stones-=StoneCost(axe);
        if(axe) HasAxe=true; else HasPick=true;
        return axe ? "Топор готов" : "Кирка готова";
    }

    public void Notify(string message)
    {
        Notice=message;
        NoticeUntil=Time.time+1.6f;
    }

    public void Harvest(bool tree)
    {
        if(tree) Twigs+=5; else Stones+=4;
        Notify(tree ? "+5 веток" : "+4 камня");
    }

    public bool TrySpendTwigs(int amount)
    {
        if(amount<=0 || Twigs<amount) return false;
        Twigs-=amount;
        return true;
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

    public void Collect(Item item)
    {
        if((item.Position-transform.position).sqrMagnitude>1.44f || !items.Remove(item)) return;
        if(item.twig) Twigs++; else Stones++;
        Notice="+1  "+item.Name;
        NoticeUntil=Time.time+1.4f;
        Destroy(item.model.gameObject);
    }

    void OnDestroy()
    {
        if(group) Destroy(group.gameObject);
        foreach(var mat in palette.Values) Destroy(mat);
    }
}
