using TMPro;
using UnityEngine;

namespace PopAndProfit
{
    public sealed class CodeScanner : MonoBehaviour, IPlayerInteractable, IConveyorReceiver
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private GameEconomy economy;
        [SerializeField] private TMP_Text display;
        [SerializeField] private Transform inputDock;
        [SerializeField] private Transform outputDock;
        private Bottle container;
        public Vector3 InputPosition => inputDock.position;
        public Vector3 InputDirection => inputDock.right;
        public Bottle Container => container;
        public string Feedback { get; private set; } = "SCANNER READY\nConnect conveyors to the left input";
        public string Prompt => container != null ? "Collect scanned empty container" : "Waiting for conveyor delivery";
        public void Interact()
        {
            if (container == null) { return; }
            if (!inventory.TryPickUp(container)) { SetFeedback("OUTPUT FULL / Clear your hands"); return; }
            container = null;
            SetFeedback("SCANNER READY\nConnect conveyors to the left input");
        }
        public bool TryReceive(Bottle bottle)
        {
            if (container != null || bottle == null || !bottle.IsOpened) { return false; }
            container = bottle;
            container.Dock(outputDock);
            RedemptionResult result = economy.Redeem(container.RevealedCode);
            SetFeedback(result.Status == RedemptionStatus.Winning ? "WIN! +" + Money.Format(result.Reward) + "\nE: collect empty" :
                result.Status == RedemptionStatus.Losing ? "VALID CODE / NO PRIZE\nE: collect empty" :
                result.Status == RedemptionStatus.Duplicate ? "ALREADY SUBMITTED / NO PAYOUT\nE: collect empty" : "INVALID CODE / E: collect");
            return true;
        }
        private void OnEnable() { ConveyorConnections.Register(this); }
        private void OnDisable() { ConveyorConnections.Unregister(this); }
        private void Start() { SetFeedback(Feedback); }
        private void SetFeedback(string value)
        {
            Feedback = value;
            if (display != null) { display.text = value; }
        }
    }
}
