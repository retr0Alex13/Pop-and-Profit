using UnityEngine;

namespace PopAndProfit
{
    [CreateAssetMenu(menuName = "Pop & Profit/Equipment")]
    public sealed class EquipmentDefinition : ScriptableObject
    {
        [SerializeField] private EquipmentKind kind;
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField, Min(1)] private int price = 50;
        [SerializeField] private GameObject prefab;
        [SerializeField] private Vector3 placementSize = new Vector3(1f, 1.1f, 1f);
        [SerializeField] private Vector3 placementCenter = new Vector3(0f, .55f, 0f);
        public string DefinitionId => "equipment." + kind;
        public EquipmentKind Kind => kind;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public string Description => description;
        public int Price => Mathf.Max(1, price);
        public GameObject Prefab => prefab;
        public Vector3 PlacementSize => Vector3.Max(placementSize, Vector3.one * .05f);
        public Vector3 PlacementCenter => placementCenter;
    }
}
