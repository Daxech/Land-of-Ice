using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed class ResourceHarvest
{
    internal sealed class Node
    {
        public Transform root;
        public Collider collider;
        public bool tree;
        public Bounds crown;
    }
    readonly List<Node> nodes=new();
    readonly ExplorerMotor player;
    readonly ValleyRoutes routes;
    readonly GameObject axe,pick;
    readonly Material wood,iron;
    Node hover,target;
    internal Node Hovered => hover;
    internal Transform Target => target?.root;
    internal IEnumerable<Node> Nodes => nodes;
    readonly HarvestSettings settings;
    const float SwingSeconds=.6f;
    float elapsed;
    public string Hint {get; private set;}
    public bool Busy => target!=null;
    public float Progress => target==null ? 0f : Mathf.Clamp01(elapsed/settings.Seconds(target.tree));
    public Vector3 LabelPoint {get; private set;}

    public ResourceHarvest(ExplorerMotor motor, ValleyRoutes navigation)
    {
        settings=Resources.Load<HarvestSettings>("HarvestSettings");
        if(!settings)
        {
            Debug.LogWarning("HarvestSettings не найден. Используются стандартные параметры добычи.");
            settings=ScriptableObject.CreateInstance<HarvestSettings>();
        }
        player=motor;
        routes=navigation;
        Register("Conifers",true);
        Register("Outcrops",false);
        var shader=motor.body.GetComponentInChildren<MeshRenderer>().sharedMaterial.shader;
        wood=new Material(shader){color=new Color32(137,73,39,255)};
        iron=new Material(shader){color=new Color32(159,180,197,255)};
        axe=Tool(true);
        pick=Tool(false);
    }

    void Register(string group,bool tree)
    {
        foreach(Transform root in GameObject.Find(group).transform)
        {
            if(!tree && !root.name.StartsWith("Boulder")) continue;
            var col=root.GetComponentInChildren<Collider>();
            var renderer=root.GetComponentInChildren<MeshRenderer>();
            if(!col || !renderer) continue;
            var crown=renderer.bounds;
            crown.size=Vector3.Scale(crown.size,new Vector3(.66f,.84f,.66f));
            nodes.Add(new Node{root=root,tree=tree,collider=col,crown=crown});
        }
    }

    GameObject Tool(bool isAxe)
    {
        var tool=new GameObject(isAxe?"Axe":"Pickaxe");
        tool.transform.SetParent(player.armR,false);
        tool.transform.localPosition=new Vector3(0,-.48f,.05f);
        void Part(Vector3 p,Vector3 size,Material mat,float tilt=0)
        {
            var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var col=part.GetComponent<Collider>();
            col.enabled=false;
            Object.Destroy(col);
            part.transform.SetParent(tool.transform,false);
            part.transform.localPosition=p;
            part.transform.localScale=size;
            part.transform.localRotation=Quaternion.Euler(tilt,0,0);
            part.GetComponent<Renderer>().sharedMaterial=mat;
        }
        Part(new Vector3(0,0,.24f),new Vector3(.068f,.068f,.87f),wood);
        Part(new Vector3(0,0,.6f),new Vector3(.13f,.24f,.13f),iron);
        if(isAxe)
            Part(new Vector3(0,-.16f,.61f),new Vector3(.105f,.16f,.29f),iron,10);
        else foreach(int s in new[]{-1,1})
            Part(new Vector3(0,s*.22f,.55f),new Vector3(.085f,.31f,.08f),iron,-s*23);
        tool.SetActive(false);
        return tool;
    }

    public void Hover(Camera view,Vector2 point,bool allowed)
    {
        hover=null;
        Hint=null;
        if(!allowed) return;
        var ray=view.ScreenPointToRay(point);
        bool hit=Physics.Raycast(ray,out var contact,100,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        float nearest=hit?contact.distance:100;
        foreach(var n in nodes)
        {
            if(!n.root || !n.root.gameObject.activeInHierarchy) continue;
            if(hit && contact.collider==n.collider)
            {
                hover=n;
                nearest=contact.distance;
                break;
            }
            if(n.tree && n.crown.IntersectRay(ray,out float distance) && distance<nearest)
            {
                hover=n;
                nearest=distance;
            }
        }
        if(hover==null) return;
        LabelPoint=ray.GetPoint(nearest);
        Hint=player.Supplies.Equipped(hover.tree)
            ? hover.tree?"ЛКМ · Рубить дерево":"ЛКМ · Добыть камень"
            : hover.tree?"Нужен топор · B → 4":"Нужна кирка · B → 5";
    }

    static bool InReach(Node n,Vector3 p)
    {
        var hand=p+Vector3.up*.62f;
        var end=n.collider.ClosestPoint(hand);
        if((hand-end).sqrMagnitude>1.55f*1.55f) return false;
        return !Physics.Linecast(hand,end,out var h,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            || h.collider==n.collider;
    }

    // Sample around the collider, since its centre lies outside the walkable mesh.
    internal Vector3[] Approach(Node node)
    {
        if(!node.root || !node.root.gameObject.activeInHierarchy) return null;
        var start=player.transform.position;
        var center=node.collider.bounds.center;
        center.y=node.root.position.y+.3f;
        var side=start-center;
        side.y=0;
        if(side.sqrMagnitude<.01f) side=Vector3.forward;
        side.Normalize();
        for(int i=0;i<20;i++)
        {
            var dir=Quaternion.Euler(0,18*((i+1)/2)*(i%2==0?1:-1),0)*side;
            var edge=node.collider.ClosestPoint(center+dir*6);
            if(!NavMesh.SamplePosition(edge+dir*.84f,out var point,1.6f,1) || !InReach(node,point.position)) continue;
            var path=routes.Route(start,point.position);
            if(path!=null && path.Length>0) return path;
        }
        return null;
    }

    internal void Begin(Node node) => target=node;
    public void Cancel()
    {
        target=null;
        elapsed=0;
        HideTools();
    }

    internal void HideTools()
    {
        axe.SetActive(false);
        pick.SetActive(false);
    }
    public void Tick(float dt)
    {
        if(target==null) return;
        if(!target.root || !target.root.gameObject.activeInHierarchy) { Cancel(); return; }
        if(player.Walking) return;
        if(!InReach(target,player.transform.position)) { Cancel(); return; }
        var direction=target.collider.bounds.center-player.transform.position;
        direction.y=0;
        if(direction.sqrMagnitude>.001f)
            player.transform.rotation=Quaternion.RotateTowards(player.transform.rotation,Quaternion.LookRotation(direction),900*dt);
        elapsed+=dt;
        (target.tree?axe:pick).SetActive(true);
        float stroke=Mathf.Sin(elapsed*2*Mathf.PI/SwingSeconds);
        player.armR.localRotation=Quaternion.Euler(52+46*stroke,0,0)*player.armR.localRotation;
        player.body.localRotation=Quaternion.Euler(10+8*stroke,0,0)*player.body.localRotation;
        if(Progress<1) return;
        var node=target;
        Cancel();
        hover=null;
        Hint=null;
        nodes.Remove(node);
        routes.RemoveNode(node.root);
        player.Supplies.Harvest(node.tree,settings.Amount(node.tree));
    }

    public void Dispose()
    {
        Object.Destroy(wood);
        Object.Destroy(iron);
    }
}
