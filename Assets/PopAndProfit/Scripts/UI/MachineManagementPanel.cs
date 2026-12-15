using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PopAndProfit
{
    public sealed class MachineManagementPanel : MonoBehaviour
    {
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private GameEconomy economy;
        [SerializeField] private EquipmentPlacement placement;
        [SerializeField] private RectTransform canvas;
        private EquipmentInstance selected;
        private GameObject panel;
        private TMP_Text information;
        private TMP_Text feedback;
        private Button speedButton;
        private Button capacityButton;
        private Button actionButton;
        private float nextRefresh;
        public bool IsOpen => panel != null && panel.activeSelf;

        private void Start()
        {
            panel = PrototypePanelLayout.Panel(canvas, "Machine management", new Vector2(820, 560)).gameObject;
            information = PrototypePanelLayout.Text(panel.transform, string.Empty, new Vector2(0, 120), new Vector2(750, 260), 23);
            actionButton = PrototypePanelLayout.Button(panel.transform, "Load / collect", new Vector2(0, -55), new Vector2(740, 45), Interact);
            speedButton = PrototypePanelLayout.Button(panel.transform, "Upgrade speed", new Vector2(-190, -115), new Vector2(360, 45), UpgradeSpeed);
            capacityButton = PrototypePanelLayout.Button(panel.transform, "Upgrade capacity", new Vector2(190, -115), new Vector2(360, 45), UpgradeCapacity);
            PrototypePanelLayout.Button(panel.transform, "Move", new Vector2(-190, -180), new Vector2(360, 45), Move);
            PrototypePanelLayout.Button(panel.transform, "Close", new Vector2(190, -180), new Vector2(360, 45), Close);
            feedback = PrototypePanelLayout.Text(panel.transform, string.Empty, new Vector2(0, -240), new Vector2(750, 40), 17);
            panel.SetActive(false);
        }

        public void Open(EquipmentInstance equipment)
        {
            if (equipment == null || placement.IsPlacing) { return; }
            selected = equipment;
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            movement.SetBlocked(true);
            feedback.text = "Align output arrows with the next machine's input. R rotates during placement.";
            Refresh();
        }

        public void Close()
        {
            panel.SetActive(false);
            selected = null;
            movement.SetBlocked(false);
        }

        private void Move()
        {
            EquipmentInstance equipment = selected;
            Close();
            placement.BeginMove(equipment);
        }

        private void Interact()
        {
            if (selected == null) { return; }
            foreach (MonoBehaviour component in selected.GetComponents<MonoBehaviour>())
            {
                if (component is IPlayerInteractable interactable && !(component is MachineManagementInteractable))
                {
                    interactable.Interact();
                    feedback.text = interactable.Prompt;
                    break;
                }
            }
            Refresh();
        }

        private void UpgradeSpeed()
        {
            var upgrades = selected.GetComponent<MachineUpgrades>();
            feedback.text = upgrades != null && upgrades.TryUpgradeSpeed(economy) ? "Speed upgraded." : "Maximum level or insufficient money.";
            Refresh();
        }

        private void UpgradeCapacity()
        {
            var upgrades = selected.GetComponent<MachineUpgrades>();
            feedback.text = upgrades != null && upgrades.TryUpgradeCapacity(economy) ? "Capacity upgraded." : "Maximum level or insufficient money.";
            Refresh();
        }

        private void Update()
        {
            if (!IsOpen) { return; }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { Close(); return; }
            if (selected == null) { Close(); return; }
            if (Time.unscaledTime < nextRefresh) { return; }
            nextRefresh = Time.unscaledTime + .25f;
            Refresh();
        }

        private void Refresh()
        {
            if (selected == null) { return; }
            IMachineStatus machine = selected.GetComponent<IMachineStatus>();
            MachineUpgrades upgrades = selected.GetComponent<MachineUpgrades>();
            information.text = selected.Definition.DisplayName + "\n\n" +
                (machine == null ? "Directional conveyor\nItems wait safely when the output is blocked." : $"Status: {StatusLabel(machine.Status)}\nStored: {machine.Count} / {machine.Capacity}") +
                (upgrades == null ? string.Empty : $"\nProcessing interval: {upgrades.Duration:0.##}s\nSpeed level: {upgrades.SpeedLevel}" + (upgrades.SupportsCapacityUpgrades ? $"   /   Capacity level: {upgrades.CapacityLevel}" : "   /   Single bottle station")) +
                "\n" + ConnectionLabel() + "\nBalance: " + Money.Format(economy.Wallet.Balance);
            speedButton.gameObject.SetActive(upgrades != null);
            capacityButton.gameObject.SetActive(upgrades != null && upgrades.SupportsCapacityUpgrades);
            if (upgrades != null)
            {
                speedButton.GetComponentInChildren<TMP_Text>().text = upgrades.CanUpgradeSpeed ? "Speed  /  " + Money.Format(upgrades.SpeedUpgradePrice) : "Speed / MAX";
                capacityButton.GetComponentInChildren<TMP_Text>().text = upgrades.CanUpgradeCapacity ? "Capacity  /  " + Money.Format(upgrades.CapacityUpgradePrice) : "Capacity / MAX";
                speedButton.interactable = upgrades.CanUpgradeSpeed && economy.Wallet.Balance >= upgrades.SpeedUpgradePrice;
                capacityButton.interactable = upgrades.CanUpgradeCapacity && economy.Wallet.Balance >= upgrades.CapacityUpgradePrice;
            }
            bool canInteract = false;
            foreach (MonoBehaviour component in selected.GetComponents<MonoBehaviour>())
            {
                if (component is IPlayerInteractable interactable && !(component is MachineManagementInteractable))
                {
                    actionButton.GetComponentInChildren<TMP_Text>().text = interactable.Prompt;
                    canInteract = true;
                    break;
                }
            }
            actionButton.gameObject.SetActive(canInteract);
        }

        private string ConnectionLabel()
        {
            Vector3 position;
            Vector3 direction;
            var opener = selected.GetComponent<ContainerOpeningMachine>();
            var scanner = selected.GetComponent<CodeScanner>();
            var hopper = selected.GetComponent<BottleHopper>();
            var conveyor = selected.GetComponent<ConveyorSegment>();
            if (opener != null) { position = opener.OutputPosition; direction = opener.OutputDirection; }
            else if (scanner != null) { position = scanner.OutputPosition; direction = scanner.OutputDirection; }
            else if (hopper != null) { position = hopper.OutputPosition; direction = hopper.OutputDirection; }
            else if (conveyor != null) { position = conveyor.OutputPosition; direction = conveyor.OutputDirection; }
            else { return "Accepts empty plastic bottles and aluminum cans."; }
            return (hopper != null ? "Sealed bottles and cans. " : string.Empty) + "Output: " +
                (ConveyorConnections.FindReceiver(position, direction, selected.GetComponent<IConveyorReceiver>()) == null ? "Not connected" : "Connected");
        }

        private static string StatusLabel(MachineStatus status)
        {
            switch (status)
            {
                case MachineStatus.WaitingForInput: return "Waiting for input";
                case MachineStatus.OutputBlocked: return "Output blocked";
                case MachineStatus.StorageFull: return "Storage full";
                default: return status.ToString();
            }
        }
    }
}
