using UnityEngine;

namespace PopAndProfit
{
    public sealed class EquipmentInstance : MonoBehaviour
    {
        [SerializeField] private EquipmentDefinition definition;
        [SerializeField] private EquipmentPlacement placement;
        public EquipmentDefinition Definition => definition;
        public EquipmentPlacement Placement => placement;
        private void Start()
        {
            if (placement == null) { FindFirstObjectByType<EquipmentSceneContext>()?.Configure(this); }
        }
        public void Configure(EquipmentDefinition equipmentDefinition, EquipmentPlacement equipmentPlacement)
        {
            definition = equipmentDefinition;
            placement = equipmentPlacement;
        }
        public bool BeginMove() => placement != null && placement.BeginMove(this);
    }
}
