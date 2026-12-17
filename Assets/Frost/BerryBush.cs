using UnityEngine;

[DisallowMultipleComponent]
public sealed class BerryBush : MonoBehaviour
{
    [SerializeField] GameObject berries;
    [SerializeField, Min(1), Tooltip("Дикие кусты. Время после сбора в секундах.")]
    float regrowSeconds = 1200f;
    [SerializeField, Min(1), Tooltip("Грядки. Время до первого урожая и между сборами в секундах.")]
    float gardenRegrowSeconds = 600f;
    bool planted;
    float ripeAt;
    GroundSupplies supplies;

    internal bool Planted => planted;
    internal void RestoreTimer(int seconds,bool onBed)
    {
        planted=onBed;
        ripeAt=Time.time+seconds;
        berries.SetActive(seconds<=0);
    }

    public bool IsRipe => berries.activeSelf;
    public int SecondsLeft => Mathf.CeilToInt(Mathf.Max(0, ripeAt-Time.time));

    void OnEnable()
    {
        Register(FindAnyObjectByType<GroundSupplies>());
        Refresh();
    }

    internal void Register(GroundSupplies owner)
    {
        if(!owner || supplies==owner) return;
        supplies=owner;
        supplies.RegisterBush(this);
    }

    void OnDisable()
    {
        if(supplies) supplies.UnregisterBush(this);
        supplies=null;
    }

    public bool TryHarvest()
    {
        if(!isActiveAndEnabled || !IsRipe) return false;
        StartGrowing();
        return true;
    }

    internal void PlantInBed()
    {
        planted=true;
        StartGrowing();
    }

    void StartGrowing()
    {
        ripeAt=Time.time+(planted ? gardenRegrowSeconds : regrowSeconds);
        berries.SetActive(false);
    }

    void Update() => Refresh();

    void Refresh()
    {
        if(!IsRipe && Time.time>=ripeAt) berries.SetActive(true);
    }
}
