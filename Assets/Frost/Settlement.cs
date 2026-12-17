using UnityEngine;
using UnityEngine.InputSystem;

// Process selection before either character reads movement, eating or respawn input.
[DefaultExecutionOrder(-100)]
public sealed class Settlement : MonoBehaviour
{
    ExplorerMotor leader, recruit;
    VikingSurvival leaderStats, recruitStats;
    Transform outfit;
    Vector3 standingPosition;
    Quaternion standingRotation;
    Camera view;
    GroundSupplies.Item rescue;
    public ExplorerMotor Selected { get; private set; }
    public bool Joined { get; private set; }
    public bool ConsumedClick { get; private set; }
    public ExplorerMotor Recruit => recruit;
    public Vector3 RecruitHome {get; private set;}

    public void Setup(ExplorerMotor first, ExplorerMotor second, ValleyRoutes routes)
    {
        leader=Selected=first;
        recruit=second;
        view=Camera.main;
        leaderStats=first.GetComponent<VikingSurvival>();
        recruitStats=second.GetComponent<VikingSurvival>();
        recruitStats.fires=leaderStats.fires;
        var origin=first.transform.position;
        for(int i=0;i<32;i++)
        {
            var point=origin+Quaternion.Euler(0,i*45,0)*Vector3.forward*(3.9f+i/8);
            var path=routes.Route(origin,point);
            if(path==null || path.Length==0) continue;
            var spot=path[path.Length-1];
            if((spot-point).sqrMagnitude>.8f || first.Supplies.HasItem(spot,Quaternion.identity,Vector3.one*1.1f)) continue;
            second.transform.SetPositionAndRotation(spot,Quaternion.Euler(0,125,0));
            break;
        }
        RecruitHome=second.transform.position;
        recruitStats.SetHome();
        outfit=second.body;
        while(outfit.parent!=second.transform) outfit=outfit.parent;
        standingPosition=outfit.localPosition;
        standingRotation=outfit.localRotation;
        outfit.localPosition=new Vector3(0,.39f,1);
        outfit.localRotation=Quaternion.Euler(-90,0,0)*standingRotation;
        var tint=new MaterialPropertyBlock();
        foreach(var renderer in outfit.GetComponentsInChildren<MeshRenderer>())
        {
            var slots=renderer.sharedMaterials;
            for(int i=0;i<slots.Length;i++)
            {
                Color color;
                switch(slots[i].name)
                {
                    case "Cloak": color=new Color32(38,155,126,255); break;
                    case "Fold": color=new Color32(16,87,83,255); break;
                    case "Tunic": color=new Color32(115,72,45,255); break;
                    case "Beard": case "Braid": color=new Color32(72,43,32,255); break;
                    default: continue;
                }
                tint.SetColor("_BaseColor",color);
                renderer.SetPropertyBlock(tint,i);
            }
        }
        second.gameObject.SetActive(true);
        rescue=first.Supplies.RegisterRescue(this);
    }

    internal void Rescue()
    {
        if(Joined || !leader.Supplies.GiveFood()) return;
        Join();
    }

    internal void Join()
    {
        Joined=true;
        outfit.SetLocalPositionAndRotation(standingPosition,standingRotation);
        var cc=recruit.GetComponent<CharacterController>();
        cc.enabled=true;
        Physics.IgnoreCollision(cc,leader.GetComponent<CharacterController>());
        recruitStats.enabled=true;
        recruit.GetComponent<SurvivalDisplay>().enabled=true;
        recruit.enabled=true;
        leader.Supplies.Notify("Эйрик присоединился · Tab");
    }

    internal void Select(ExplorerMotor actor)
    {
        if(!Joined || actor==Selected) return;
        Selected.Craft.Close();
        Selected=actor;
        actor.Craft.Bind(actor);
        view.GetComponent<ValleyCamera>().target=actor.transform;
    }

    public Rect Card(int index) => new Rect(15,80+index*79,64,70);

    int PortraitAt(Vector2 screen)
    {
        var p=new Vector2(screen.x,Screen.height-screen.y)/SurvivalDisplay.Scale;
        if(Card(0).Contains(p)) return 0;
        if(Joined && Card(1).Contains(p)) return 1;
        return -1;
    }

    public Rect HelpLabel()
    {
        var p=view.WorldToScreenPoint(recruit.transform.position+Vector3.up*.45f);
        return new Rect(p.x/SurvivalDisplay.Scale-114,(Screen.height-p.y)/SurvivalDisplay.Scale-66,228,30);
    }

    public bool Covers(Vector2 screen)
    {
        var p=new Vector2(screen.x,Screen.height-screen.y)/SurvivalDisplay.Scale;
        return PortraitAt(screen)>=0 || (!Joined && !Selected.Craft.IsOpen && HelpLabel().Contains(p));
    }

    void Update()
    {
        var key=Keyboard.current;
        if(key!=null && key.f5Key.wasPressedThisFrame) GameSave.Save(leader);
        var mouse=Mouse.current;
        HandleSelection(key!=null && key.tabKey.wasPressedThisFrame,
            mouse!=null && mouse.leftButton.wasPressedThisFrame,mouse?.position.ReadValue() ?? Vector2.zero);
    }

    void HandleSelection(bool cycle,bool click,Vector2 point)
    {
        ConsumedClick=false;
        if(!Selected) return;
        if(Joined && cycle)
        {
            Select(Selected==leader ? recruit : leader);
            ConsumedClick=true;
            return;
        }
        if(!click || !view.pixelRect.Contains(point)) return;
        int portrait=PortraitAt(point);
        if(portrait>=0)
        {
            Select(Member(portrait));
            ConsumedClick=true;
            return;
        }
        if(Selected.Craft.IsOpen || !Selected.enabled) return;
        if(!Joined && Covers(point) && !Selected.GetComponent<SurvivalDisplay>().PanelAt(point))
        {
            leader.ApproachItem(rescue);
            ConsumedClick=true;
        }
        else if(Joined && !Selected.GetComponent<SurvivalDisplay>().Covers(point))
        {
            var other=Selected==leader ? recruit : leader;
            // Use a forgiving hit area even when a physics ray hits the terrain behind the character.
            var bounds=new Bounds(other.transform.position+Vector3.up*1.03f,new Vector3(1,2.1f,1));
            if(bounds.IntersectRay(view.ScreenPointToRay(point)))
            {
                Select(other);
                ConsumedClick=true;
            }
        }
    }

    public ExplorerMotor Member(int index) => index==0 ? leader : recruit;
    public VikingSurvival Stats(int index) => index==0 ? leaderStats : recruitStats;
}
