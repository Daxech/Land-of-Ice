using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
internal sealed class GameSave
{
    internal static string Slot => Path.Combine(Application.persistentDataPath,"valley-v1.json");
    internal static GameSave Pending { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetPending() => Pending=null;

    internal static void Save(ExplorerMotor leader)
    {
        try { Capture(leader).Write(Slot); leader.Supplies.Notify("Игра сохранена"); }
        catch(Exception ex) { leader.Supplies.Notify("Ошибка сохранения"); Debug.LogWarning(ex.Message); }
    }

    [Serializable]
    internal struct Settler
    {
        public Vector3 position;
        public Quaternion rotation;
        public float health,hunger,temperature;
        public int job;
        public Settler(ExplorerMotor motor)
        {
            position=motor.transform.position;
            rotation=motor.transform.rotation;
            var state=motor.GetComponent<VikingSurvival>();
            health=state.Health;
            hunger=state.Hunger;
            temperature=state.Temperature;
            job=motor.SavedJob;
        }
    }

    [Serializable]
    internal struct Building
    {
        public int recipe;
        public Vector3 position;
        public Quaternion rotation;
        public bool planted;
        public int seconds;
    }

    [Serializable]
    internal struct Fruit
    {
        public Vector3 position;
        public int seconds;
    }

    public int version;
    public Settler leader,recruit;
    public bool joined,selectRecruit,axe,pick,hoe;
    public int twigs,stones,berries,rations;
    public List<Vector3> remaining=new(),removed=new();
    public List<Fruit> bushes=new();
    public List<Building> buildings=new();

    internal static GameSave Capture(ExplorerMotor motor)
    {
        var party=motor.Party;
        var bag=motor.Supplies;
        var data=new GameSave {
            version=1,leader=new Settler(motor),joined=party.Joined,
            selectRecruit=party.Selected==party.Recruit,
            axe=bag.HasAxe,pick=bag.HasPick,hoe=bag.HasHoe,
            twigs=bag.Twigs,stones=bag.Stones,berries=bag.Berries,rations=bag.Rations
        };
        if(data.joined) data.recruit=new Settler(party.Recruit);
        data.removed.AddRange(motor.Navigation.Removed);
        foreach(var item in bag.Items)
        {
            if(item.kind==GroundSupplies.Kind.Stone || item.kind==GroundSupplies.Kind.Twig)
                data.remaining.Add(item.Position);
            if(item.bush && !item.bush.Planted)
                data.bushes.Add(new Fruit{position=item.Position,seconds=item.bush.SecondsLeft});
        }
        motor.Craft.SaveBuildings(data);
        return data;
    }

    internal void Apply(ExplorerMotor motor)
    {
        var party=motor.Party;
        motor.Navigation.RestoreRemoved(removed);
        motor.Supplies.Restore(this);
        foreach(var building in buildings) motor.Craft.RestoreBuilding(building);
        if(joined)
        {
            party.Join();
            party.Recruit.Restore(recruit);
            if(selectRecruit) party.Select(party.Recruit);
        }
        motor.Restore(leader);
        Physics.SyncTransforms();
    }

    internal void Write(string path)
    {
        string temp=path+".tmp";
        File.WriteAllText(temp,JsonUtility.ToJson(this));
        if(File.Exists(path)) File.Replace(temp,path,null);
        else File.Move(temp,path);
    }

    internal static GameSave Read(string path)
    {
        var data=JsonUtility.FromJson<GameSave>(File.ReadAllText(path));
        if(data==null || data.version!=1 || data.remaining==null || data.bushes==null ||
           data.buildings==null || data.removed==null || data.leader.rotation==default ||
           data.buildings.Exists(b=>b.recipe<0 || b.recipe>3))
            throw new InvalidDataException("Invalid Land of Ice save");
        return data;
    }
}
