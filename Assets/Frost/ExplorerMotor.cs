using UnityEngine;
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
    public Settlement Party {get; private set;}
    public bool Selected => !Party || Party.Selected==this;
    public string TaskName => pending!=null ? pending.Name : Harvest!=null && Harvest.Busy ? "Добыча" : Walking ? "Идёт" : "Свободен";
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
    public bool Walking => corners != null;

    void Start()
    {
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
    }

    public bool IssueOrder(Vector2 screen)
    {
        if(!isActiveAndEnabled || !view.pixelRect.Contains(screen) || (hud && hud.Covers(screen))) return false;
        Ray ray=view.ScreenPointToRay(screen);
        if(!Physics.Raycast(ray,out var hit,100,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return false;
        if(hit.collider==controller) { Stop(); return true; }
        // Reject water before NavMesh.SamplePosition can snap the click to a bank.
        var path=routes.IsWater(hit) ? null : routes.Route(transform.position,hit.point);
        return BeginRoute(path,hit.point,null);
    }

    bool BeginRoute(Vector3[] path, Vector3 destination, GroundSupplies.Item item)
    {
        Stop();
        if(path==null || path.Length==0)
        {
            marker=destination;
            failedUntil=Time.time+.65f;
            return false;
        }
        pending=item;
        corners=path;
        marker=path[path.Length-1];
        index=0;
        stalled=failedUntil=0;
        return true;
    }

    void Stop()
    {
        Harvest?.Cancel();
        pending=null;
        gathering=0;
        corners=null;
        stalled=failedUntil=0;
    }
    void OnDisable()
    {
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
        var point=view.WorldToScreenPoint(marker);
        if(point.z<=0) return;
        float size=Mathf.Clamp(view.pixelHeight*.47f/view.orthographicSize,24,76);
        var old=GUI.color;
        GUI.color=Walking ? new Color(1,.855f,.28f) : new Color(1,.23f,.16f);
        GUI.DrawTexture(new Rect(point.x-size/2,Screen.height-point.y-size*.41f,size,size*.82f),ring);
        GUI.color=old;
    }
    internal void ApproachItem(GroundSupplies.Item item)
    {
        if(item.kind==GroundSupplies.Kind.Rescue && Supplies.Rations+Supplies.Berries==0)
        {
            Supplies.Notify("Сначала найди еду");
            return;
        }
        var goal=item.Position;
        BeginRoute(routes.Route(transform.position,goal),goal,item);
    }

    void Update()
    {
        if(!Selected || Party.ConsumedClick)
        {
            Hovered=null;
            Harvest.Hover(view,Vector2.zero,false);
            Tick(Time.deltaTime);
            return;
        }
        if(Craft.HandleInput())
        {
            Hovered=null;
            Harvest.Hover(view,Vector2.zero,false);
            Stop();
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
                Stop();
                var path=Harvest.Approach();
                if(path!=null && BeginRoute(path,Harvest.LabelPoint,null)) Harvest.Begin();
            }
        }
        if(Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame) Stop();
        Tick(Time.deltaTime);
    }

    void Tick(float dt)
    {
        if(dt<=0) return;
        Vector3 start=transform.position;
        Vector3 offset=Vector3.zero;
        float bend=0;
        if(pending!=null && !pending.Available) Stop();
        if(pending!=null && (pending.Position-start).sqrMagnitude<.81f)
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
                Stop();
            }
        }
        while(Walking)
        {
            offset=corners[index]-start;
            offset.y=0;
            if(offset.sqrMagnitude>.0064f) break;
            if(++index==corners.Length) { corners=null; pending=null; }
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
            if(stalled>.6f) { Stop(); failedUntil=Time.time+.65f; }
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
        Harvest.Tick(dt);
    }
}
