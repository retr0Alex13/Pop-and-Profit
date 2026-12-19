using UnityEngine;

namespace PopAndProfit
{
    public sealed class EquipmentSceneContext : MonoBehaviour
    {
        [SerializeField] private EquipmentPlacement placement;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private GameEconomy economy;
        [SerializeField] private MachineManagementPanel managementPanel;
        [SerializeField] private EquipmentInstance[] existingEquipment;

        private void OnEnable() { placement.OnPlaced += Configure; }
        private void OnDisable() { placement.OnPlaced -= Configure; }

        private void Start()
        {
            foreach (EquipmentInstance equipment in existingEquipment) { Configure(equipment); }
        }
        public void Configure(EquipmentInstance equipment)
        {
            if (equipment == null) { return; }
            equipment.Configure(equipment.Definition, placement);
            equipment.GetComponent<ContainerOpeningMachine>()?.Configure(inventory, economy);
            equipment.GetComponent<CodeScanner>()?.Configure(inventory, economy);
            equipment.GetComponent<BottleHopper>()?.Configure(inventory, economy);
            equipment.GetComponent<AutoSupplier>()?.Configure(economy);
            equipment.GetComponent<ConveyorSegment>()?.BindUpgrades(economy);
            equipment.GetComponent<BottleRecycler>()?.Configure(inventory, economy);
            var interaction = equipment.GetComponent<MachineManagementInteractable>();
            if (interaction == null) { interaction = equipment.gameObject.AddComponent<MachineManagementInteractable>(); }
            interaction.Configure(managementPanel, equipment);
        }
    }
}
