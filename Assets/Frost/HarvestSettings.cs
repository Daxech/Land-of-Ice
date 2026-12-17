using UnityEngine;

public sealed class HarvestSettings : ScriptableObject
{
    [Header("Деревья")]
    [SerializeField, Min(.1f), InspectorName("Время рубки (с)")]
    float treeSeconds=20f;
    [SerializeField, Min(1), InspectorName("Веток с дерева")]
    int twigsPerTree=3;

    [Header("Валуны")]
    [SerializeField, Min(.1f), InspectorName("Время добычи (с)")]
    float boulderSeconds=20f;
    [SerializeField, Min(1), InspectorName("Камней с валуна")]
    int stonesPerBoulder=2;

    internal float Seconds(bool tree) => Mathf.Max(.1f,tree ? treeSeconds : boulderSeconds);
    internal int Amount(bool tree) => Mathf.Max(1,tree ? twigsPerTree : stonesPerBoulder);
}
