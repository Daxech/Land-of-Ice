using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(ExplorerMotor), typeof(SurvivalDisplay))]
public sealed class VikingSurvival : MonoBehaviour
{
    public Transform hearth;
    [Min(1)] public float warmthRadius = 3.5f;
    [Min(0)] public float hungerPerSecond = .4f;
    [Min(0)] public float coolingPerSecond = .40f;
    [Min(0)] public float warmingPerSecond = .9f;
    public const float Normal = 15f, Freezing = 0f, Minimum = -15f;
    public float Health {get; private set;} = 100;
    public float Hunger {get; private set;}
    public float Temperature {get; private set;} = Normal;
    public bool AtFire {get; private set;}
    public bool InSnow {get; private set;}
    public bool Dead => Health <= 0;
    public bool Chilled => Temperature < Freezing && !AtFire;
    public readonly System.Collections.Generic.List<Transform> fires = new();
    public bool InCamp {get; private set;}
    public bool CanEat => InCamp && Hunger >= 1 && !Dead;

    ExplorerMotor motor;
    Vector3 spawn;
    Quaternion facing;

    void Awake()
    {
        motor = GetComponent<ExplorerMotor>();
        spawn = transform.position;
        facing = transform.rotation;
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (Dead)
        {
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame) Respawn();
            return;
        }
        Advance(Time.deltaTime, keyboard != null && keyboard.eKey.wasPressedThisFrame);
    }

    public void Advance(float dt, bool eat)
    {
        if (Dead || dt <= 0) return;
        Vector3 p = transform.position;
        InCamp = hearth && (hearth.position-p).sqrMagnitude <= warmthRadius*warmthRadius;
        AtFire = InCamp;
        foreach(var fire in fires)
            if(fire && (fire.position-p).sqrMagnitude <= warmthRadius*warmthRadius) { AtFire=true; break; }
        InSnow = NorthWeather.SnowDepth(p) >= 0;
        Hunger = Mathf.Min(100,Hunger + dt*hungerPerSecond);
        if (eat && CanEat) Hunger = 0;
        float rate = AtFire ? warmingPerSecond : InSnow ? -coolingPerSecond : .13f;
        Temperature = Mathf.Clamp(Temperature + rate*dt, Minimum, Normal);
        float damage = Chilled ? Mathf.Lerp(1.5f,5f,(Freezing-Temperature)/(Freezing-Minimum)) : 0;
        if (Hunger >= 100) damage += 2;
        float recovery = AtFire && Temperature >= Freezing && Hunger < 75 ? 3 : 0;
        Health = Mathf.Clamp(Health + (recovery-damage)*dt,0,100);
        if (Dead) motor.enabled = false;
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
        Camera.main.GetComponent<ValleyCamera>().Follow(spawn);
        Advance(.001f,false);
    }
}
