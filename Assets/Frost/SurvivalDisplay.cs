using UnityEngine;

public sealed class SurvivalDisplay : MonoBehaviour
{
    VikingSurvival stats;
    ValleyCamera map;
    ExplorerMotor motor;
    GUIStyle text,number,center;
    Texture2D[] icons;
    static readonly Color Red = new Color32(255,104,97,255);
    static readonly Color Amber = new Color32(255,194,88,255);
    static readonly Color Blue = new Color32(105,211,255,255);
    static readonly Color Panel = new Color32(16,25,34,237);
    static readonly Color Track = new Color32(64,77,85,255);

    static Texture2D Icon(string pattern)
    {
        var rows=pattern.Split('/');
        var tex=new Texture2D(13,13,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        for(int y=0;y<13;y++)
            for(int x=0;x<13;x++)
                tex.SetPixel(x,12-y,rows[y][x]=='#'?Color.white:Color.clear);
        tex.Apply(false,true);
        return tex;
    }

    void Awake()
    {
        stats=GetComponent<VikingSurvival>();
        map=Camera.main.GetComponent<ValleyCamera>();
        motor=GetComponent<ExplorerMotor>();
        icons=new[]{
            Icon("............./..###...###../.#####.#####./#############/#############/#############/.###########./..#########../...#######.../....#####..../.....###...../......#....../............."),
            Icon("............./.......####../......######./.....#######./....########./....########./....#######../....######.../.....###...../...##......../.###........./.####......../...##........"),
            Icon(".....###...../....#...#..../....#...#.##./....#.#.#..../....#.#.#.##./....#.#.#..../....#.#.#..../...##.#.##.../...#.###.#.../...#.###.#.../...#.....#.../....#####..../.............")
        };
    }

    void OnDestroy()
    {
        if (icons!=null) foreach(var icon in icons) Destroy(icon);
    }

    static void Box(float x,float y,float w,float h,Color color,float radius=4)
    {
        if (w>0) GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
    }
    static void Label(Rect rect,string value,GUIStyle style,Color tint)
    {
        style.normal.textColor=tint;
        GUI.Label(rect,value,style);
    }
    void Row(int id,string title,string value,float fill,Color tint)
    {
        float y=26+43*id;
        GUI.color=tint;
        GUI.DrawTexture(new Rect(30,y+4,24,24),icons[id]);
        GUI.color=Color.white;
        Label(new Rect(67,y,148,21),title,text,Color.white);
        Label(new Rect(192,y,73,21),value,number,tint);
        Box(68,y+25,195,6,Track,3);
        Box(68,y+25,195*Mathf.Clamp01(fill),6,tint,3);
    }

    public static float Scale => Mathf.Clamp(Mathf.Min(Screen.width/1250f,Screen.height/710f),.72f,2);
    public bool Covers(Vector2 mouse)
    {
        float height = stats.Hunger>=85 ? 270 : 232;
        var p=new Vector2(mouse.x,Screen.height-mouse.y)/Scale;
        float bottom=Screen.height/Scale;
        if(new Rect(Screen.width/Scale-247,bottom-(motor.Working ? 81 : 46),232,motor.Working ? 66 : 31).Contains(p)) return true;
        return (motor.Party && motor.Party.Covers(mouse)) || new Rect(15,15,265,height-15).Contains(p) || new Rect(15,Screen.height/Scale-58,238,43).Contains(p);
    }

    void OnGUI()
    {
        if(!motor.Selected || Event.current.type!=EventType.Repaint) return;
        if(text==null)
        {
            text=new GUIStyle(GUI.skin.label){fontSize=15,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft,padding=new RectOffset()};
            number=new GUIStyle(text){alignment=TextAnchor.MiddleRight};
            center=new GUIStyle(text){alignment=TextAnchor.MiddleCenter,fontSize=14};
        }
        float scale=Scale;
        var previous=GUI.matrix;
        var tint=GUI.color;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        GUI.color=Color.white;
        Box(15,15,265,141,new Color32(194,167,119,215),12);
        Box(16,16,263,139,Panel,11);
        Row(0,"Здоровье",Mathf.CeilToInt(stats.Health)+" / 100",stats.Health/100,Red);
        Row(1,"Голод",Mathf.FloorToInt(stats.Hunger)+" %",stats.Hunger/100,stats.Hunger>=90?Red:Amber);
        Row(2,"Температура",stats.Temperature.ToString("F1").Replace('.',',')+" °C",
            Mathf.InverseLerp(VikingSurvival.Minimum,VikingSurvival.Normal,stats.Temperature),stats.AtFire?Amber:Blue);
        string info=motor.Warming ? (motor.Walking ? "Идёт к костру" : "Греется до +15 °C")
            : stats.AtFire ? "У костра    ·    В тепле"
            : stats.Chilled ? "Переохлаждение! Ищи костёр" : stats.InSnow ? "Мороз    ·    Ты замерзаешь" : "";
        if(!stats.Dead && info.Length>0)
        {
            Box(15,200,265,32,Panel,8);
            Label(new Rect(15,200,265,32),info,center,stats.AtFire?Amber:Blue);
        }
        var bag=motor.Supplies;
        if(bag && !stats.Dead && stats.Hunger>=85)
        {
            float y=info.Length>0?238:200;
            Box(15,y,265,32,Panel,8);
            Label(new Rect(15,y,265,32),bag.Berries+bag.Rations>0 ? "Сильный голод! [E] Поесть" : "Сильный голод! Ищи ягоды",center,Amber);
        }
        if(bag && !stats.Dead)
        {
            Box(15,162,265,32,Panel,8);
            Label(new Rect(15,162,265,32),$"Пайки  {bag.Rations}    Ягоды  {bag.Berries}    [E] Поесть",center,Amber);
            float y=Screen.height/scale-58;
            Box(15,y,238,43,Panel,9);
            Box(133,y+10,1,23,Track,0);
            Label(new Rect(15,y,118,43),"Ветки   "+bag.Twigs,center,Amber);
            Label(new Rect(134,y,119,43),"Камни   "+bag.Stones,center,Color.white);
            var work=motor.Harvest;
            if(!motor.Warming && work!=null && work.Progress>0)
            {
                Box(15,y-39,238,34,Panel,7);
                Label(new Rect(15,y-39,238,25),"Добыча",center,Color.white);
                Box(25,y-14,218*work.Progress,4,Amber,2);
            }
            else if(Time.time<bag.NoticeUntil || bag.HasAxe || bag.HasPick || bag.HasHoe)
            {
                string tools=bag.HasAxe && bag.HasPick ? "Топор   ·   Кирка" : bag.HasAxe ? "Топор" : bag.HasPick ? "Кирка" : "";
                if(bag.HasHoe) tools+=tools.Length>0 ? "   ·   Мотыга" : "Мотыга";
                Box(15,y-34,238,29,Panel,7);
                Label(new Rect(15,y-34,238,29),Time.time<bag.NoticeUntil?bag.Notice:tools,center,Color.white);
            }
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
            motor.Craft?.Draw();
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
        var party=motor.Party;
        if(party && party.Joined)
        {
            for(int i=0;i<2;i++)
            {
                var member=party.Member(i);
                var state=party.Stats(i);
                Rect card=party.Card(i);
                var color=member.Selected ? Amber : Blue;
                var name=i==0 ? "Викинг" : "Эйрик";
                var task=state.Dead ? "Погиб" : member.TaskName;
                Box(card.x,card.y,card.width,card.height,member.Selected ? Amber : Track,9);
                Box(card.x+2,card.y+2,card.width-4,card.height-4,Panel,7);
                Label(new Rect(card.x,card.y+3,card.width,22),name+" · "+task,center,color);
                string status=state.Dead ? "Выбрать и нажать R" :
                    $"HP {Mathf.CeilToInt(state.Health)}   Голод {Mathf.FloorToInt(state.Hunger)}%";
                Label(new Rect(card.x,card.y+24,card.width,22),status,center,
                    state.Dead || state.Chilled || state.Hunger>=85 ? Red : Color.white);
            }
            float mid=Screen.width/scale*.5f;
            Box(mid-85,Screen.height/scale-94,170,24,Panel,7);
            Label(new Rect(mid-85,Screen.height/scale-94,170,24),"Tab · Переключить",center,Amber);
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
        GUI.matrix=previous;
        GUI.color=tint;
    }
}
