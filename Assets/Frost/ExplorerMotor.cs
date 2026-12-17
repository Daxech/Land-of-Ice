using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Kind = GroundSupplies.Kind;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class ExplorerMotor : MonoBehaviour
{
    public Transform body, armL, armR, legL, legR;
    public float speed = 4.2f;
    CharacterController controller;
    float vertical, phase, swing;
    Vector3 rest;
    Quaternion[] pose;
    Transform[] limbs;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        rest = body.localPosition;
        limbs = new[] {armL, armR, legL, legR};
        pose = System.Array.ConvertAll(limbs, limb => limb.localRotation);
    }

    ValleyRoutes routes;
    VikingSurvival stats;
    Transform hearth;
    Vector3[] heatPath;
    int heatIndex;
    float fireRetry;
    public bool Warming {get; private set;}
    public Settlement Party {get; private set;}
    public bool Selected => !Party || Party.Selected==this;
    // Saved job IDs 1 and 2 were repeating ground pickups. Leave them unused.
    enum Job { None=0, GardenBerries=3, Logging=4, Mining=5 }
    Job job;
    float retryIn;
    IEnumerator<bool> search;
    Transform blocked;
    internal Crafting.Order Production => Craft?.Current(this);
    public bool Working => job!=Job.None || Production!=null;
    public bool Waiting => job!=Job.None && !Warming && !Walking && pending==null && !Harvest.Busy;
    public string TaskName => Warming ? (Walking ? "К костру" : "Греется") : WorkName;
    public string WorkName => Production?.Activity ?? job switch
    {
        Job.GardenBerries => "Ягоды",
        Job.Logging => "Рубка",
        Job.Mining => "Валуны",
        _ => pending!=null ? pending.Name : Walking ? "Идёт" : "Свободен"
    };
    Transform Target => pending!=null ? pending.model : Harvest?.Target;
    public ResourceHarvest Harvest {get; private set;}
    public Crafting Craft {get; private set;}
    public GroundSupplies Supplies {get; private set;}
    public GroundSupplies.Item Hovered {get; private set;}
    GroundSupplies.Item pending;
    float gathering;
    Quaternion torsoRest;
    Camera view;
    SurvivalDisplay hud;
    Vector3[] corners;
    int index;
    float stalled, failedUntil;
    Vector3 marker;
    Texture2D ring;
    public bool Walking => Warming ? heatPath!=null : corners!=null;

    void Start()
    {
        stats=GetComponent<VikingSurvival>();
        view=Camera.main;
        hud=GetComponent<SurvivalDisplay>();
        torsoRest=body.localRotation;
        if(!Party)
        {
            // Copy only the original character, before adding settlement components or tools.
            var second=Instantiate(this,transform.position,transform.rotation);
            second.name="Eirik";
            second.tag="Untagged";
            second.enabled=false;
            second.controller.enabled=false;
            second.GetComponent<VikingSurvival>().enabled=false;
            second.GetComponent<SurvivalDisplay>().enabled=false;
            if(second.TryGetComponent<NorthWeather>(out var weather)) weather.enabled=false;
            second.gameObject.SetActive(false);
            routes=new ValleyRoutes(controller);
            Supplies=gameObject.AddComponent<GroundSupplies>();
            Supplies.Populate(routes,body.GetComponentInChildren<MeshRenderer>().sharedMaterial.shader);
            Craft=new Crafting(this,routes,view,hud);
            Party=gameObject.AddComponent<Settlement>();
            second.Party=Party;
            second.routes=routes;
            second.Supplies=Supplies;
            second.Craft=Craft;
            Party.Setup(this,second,routes);
        }
        Harvest=new ResourceHarvest(this,routes);
        ring=new Texture2D(96,96,TextureFormat.RGBA32,false);
        for(int y=0;y<96;y++)
        for(int x=0;x<96;x++)
        {
            float r=new Vector2(x-47.5f,y-47.5f).magnitude;
            bool line=r>=36 && r<=43 || r<=6;
            bool border=r>=33 && r<=46 || r<=9;
            ring.SetPixel(x,y,line ? Color.white : border ? new Color(0,0,0,.7f) : Color.clear);
        }
        ring.Apply(true,true);
        if(Party.Member(0)==this && GameSave.Pending!=null)
        {
            var data=GameSave.Pending;
            GameSave.Pending=null;
            data.Apply(this);
            view.GetComponent<ValleyCamera>().Follow(Party.Selected.transform.position);
            Supplies.Notify("Игра загружена");
        }
    }

    internal int SavedJob => (int)job;
    internal ValleyRoutes Navigation => routes;

    internal void Restore(GameSave.Settler state)
    {
        controller.enabled=false;
        transform.SetPositionAndRotation(state.position,state.rotation);
        controller.enabled=true;
        GetComponent<VikingSurvival>().Restore(state);
        if(state.health<=0) enabled=false;
        else SetJob(System.Enum.IsDefined(typeof(Job),state.job) ? (Job)state.job : Job.None);
    }

    public bool IssueOrder(Vector2 screen)
    {
        if(!isActiveAndEnabled || !view.pixelRect.Contains(screen) || (hud && hud.Covers(screen))) return false;
        Ray ray=view.ScreenPointToRay(screen);
        if(!Physics.Raycast(ray,out var hit,100,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return false;
        if(hit.collider==controller) return false;
        // Reject water before NavMesh.SamplePosition can snap the click to a bank.
        var path=routes.IsWater(hit) ? null : routes.Route(transform.position,hit.point);
        if(!BeginRoute(path,hit.point,null)) return false;
        SetJob(Job.None);
        return true;
    }

    bool BeginRoute(Vector3[] path, Vector3 destination, GroundSupplies.Item item)
    {
        if(path==null || path.Length==0)
        {
            if(!Walking) { marker=destination; failedUntil=Time.time+.65f; }
            return false;
        }
        FinishStep();
        pending=item;
        corners=path;
        marker=path[path.Length-1];
        index=0;
        stalled=failedUntil=0;
        return true;
    }

    internal void Stop()
    {
        SetJob(Job.None);
        FinishStep();
    }

    void FinishStep()
    {
        Craft?.Cancel(this);
        Harvest?.Cancel();
        pending=null;
        gathering=0;
        corners=null;
        stalled=failedUntil=0;
    }
    void OnDisable()
    {
        Warming=false;
        heatPath=null;
        hearth=null;
        fireRetry=0;
        Stop();
        if(Selected) Craft?.Close();
        vertical=0;
        Hovered=null;
        if(body && Supplies) { body.localRotation=torsoRest; body.localPosition=rest; }
    }
    void OnDestroy()
    {
        if(TryGetComponent<Settlement>(out _))
        {
            Craft?.Dispose();
            routes?.Dispose();
        }
        Harvest?.Dispose();
        if(ring) Destroy(ring);
    }
    void OnGUI()
    {
        if(!Selected || Event.current.type!=EventType.Repaint || (!Walking && Time.time>=failedUntil) || !view) return;
        var point=view.WorldToScreenPoint(Warming && Walking ? heatPath[heatPath.Length-1] : marker);
        if(point.z<=0) return;
        float size=Mathf.Clamp(view.pixelHeight*.47f/view.orthographicSize,24,76);
        var old=GUI.color;
        GUI.color=Walking ? new Color(1,.855f,.28f) : new Color(1,.23f,.16f);
        GUI.DrawTexture(new Rect(point.x-size/2,Screen.height-point.y-size*.41f,size,size*.82f),ring);
        GUI.color=old;
    }
    void SetJob(Job next)
    {
        job=next;
        search?.Dispose();
        search=null;
        retryIn=0;
        blocked=null;
    }

    bool Reserved(Transform model)
    {
        if(!Party.Joined) return false;
        var other=Party.Member(this==Party.Recruit ? 0 : 1);
        return other.Target==model;
    }

    static bool IsGardenBush(GroundSupplies.Item item) =>
        item.kind==Kind.Bush && item.bush && item.bush.Planted;

    internal void ApproachItem(GroundSupplies.Item item)
    {
        if(item.kind==GroundSupplies.Kind.Rescue && Supplies.Rations+Supplies.Berries==0)
        {
            Supplies.Notify("Сначала найди еду");
            return;
        }
        if(item.kind==Kind.Bed && Supplies.Berries==0)
        {
            Supplies.Notify("Нужна 1 порция ягод");
            return;
        }
        if(Reserved(item.model)) { Supplies.Notify("Уже занято"); return; }
        var goal=item.Position;
        if(!BeginRoute(routes.Route(transform.position,goal),goal,item)) return;
        SetJob(IsGardenBush(item) ? Job.GardenBerries : Job.None);
    }

    bool StartHarvest(ResourceHarvest.Node node)
    {
        var path=Harvest.Approach(node);
        if(path==null || !BeginRoute(path,node.root.position,null)) return false;
        Harvest.Begin(node);
        return true;
    }

    void OrderHarvest()
    {
        var node=Harvest.Hovered;
        if(node==null) return;
        if(!Supplies.Equipped(node.tree)) { Supplies.Notify(Harvest.Hint); return; }
        if(Reserved(node.root)) { Supplies.Notify("Уже занято"); return; }
        if(!StartHarvest(node)) { Supplies.Notify("Нет подхода"); return; }
        SetJob(node.tree ? Job.Logging : Job.Mining);
    }

    // Test at most one candidate per frame. OrderBy snapshots the list before the first yield.
    IEnumerable<bool> FindWork()
    {
        var start=transform.position;
        if(job==Job.Logging || job==Job.Mining)
        {
            foreach(var node in Harvest.Nodes.Where(n=>n.tree==(job==Job.Logging) && n.root && n.root.gameObject.activeInHierarchy)
                .OrderBy(n=>(n.root.position-start).sqrMagnitude))
            {
                if(!node.root || !node.root.gameObject.activeInHierarchy || Reserved(node.root) || node.root==blocked) continue;
                yield return StartHarvest(node);
            }
        }
        else if(job==Job.GardenBerries)
        {
            foreach(var item in Supplies.Items.Where(i=>IsGardenBush(i) && i.Available)
                .OrderBy(i=>(i.Position-start).sqrMagnitude))
            {
                if(!item.Available || Reserved(item.model) || item.model==blocked) continue;
                var path=routes.Route(start,item.Position);
                yield return path!=null && BeginRoute(path,item.Position,item);
            }
        }
    }

    void ContinueJob(float dt)
    {
        if(job==Job.None || Walking || pending!=null || Harvest.Busy) return;
        retryIn-=dt;
        if(retryIn>0) return;
        search??=FindWork().GetEnumerator();
        if(!search.MoveNext())
        {
            // A garden harvest ends with the current crop. Never wait for regrowth.
            if(job==Job.GardenBerries)
            {
                SetJob(Job.None);
                return;
            }
            retryIn=2;
        }
        else if(!search.Current) return;
        search.Dispose();
        search=null;
        blocked=null;
    }

    void Update()
    {
        if(!Selected || Party.ConsumedClick || Craft.HandleInput())
        {
            Hovered=null;
            Harvest.Hover(view,Vector2.zero,false);
            Tick(Time.deltaTime);
            return;
        }
        var mouse=Mouse.current;
        if(mouse!=null)
        {
            Vector2 point=mouse.position.ReadValue();
            Hovered=view.pixelRect.Contains(point) && !hud.Covers(point) ? Supplies.Pick(view,point) : null;
            Harvest.Hover(view,point,Hovered==null && view.pixelRect.Contains(point) && !hud.Covers(point));
            if(mouse.rightButton.wasPressedThisFrame) IssueOrder(point);
            else if(mouse.leftButton.wasPressedThisFrame && Hovered!=null && Hovered.Available)
            {
                ApproachItem(Hovered);
            }
            else if(mouse.leftButton.wasPressedThisFrame && Harvest.Hint!=null)
            {
                OrderHarvest();
            }
        }
        if(Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame) Stop();
        Tick(Time.deltaTime);
    }

    // A fire blocks navigation at its centre. Pick a reachable point inside its heat radius.
    bool FindHeatPath()
    {
        var start=transform.position;
        foreach(var fire in stats.fires.Where(f=>f && f.gameObject.activeInHierarchy)
            .OrderBy(f=>(f.position-start).sqrMagnitude))
        {
            var side=Vector3.ProjectOnPlane(start-fire.position,Vector3.up).normalized;
            if(side.sqrMagnitude<.5f) side=Vector3.forward;
            float radius=stats.warmthRadius*.86f;
            for(int i=0;i<12;i++)
            {
                float angle=30*((i+1)/2)*(i%2==0?1:-1);
                var goal=fire.position+Quaternion.Euler(0,angle,0)*side*radius;
                var path=routes.Route(start,goal);
                if(path==null || path.Length==0) continue;
                if((path[path.Length-1]-fire.position).sqrMagnitude>=stats.warmthRadius*stats.warmthRadius) continue;
                hearth=fire;
                heatPath=path;
                heatIndex=0;
                return true;
            }
        }
        return false;
    }

    void ResumeOrder()
    {
        Warming=false;
        hearth=null;
        heatPath=null;
        stalled=0;
        // The original route starts far from the fire. Recalculate it from here.
        if(corners==null && pending==null && !Harvest.Busy && Production?.site==null) return;
        var goal=pending!=null ? pending.Position : corners!=null ? corners[corners.Length-1] : marker;
        corners=routes.Route(transform.position,goal);
        index=0;
        if(corners==null || corners.Length==0) FinishStep();
        else marker=corners[corners.Length-1];
    }

    void ManageWarmth(float dt)
    {
        fireRetry-=dt;
        if(Warming)
        {
            if(stats.Temperature>=VikingSurvival.Normal || stats.warmingPerSecond<=0)
            {
                ResumeOrder();
                return;
            }
            if(stats.InWarmth(transform.position))
            {
                heatPath=null;
                return;
            }
            if(heatPath!=null && hearth && hearth.gameObject.activeInHierarchy) return;
            if(!FindHeatPath())
            {
                fireRetry=2;
                ResumeOrder();
            }
            return;
        }
        if(stats.Temperature>stats.seekWarmthAt || stats.warmingPerSecond<=0 || fireRetry>0) return;
        if(!stats.InWarmth(transform.position) && !FindHeatPath())
        {
            fireRetry=2;
            return;
        }
        // Keep the work target, reservation and progress while travelling to the fire.
        Warming=true;
        stalled=0;
        failedUntil=0;
        Harvest.HideTools();
        if(corners==null && (Harvest.Busy || Production?.site!=null)) marker=transform.position;
        search?.Dispose();
        search=null;
    }

    void Tick(float dt)
    {
        if(dt<=0) return;
        Vector3 start=transform.position;
        Vector3 offset=Vector3.zero;
        float bend=0;
        if(pending!=null && !pending.Available) FinishStep();
        ManageWarmth(dt);
        if(!Warming) ContinueJob(dt);
        if(!Warming && pending!=null && (pending.Position-start).sqrMagnitude<.81f)
        {
            corners=null;
            Vector3 direction=pending.Position-start;
            direction.y=0;
            if(direction.sqrMagnitude>.001f)
                transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),900*dt);
            gathering=Mathf.Min(.48f,gathering+dt);
            bend=Mathf.Sin(gathering*Mathf.PI/.48f);
            if(gathering>=.48f)
            {
                Supplies.Collect(pending,transform.position);
                Hovered=null;
                FinishStep();
            }
        }
        var path=Warming ? heatPath : corners;
        ref int cursor=ref (Warming ? ref heatIndex : ref index);
        while(Walking)
        {
            offset=path[cursor]-start;
            offset.y=0;
            if(offset.sqrMagnitude>.0064f) break;
            if(++cursor==path.Length)
            {
                if(Warming) heatPath=null;
                else { corners=null; pending=null; }
            }
            offset=Vector3.zero;
        }
        if(Walking)
            transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(offset),850*dt);
        vertical=controller.isGrounded ? -3 : Mathf.Max(-30,vertical-24*dt);
        controller.Move(Vector3.ClampMagnitude(offset,speed*dt)+Vector3.up*(vertical*dt));
        Vector3 delta=transform.position-start;
        delta.y=0;
        if(Walking)
        {
            stalled=Vector3.Dot(delta,offset.normalized)<dt*.05f ? stalled+dt : 0;
            if(stalled>.6f)
            {
                if(Warming) { fireRetry=2; ResumeOrder(); }
                else { blocked=Target; FinishStep(); failedUntil=Time.time+.65f; }
            }
        }
        phase += delta.magnitude * 3.65f;
        swing = Mathf.MoveTowards(swing, Mathf.Clamp01(delta.magnitude / (speed * dt)), dt * 9);
        float angle = Mathf.Sin(phase) * swing;
        for (int i=0;i<4;i++)
        {
            float degrees = i<2 ? 24 : -32;
            limbs[i].localRotation = Quaternion.Euler((i%2==0 ? degrees : -degrees)*angle,0,0) * pose[i];
        }
        body.localRotation=Quaternion.Euler(38*bend,0,0)*torsoRest;
        body.localPosition = rest + Vector3.up * (.045f * Mathf.Abs(angle)-.17f*bend);
        armR.localRotation=Quaternion.Euler(-46*bend,0,0)*armR.localRotation;
        if(!Warming) Harvest.Tick(dt);
        if(!Warming && !Walking && Production is { } order)
        {
            if(order.site)
            {
                var direction=order.site.transform.position-transform.position;
                direction.y=0;
                if(direction.sqrMagnitude>.001f)
                    transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),900*dt);
            }
            float stroke=Mathf.Sin(order.elapsed*10);
            armR.localRotation=Quaternion.Euler(45+30*stroke,0,0)*armR.localRotation;
            armL.localRotation=Quaternion.Euler(32-12*stroke,0,0)*armL.localRotation;
            body.localRotation=Quaternion.Euler(12+6*stroke,0,0)*torsoRest;
            Craft.Advance(this,dt);
        }
    }
}
