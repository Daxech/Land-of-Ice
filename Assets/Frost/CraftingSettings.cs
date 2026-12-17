using UnityEngine;
using Tool = GroundSupplies.Tool;

public sealed class CraftingSettings : ScriptableObject
{
    [System.Serializable]
    public struct Cost
    {
        [SerializeField, Min(0), InspectorName("Ветки")] int twigs;
        [SerializeField, Min(0), InspectorName("Камни")] int stones;

        public int Twigs => Mathf.Max(0,twigs);
        public int Stones => Mathf.Max(0,stones);

        public Cost(int twigs,int stones)
        {
            this.twigs=twigs;
            this.stones=stones;
        }
    }

    [Header("Инструменты")]
    [SerializeField, InspectorName("Топор")] Cost axe=new(2,1);
    [SerializeField, InspectorName("Кирка")] Cost pick=new(2,2);
    [SerializeField, InspectorName("Мотыга")] Cost hoe=new(2,1);

    [Header("Строительство")]
    [SerializeField, InspectorName("Костёр")] Cost campfire=new(3,0);
    [SerializeField, InspectorName("Деревянный пол")] Cost floor=new(2,0);
    [SerializeField, InspectorName("Стена")] Cost wall=new(3,0);
    [SerializeField, InspectorName("Грядка")] Cost bed=new(0,0);

    internal Cost ForTool(Tool tool) => tool switch
    {
        Tool.Axe => axe,
        Tool.Pick => pick,
        Tool.Hoe => hoe,
        _ => throw new System.ArgumentOutOfRangeException(nameof(tool))
    };

    // Building IDs are also used in saved games.
    internal Cost ForBuilding(int recipe) => recipe switch
    {
        0 => campfire,
        1 => floor,
        2 => wall,
        3 => bed,
        _ => throw new System.ArgumentOutOfRangeException(nameof(recipe))
    };
}
