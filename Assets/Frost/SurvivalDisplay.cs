using UnityEngine;

public sealed class SurvivalDisplay : MonoBehaviour
{
    VikingSurvival stats;
    ValleyCamera map;
    ExplorerMotor motor;
    GUIStyle text,number,center,count,small;
    Texture2D atlas;
    static readonly string[] Names={"Ветки","Камни","Пайки · E — поесть","Ягоды · E — поесть","Викинг","Эйрик","Топор","Кирка","Мотыга"};
    static readonly Color Rim=new Color32(149,122,82,255);
    static readonly Color Ivory=new Color32(255,239,209,255);
    static readonly Color Teal=new Color32(96,225,182,255);
    static readonly Color Red = new Color32(255,104,97,255);
    static readonly Color Amber = new Color32(255,194,88,255);
    static readonly Color Blue = new Color32(105,211,255,255);
    static readonly Color Panel = new Color32(16,25,34,237);
    static readonly Color Track = new Color32(64,77,85,255);

    void Awake()
    {
        stats=GetComponent<VikingSurvival>();
        map=Camera.main.GetComponent<ValleyCamera>();
        motor=GetComponent<ExplorerMotor>();
        atlas=Resources.Load<Texture2D>("HudIcons");
    }

    internal void Icon(int id,Rect rect)
    {
        // Six columns, two rows. Inset the UVs to avoid bleeding from adjacent tiles.
        var uv=new Rect((id%6+.01f)/6,(1-id/6+.01f)/2,.98f/6,.98f/2);
        GUI.DrawTextureWithTexCoords(rect,atlas,uv);
    }

    internal static void Box(float x,float y,float w,float h,Color color,float radius=4)
    {
        if (w>0) GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
    }
    static void Label(Rect rect,string value,GUIStyle style,Color tint)
    {
        style.normal.textColor=tint;
        GUI.Label(rect,value,style);
    }
    internal static void Frame(Rect r,Color edge)
    {
        Box(r.x,r.y+3,r.width,r.height,new Color(0,0,0,.26f),9);
        Box(r.x,r.y,r.width,r.height,edge,9);
        Box(r.x+1,r.y+1,r.width-2,r.height-2,Panel,8);
    }

    void Row(int id,string title,string value,float fill,Color tint)
    {
        float y=Vitals.y+36+32*id;
        Icon(9+id,new Rect(26,y,22,22));
        Label(new Rect(57,y-3,130,21),title,text,Ivory);
        Label(new Rect(185,y-3,91,21),value,number,tint);
        Box(57,y+19,219,5,Track,2);
        Box(57,y+19,219*Mathf.Clamp01(fill),5,tint,2);
    }

    public static float Scale => Mathf.Clamp(Mathf.Min(Screen.width/1250f,Screen.height/710f),.65f,2);
    static Rect Stock => new Rect(15,15,364,49);
    static Rect Tools => new Rect(388,15,122,49);
    static Rect Vitals => new Rect(15,Screen.height/Scale-155,275,140);
    static Rect StockCell(int i)=>new Rect(Stock.x+2+i*90,Stock.y,90,Stock.height);
    static Rect ToolCell(int i)=>new Rect(Tools.x+4+i*38,Tools.y,38,Tools.height);
    static Vector2 ScreenToHud(Vector2 point)=>new Vector2(point.x,Screen.height-point.y)/Scale;

    public bool PanelAt(Vector2 mouse)
    {
        var p=ScreenToHud(mouse);
        float bottom=Screen.height/Scale;
        if(motor.Craft!=null && !motor.Craft.IsOpen && new Rect(Screen.width/Scale-247,bottom-(motor.Working ? 81 : 46),232,motor.Working ? 66 : 31).Contains(p)) return true;
        if(Stock.Contains(p) || Tools.Contains(p) || Vitals.Contains(p)) return true;
        if(new Rect(15,Vitals.y-NoticeHeight(),275,NoticeHeight()).Contains(p)) return true;
        return motor.Craft!=null && motor.Craft.Covers(p);
    }

    public bool Covers(Vector2 mouse) => PanelAt(mouse) || (motor.Party && motor.Party.Covers(mouse));

    bool ProgressVisible => !motor.Warming && (motor.Production!=null || (motor.Harvest!=null && motor.Harvest.Progress>0));
    bool HasMessage => motor.Supplies && Time.time<motor.Supplies.NoticeUntil;
    bool HasWeather => motor.Warming || stats.AtFire || stats.Chilled || stats.InSnow;
    float NoticeHeight() => (HasWeather ? 34 : 0)+(stats.Hunger>=85 ? 34 : 0)+(ProgressVisible || HasMessage ? 34 : 0);

    void Strip(ref float y,string message,Color tint,float progress=0)
    {
        y-=34;
        Box(15,y,275,29,Panel,7);
        Label(new Rect(15,y,275,27),message,center,tint);
        if(progress>0) Box(23,y+24,259*progress,3,Amber,1);
    }

    void DrawInventory(GroundSupplies bag,Vector2 mouse)
    {
        Frame(Stock,Rim);
        Frame(Tools,Rim);
        int hovered=-1;
        Rect anchor=default;
        for(int i=0;i<4;i++)
        {
            var r=StockCell(i);
            if(i>0) Box(r.x,r.y+9,1,31,Track,0);
            if(r.Contains(mouse))
            {
                hovered=i;
                anchor=r;
                Box(r.x+3,r.y+4,r.width-6,41,Track,6);
            }
            int amount=i==0 ? bag.Twigs : i==1 ? bag.Stones : i==2 ? bag.Rations : bag.Berries;
            Icon(i,new Rect(r.x+7,r.y+8,33,33));
            Label(new Rect(r.x+39,r.y,49,r.height),amount.ToString(),count,amount>0?Ivory:new Color32(167,178,188,255));
        }
        for(int i=0;i<3;i++)
        {
            var r=ToolCell(i);
            bool owned=bag.Owns((GroundSupplies.Tool)i);
            if(r.Contains(mouse)) { hovered=i+6; anchor=r; }
            GUI.color=owned ? Color.white : new Color(.7f,.77f,.83f,.38f);
            Icon(i+6,new Rect(r.x+4,r.y+9,30,30));
            GUI.color=Color.white;
            if(owned) Box(r.x+12,r.y+40,14,2,Teal,1);
        }
        if(hovered<0) return;
        string hint=Names[hovered];
        if(hovered>=6 && !bag.Owns((GroundSupplies.Tool)(hovered-6))) hint+=" · B → "+(hovered-2);
        float w=center.CalcSize(new GUIContent(hint)).x+26;
        float x=Mathf.Max(87,anchor.center.x-w*.5f);
        Box(x,70,w,28,Panel,6);
        Label(new Rect(x,70,w,28),hint,center,Ivory);
    }

    void DrawPortraits(Settlement party,Vector2 mouse)
    {
        for(int i=0;i<(party.Joined ? 2 : 1);i++)
        {
            var member=party.Member(i);
            var state=party.Stats(i);
            var card=party.Card(i);
            bool hover=card.Contains(mouse);
            bool danger=state.Chilled || state.Hunger>=85 || state.Health<30;
            Frame(card,member.Selected ? Amber : hover ? Ivory : Rim);
            if(member.Selected) Box(card.x-6,card.y+14,4,42,Amber,2);
            GUI.color=state.Dead ? new Color(.45f,.45f,.5f) : Color.white;
            Icon(4+i,new Rect(card.x+5,card.y+5,54,54));
            GUI.color=Color.white;
            Box(card.x+5,card.y+61,54,4,Track,2);
            Box(card.x+5,card.y+61,54*state.Health/100,4,danger ? Red : Teal,2);
            if(danger || member.Warming)
            {
                Box(card.xMax-14,card.y-3,20,20,danger?Red:Blue,10);
                Label(new Rect(card.xMax-14,card.y-4,20,20),state.Dead?"×":danger?"!":"+",center,Panel);
            }
            if(!hover) continue;
            var tip=new Rect(card.xMax+9,card.y,232,70);
            Frame(tip,Rim);
            string task=state.Dead ? "Погиб · R" : member.TaskName;
            Label(new Rect(tip.x+12,tip.y+5,210,20),Names[4+i]+" · "+task,text,Amber);
            Label(new Rect(tip.x+12,tip.y+26,210,19),$"Здоровье {Mathf.CeilToInt(state.Health)}   Голод {Mathf.FloorToInt(state.Hunger)}%",small,Ivory);
            Label(new Rect(tip.x+12,tip.y+45,210,19),$"{state.Temperature:F1} °C"+(party.Joined ? "    Tab · Сменить героя" : ""),small,Blue);
        }
    }

    void OnGUI()
    {
        if(!motor || !motor.Selected || motor.Craft==null || Event.current.type!=EventType.Repaint) return;
        if(text==null)
        {
            text=new GUIStyle(GUI.skin.label){fontSize=15,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft,padding=new RectOffset()};
            small=new GUIStyle(text){fontSize=13};
            number=new GUIStyle(text){alignment=TextAnchor.MiddleRight};
            center=new GUIStyle(text){alignment=TextAnchor.MiddleCenter,fontSize=14};
            count=new GUIStyle(center){fontSize=18};
        }
        float scale=Scale;
        var previous=GUI.matrix;
        var tint=GUI.color;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        GUI.color=Color.white;
        var bag=motor.Supplies;
        var party=motor.Party;
        var pointer=UnityEngine.InputSystem.Mouse.current;
        var mouse=pointer!=null ? ScreenToHud(pointer.position.ReadValue()) : Vector2.negativeInfinity;
        if(bag && !stats.Dead)
        {
            Frame(Vitals,Rim);
            string name=party && motor==party.Recruit ? "Эйрик" : "Викинг";
            Label(new Rect(28,Vitals.y+5,96,23),name,text,Amber);
            Label(new Rect(120,Vitals.y+5,156,23),motor.TaskName,number,Teal);
            Box(28,Vitals.y+30,248,1,Track,0);
            Row(0,"Здоровье",Mathf.CeilToInt(stats.Health)+" / 100",stats.Health/100,Red);
            Row(1,"Голод",Mathf.FloorToInt(stats.Hunger)+" %",stats.Hunger/100,stats.Hunger>=90?Red:Amber);
            Row(2,"Температура",stats.Temperature.ToString("F1").Replace('.',',')+" °C",
                Mathf.InverseLerp(VikingSurvival.Minimum,VikingSurvival.Normal,stats.Temperature),stats.AtFire?Amber:Blue);
            float y=Vitals.y;
            var work=motor.Harvest;
            if(ProgressVisible && motor.Production is { } order)
                Strip(ref y,$"{order.Activity} · {Mathf.CeilToInt(order.Remaining)} с",Ivory,order.Progress);
            else if(ProgressVisible) Strip(ref y,"Добыча",Ivory,work.Progress);
            else if(HasMessage) Strip(ref y,bag.Notice,Ivory);
            if(HasWeather)
            {
                string info=motor.Warming ? (motor.Walking ? "Идёт к костру" : "Греется до +15 °C")
                    : stats.AtFire ? "У костра    ·    В тепле"
                    : stats.Chilled ? "Переохлаждение! Ищи костёр" : "Мороз    ·    Ты замерзаешь";
                Strip(ref y,info,stats.AtFire?Amber:Blue);
            }
            if(stats.Hunger>=85) Strip(ref y,bag.Berries+bag.Rations>0 ? "Сильный голод! [E] Поесть" : "Сильный голод! Ищи ягоды",Amber);
            if(work!=null && work.Hint!=null && work.Progress==0)
            {
                var point=Camera.main.WorldToScreenPoint(work.LabelPoint);
                float left=Mathf.Clamp(point.x/scale-103,0,Screen.width/scale-206);
                float top=Mathf.Max(0,(Screen.height-point.y)/scale-48);
                Box(left,top,206,30,Panel,7);
                Label(new Rect(left,top,206,30),work.Hint,center,Amber);
            }
            if(motor.Hovered!=null && motor.Hovered.model && !motor.Hovered.consumed && motor.Hovered.kind!=GroundSupplies.Kind.Rescue)
            {
                var pos=Camera.main.WorldToScreenPoint(motor.Hovered.Position);
                var item=motor.Hovered;
                bool bed=item.kind==GroundSupplies.Kind.Bed;
                float width=bed ? 255 : 170;
                float left=Mathf.Clamp(pos.x/scale-width*.5f,0,Screen.width/scale-width);
                float top=Mathf.Max(0,(Screen.height-pos.y)/scale-61);
                string hint=bed ? (bag.Berries>0 ? "ЛКМ · Посадить куст за 1 порцию" : "Для посадки нужна 1 порция ягод")
                    : item.Available ? item.Name+"   ·   ЛКМ" : $"Ягоды через {item.bush.SecondsLeft} с";
                Box(left,top,width,30,Panel,7);
                Label(new Rect(left,top,width,30),hint,center,Amber);
            }
        }
        if(!stats.Dead)
        {
            motor.Craft.Draw();
        }
        if(!stats.Dead && !motor.Craft.IsOpen)
        {
            float x=Screen.width/scale-247;
            float y=Screen.height/scale-46;
            Box(x,y,232,31,Panel,8);
            Label(new Rect(x,y,232,31),map.Tracking ? "[F]  Отсоединить камеру" : "[F]  Следить за героем",center,Blue);
            if(motor.Working)
            {
                Box(x,y-35,232,31,Panel,8);
                Label(new Rect(x,y-35,232,31),(motor.Waiting ? "Поиск · " : "")+motor.WorkName+"   ·   Esc — стоп",center,Amber);
            }
        }
        if(stats.Dead)
        {
            float w=Screen.width/scale,h=Screen.height/scale;
            Box(0,0,w,h,new Color(0,0,0,.5f),0);
            Box(w/2-155,h/2-47,310,94,Panel,12);
            Label(new Rect(w/2-155,h/2-32,310,26),"Ты погиб",center,Red);
            Label(new Rect(w/2-155,h/2+4,310,26),"[R] Возродиться",center,Color.white);
        }
        if(party && party.Joined && !motor.Craft.IsOpen)
        {
            var point=Camera.main.WorldToScreenPoint(motor.transform.position+Vector3.up*2.35f);
            if(point.z>0 && !stats.Dead)
            {
                float x=point.x/scale-37,y=(Screen.height-point.y)/scale-22;
                Box(x,y,74,22,Panel,7);
                Label(new Rect(x,y,74,22),motor==party.Recruit?"Эйрик":"Викинг",center,Amber);
            }
        }
        else if(party && !stats.Dead && !motor.Craft.IsOpen)
        {
            var r=party.HelpLabel();
            Box(r.x,r.y,r.width,r.height,Panel,8);
            Label(r,bag.Rations+bag.Berries>0 ? "ЛКМ · Спасти за 1 порцию еды" : "Без сознания · Нужна еда",center,Amber);
        }
        if(party) DrawPortraits(party,mouse);
        if(bag && !stats.Dead) DrawInventory(bag,mouse);
        GUI.matrix=previous;
        GUI.color=tint;
    }
}
