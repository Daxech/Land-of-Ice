using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(ExplorerMotor), typeof(SurvivalDisplay))]
public sealed class VikingSurvival : MonoBehaviour
{
    public GameObject hearthPrefab;
    [Min(1)] public float warmthRadius = 3.5f;
    [Min(0)] public float hungerPerSecond = .4f;
    [Min(0)] public float coolingPerSecond = .40f;
    [Min(0)] public float warmingPerSecond = .9f;
    [Range(1,100), Tooltip("При таком голоде поселенец съедает порцию из общего запаса.")]
    public float autoEatAt = 70f;
    [Range(-15,14), Tooltip("При такой температуре поселенец ищет доступный костёр.")]
    public float seekWarmthAt = 3f;
    public const float Normal = 15f, Freezing = 0f, Minimum = -15f;
    public float Health {get; private set;} = 100;
    public float Hunger {get; private set;}
    public float Temperature {get; private set;} = Normal;
    public bool AtFire {get; private set;}
    public bool InSnow {get; private set;}
    public bool Dead => Health <= 0;
    public bool Chilled => Temperature < Freezing && !AtFire;
    public System.Collections.Generic.List<Transform> fires {get; internal set;} = new();

    ExplorerMotor motor;
    Vector3 spawn;
    Quaternion facing;

    void Awake()
    {
        motor = GetComponent<ExplorerMotor>();
        SetHome();
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (Dead)
        {
            if (motor.Selected && keyboard != null && keyboard.rKey.wasPressedThisFrame) Respawn();
            return;
        }
        Advance(Time.deltaTime, motor.Selected && keyboard != null && keyboard.eKey.wasPressedThisFrame);
    }

    internal bool InWarmth(Vector3 p)
    {
        foreach(var fire in fires)
            if(fire && fire.gameObject.activeInHierarchy && (fire.position-p).sqrMagnitude <= warmthRadius*warmthRadius)
                return true;
        return false;
    }

    public void Advance(float dt, bool eat)
    {
        if (Dead || dt <= 0) return;
        Vector3 p = transform.position;
        AtFire = InWarmth(p);
        InSnow = NorthWeather.SnowDepth(p) >= 0;
        Hunger = Mathf.Min(100,Hunger + dt*hungerPerSecond);
        var bag=motor.Supplies;
        if(bag && (eat || (Hunger>=autoEatAt && bag.Berries+bag.Rations>0)))
            Hunger=bag.Eat(Hunger);
        float rate = AtFire ? warmingPerSecond : InSnow ? -coolingPerSecond : .13f;
        Temperature = Mathf.Clamp(Temperature + rate*dt, Minimum, Normal);
        float damage = Chilled ? Mathf.Lerp(1.5f,5f,(Freezing-Temperature)/(Freezing-Minimum)) : 0;
        if (Hunger >= 100) damage += 2;
        float recovery = AtFire && Temperature >= Freezing && Hunger < 75 ? 3 : 0;
        Health = Mathf.Clamp(Health + (recovery-damage)*dt,0,100);
        if (Dead) motor.enabled = false;
    }

    internal void Restore(GameSave.Settler state)
    {
        Health=Mathf.Clamp(state.health,0,100);
        Hunger=Mathf.Clamp(state.hunger,0,100);
        Temperature=Mathf.Clamp(state.temperature,Minimum,Normal);
    }

    internal void SetHome()
    {
        spawn=transform.position;
        facing=transform.rotation;
    }

    public void Respawn()
    {
        if (!Dead) return;
        var controller = GetComponent<CharacterController>();
        controller.enabled = false;
        transform.SetPositionAndRotation(spawn,facing);
        controller.enabled = true;
        Health = 100;
        Hunger = 0;
        Temperature = Normal;
        motor.enabled = true;
        // A free camera keeps its position even when a settler respawns.
        Advance(.001f,false);
    }
}
