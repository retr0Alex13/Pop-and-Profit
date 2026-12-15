using TMPro;
using UnityEngine;

namespace PopAndProfit
{
    public sealed class ContainerOpeningMachine : MonoBehaviour, IPlayerInteractable, IConveyorReceiver, IMachineStatus
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private GameEconomy economy;
        [SerializeField] private Transform openingDock;
        [SerializeField] private Transform outputDock;
        [SerializeField, Min(.15f)] private float openingDuration = 3f;
        [SerializeField, Min(.15f)] private float outputTransferDuration = .7f;
        [SerializeField] private TMP_Text display;
        [SerializeField] private Transform inputDock;
        [SerializeField] private MachineUpgrades upgrades;
        [SerializeField] private Bottle container;
        [SerializeField] private float elapsed;
        [SerializeField] private float transferElapsed;
        [SerializeField] private bool isOutputReady;
        public Bottle Container => container;
        public Vector3 InputPosition => (inputDock != null ? inputDock : openingDock).position;
        public Vector3 InputDirection => (inputDock != null ? inputDock : openingDock).right;
        public Vector3 OutputPosition => outputDock.position;
        public Vector3 OutputDirection => outputDock.right;
        public bool IsBusy => container != null && !IsOutputReady;
        public bool IsOutputReady => isOutputReady;
        public int Count => container != null ? 1 : 0;
        public int BufferCount => Count;
        public int Capacity => 1;
        public float Duration => Upgrades != null ? Upgrades.Duration : openingDuration;
        public MachineUpgrades Upgrades => upgrades != null ? upgrades : upgrades = GetComponent<MachineUpgrades>();
        public MachineStatus Status => IsOutputReady ? MachineStatus.OutputBlocked : container != null ? MachineStatus.Working : MachineStatus.WaitingForInput;
        public string Feedback { get; private set; } = "OPENER READY / Load sealed containers";
        public string Prompt => IsOutputReady ? "Collect opened bottle" : container != null ? "Opening bottle / Input occupied" : "Load held sealed container";

        public void Configure(PlayerInventory playerInventory, GameEconomy gameEconomy) { inventory = playerInventory; economy = gameEconomy; }

        public bool TryCollectOutput()
        {
            if (!IsOutputReady || inventory == null || !inventory.TryPickUp(container)) { return false; }
            ClearOutput();
            return true;
        }
        public void Interact()
        {
            if (inventory == null) { return; }
            Bottle held = inventory.ActiveBottle;
            if (held != null && !held.IsOpened && inventory.OpeningProgress <= 0f && Count < Capacity)
            {
                TryReceive(inventory.RemoveActive());
                return;
            }
            if (IsOutputReady) { TryCollectOutput(); }
        }
        public bool CanReceive(Bottle bottle) => isActiveAndEnabled && bottle != null && !bottle.IsOpened && container == null;
        public bool TryReceive(Bottle bottle)
        {
            if (!CanReceive(bottle)) { return false; }
            container = bottle;
            bool incoming = bottle.IsDocked;
            bottle.Dock(openingDock);
            if (incoming) { bottle.transform.position = InputPosition; }
            bottle.gameObject.SetActive(true);
            isOutputReady = false;
            elapsed = 0f;
            transferElapsed = 0f;
            SetFeedback("OPENING...");
            return true;
        }
        private void OnEnable() { ConveyorConnections.Register(this); }
        private void OnDisable() { ConveyorConnections.Unregister(this); }
        private void Update()
        {
            if (container == null) { return; }
            if (!container.IsOpened)
            {
                container.transform.position = Vector3.MoveTowards(container.transform.position, openingDock.position, Time.deltaTime * 1.8f);
                if (container.transform.position != openingDock.position) { return; }
                elapsed += Time.deltaTime;
                container.GetComponent<ContainerOpeningVisuals>()?.SetProgress(Mathf.Clamp01(elapsed / Duration), Duration, true);
                if (elapsed < Duration) { return; }
                if (!container.OpenInMachine()) { SetFeedback("OPENING FAILED / Check code ledger"); return; }
                if (economy != null) { economy.RecordMachineOpening(); }
            }
            var next = ConveyorConnections.ReadyReceiver(OutputPosition, OutputDirection, this, container);
            if (next == null)
            {
                if (!isOutputReady) SetFeedback("OUTPUT READY / Connect belt or collect");
                isOutputReady = true;
                return;
            }
            if (isOutputReady || transferElapsed == 0f)
            {
                isOutputReady = false;
                SetFeedback("MOVING TO OUTPUT...");
            }
            transferElapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(transferElapsed / Mathf.Max(.05f, outputTransferDuration));
            container.transform.position = Vector3.Lerp(openingDock.position, outputDock.position, progress);
            if (progress < 1f) { return; }
            if (next.TryReceive(container)) ClearOutput();
        }
        private void ClearOutput()
        {
            container = null;
            isOutputReady = false;
            SetFeedback("OPENER READY / Load sealed containers");
        }
        private void Start() { SetFeedback(Feedback); }
        private void SetFeedback(string value)
        {
            Feedback = value;
            if (display != null) { display.text = value; }
        }
    }
}
