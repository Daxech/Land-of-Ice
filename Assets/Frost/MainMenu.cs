using UnityEngine;
using UnityEngine.InputSystem;
using System.IO;

public sealed class MainMenu : MonoBehaviour
{
    static readonly string[] Choices={"Новая игра","Загрузить игру","Настройки","Выход"};
    static readonly Color Ivory=new Color32(255,244,218,255), Gold=new Color32(255,195,99,255);
    static readonly Color Dark=new Color32(12,27,40,246), Rim=new Color32(149,122,82,255);
    static readonly Color Ice=new Color32(165,216,231,255);
    ValleyCamera map;
    Camera view;
    ExplorerMotor leader;
    float zoom;
    bool settings,starting,playing;
    int focus;
    Vector2 pointer;
    string notice;
    GameSave pending;
    Texture2D shade,crest;
    GUIStyle text,heading;
    float Scale => Mathf.Min(Screen.width/640f,Screen.height/720f,1.8f);
    float Center => Mathf.Min(Screen.width/Scale*.5f,Mathf.Max(290,Screen.width/Scale*.265f));
    Rect Button(int i) => new Rect(Center-178,300+72*i,356,58);
    string FileName => Path.Combine(Application.persistentDataPath,"valley-v1.json");

    internal void Open(ValleyCamera cameraController,ExplorerMotor player)
    {
        map=cameraController;
        leader=player;
        view=GetComponent<Camera>();
        zoom=view.orthographicSize;
        leader.gameObject.SetActive(false);
        map.enabled=false;
        map.Follow(new Vector3(6,0,24));
        view.orthographicSize=Mathf.Min(12,48/Mathf.Max(1,view.aspect));
        map.panSpeed=PlayerPrefs.GetFloat("Valley.Pan",map.panSpeed);
        AudioListener.volume=PlayerPrefs.GetFloat("Valley.Volume",AudioListener.volume);
        crest=Resources.Load<Texture2D>("MenuCrest");
        shade=new Texture2D(128,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        for(int i=0;i<128;i++)
            shade.SetPixel(i,0,new Color(.023f,.067f,.109f,Mathf.Lerp(.96f,.12f,Mathf.SmoothStep(0,1,i/127f))));
        shade.Apply();
        pointer=new Vector2(-1,-1);
    }

    void OnDestroy() { if(shade) Destroy(shade); }

    void Choose(int i)
    {
        notice=null;
        if(settings)
        {
            if(i==2)
            {
                PlayerPrefs.SetFloat("Valley.Pan",map.panSpeed);
                PlayerPrefs.SetFloat("Valley.Volume",AudioListener.volume);
                PlayerPrefs.Save();
                settings=false;
                focus=2;
            }
            return;
        }
        switch(i)
        {
            case 0: starting=true; break;
            case 1:
                if(!File.Exists(FileName)) { notice="Сохранений пока нет. В игре нажмите F5."; return; }
                try { pending=GameSave.Read(FileName); starting=true; }
                catch(System.Exception ex) { notice="Не удалось прочитать сохранение"; Debug.LogWarning(ex.Message); }
                break;
            case 2: settings=true; focus=0; break;
            case 3:
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit();
#endif
                break;
        }
    }

    void Update()
    {
        var k=Keyboard.current;
        if(playing)
        {
            if(k!=null && k.f5Key.wasPressedThisFrame && leader.Party)
            {
                try { GameSave.Capture(leader).Write(FileName); leader.Supplies.Notify("Игра сохранена"); }
                catch(System.Exception ex) { leader.Supplies.Notify("Ошибка сохранения"); Debug.LogWarning(ex.Message); }
            }
            return;
        }
        if(starting) return;
        int count=settings ? 3 : 4;
        var mouse=Mouse.current;
        bool click=false;
        if(mouse!=null)
        {
            Vector2 pos=mouse.position.ReadValue();
            pos=new Vector2(pos.x,Screen.height-pos.y)/Scale;
            for(int i=0;i<count;i++)
            {
                if(!Button(i).Contains(pos)) continue;
                if(pos!=pointer || mouse.leftButton.isPressed) focus=i;
                if(settings && i<2)
                {
                    if(mouse.leftButton.isPressed) Adjust(i,Mathf.InverseLerp(Button(i).x+17,Button(i).xMax-17,pos.x));
                }
                else click=mouse.leftButton.wasPressedThisFrame;
            }
            pointer=pos;
        }
        if(k!=null)
        {
            if(k.escapeKey.wasPressedThisFrame && settings) { Choose(2); return; }
            if(k.upArrowKey.wasPressedThisFrame) focus=(focus+count-1)%count;
            if(k.downArrowKey.wasPressedThisFrame) focus=(focus+1)%count;
            if(settings && focus<2)
            {
                if(k.leftArrowKey.wasPressedThisFrame) Adjust(focus,Value(focus)-.05f);
                if(k.rightArrowKey.wasPressedThisFrame) Adjust(focus,Value(focus)+.05f);
            }
            click|=k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
        }
        if(click) Choose(focus);
    }

    float Value(int i) => i==0 ? AudioListener.volume : Mathf.InverseLerp(4,34,map.panSpeed);
    void Adjust(int i,float value)
    {
        if(i==0) AudioListener.volume=Mathf.Clamp01(value);
        else map.panSpeed=Mathf.Lerp(4,34,value);
    }

    // Enable gameplay after the menu click has been processed by the input system.
    void LateUpdate()
    {
        if(!starting) return;
        starting=false;
        playing=true;
        view.orthographicSize=zoom;
        map.Follow(leader.transform.position);
        map.enabled=true;
        leader.gameObject.SetActive(true);
        if(shade) Destroy(shade);
    }

    internal void Restore(ExplorerMotor motor)
    {
        if(pending==null || motor!=leader) return;
        pending.Apply(leader);
        pending=null;
        map.Follow(leader.Party.Selected.transform.position);
        leader.Supplies.Notify("Игра загружена");
    }

    void Label(Rect rect,string value,Color color,GUIStyle style)
    {
        style.normal.textColor=color;
        GUI.Label(rect,value,style);
    }

    void OnGUI()
    {
        if(playing || Event.current.type!=EventType.Repaint) return;
        text??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,padding=new RectOffset(),fontSize=21};
        heading??=new GUIStyle(text){fontSize=55};
        var matrix=GUI.matrix;
        var tint=GUI.color;
        GUI.color=Color.white;
        GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));
        float w=Screen.width/Scale,h=Screen.height/Scale;
        GUI.DrawTexture(new Rect(0,0,w,h),shade);
        if(crest) GUI.DrawTexture(new Rect(Center-125,67,250,116),crest);
        var title=new Rect(Center-280,181,560,76);
        Label(title,settings?"Настройки":"LAND OF ICE",Dark,heading);
        title.y-=3;
        Label(title,settings?"Настройки":"LAND OF ICE",Ivory,heading);
        SurvivalDisplay.Box(Center-175,268,350,2,Rim,0);
        SurvivalDisplay.Box(Center-29,267,58,4,Gold,2);
        for(int i=0;i<(settings?3:4);i++)
        {
            var r=Button(i);
            bool active=focus==i;
            SurvivalDisplay.Frame(r,active?Gold:Rim);
            if(active) SurvivalDisplay.Box(r.x+2,r.y+2,r.width-4,r.height-4,new Color32(52,78,87,255),7);
            if(settings && i<2)
            {
                float v=Value(i);
                text.fontSize=17;
                Label(new Rect(r.x,r.y+3,r.width,30),i==0?$"Громкость   {v*100:0}%":$"Скорость камеры   {map.panSpeed:0}",Ivory,text);
                SurvivalDisplay.Box(r.x+17,r.y+40,r.width-34,5,new Color32(77,98,110,255),2);
                SurvivalDisplay.Box(r.x+17,r.y+40,(r.width-34)*v,5,Gold,2);
                SurvivalDisplay.Box(r.x+11+(r.width-34)*v,r.y+36,13,13,Ivory,7);
            }
            else
            {
                text.fontSize=21;
                if(active) SurvivalDisplay.Box(r.x+9,r.y+13,4,32,Gold,2);
                Label(r,settings?"Назад":Choices[i],active?Gold:Ivory,text);
            }
        }
        text.fontSize=16;
        if(notice!=null) Label(new Rect(Center-249,590,498,36),notice,Ice,text);
        GUI.matrix=matrix;
        GUI.color=tint;
    }
}
