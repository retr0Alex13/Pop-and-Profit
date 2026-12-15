using UnityEngine;

namespace PopAndProfit
{
    public sealed class MachineManagementInteractable : MonoBehaviour, IPlayerInteractable
    {
        private MachineManagementPanel panel;
        private EquipmentInstance equipment;
        private MonoBehaviour directAction;
        public IPlayerInteractable DirectAction => directAction != null && directAction.isActiveAndEnabled ? (IPlayerInteractable)directAction : null;
        public string Prompt => DirectAction?.Prompt ?? string.Empty;
        public void Configure(MachineManagementPanel managementPanel, EquipmentInstance instance)
        {
            panel = managementPanel;
            equipment = instance;
            directAction = null;
            foreach (MonoBehaviour component in equipment.GetComponents<MonoBehaviour>())
            {
                if (component is IPlayerInteractable && !(component is MachineManagementInteractable))
                {
                    directAction = component;
                    break;
                }
            }
        }
        public void Interact()
        {
            DirectAction?.Interact();
        }
        public void OpenSettings()
        {
            if (panel != null)
            {
                panel.Open(equipment);
            }
        }
    }
}
