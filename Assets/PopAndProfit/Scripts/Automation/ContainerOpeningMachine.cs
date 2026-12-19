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
        private bool aluminum = true;
        private bool glass;

        public bool Supports(ContainerType type) => type == ContainerType.Bottle ||
            (type == ContainerType.TinCan && aluminum) || (type == ContainerType.Glass && glass);
        public static string ModuleHint(ContainerType type) =>
            type == ContainerType.TinCan ? "Відкрийте модуль банок у розділі «Покращення»" : "Відкрийте модуль скла в розділі «Покращення»";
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
        public float Duration => (Upgrades != null ? Upgrades.Duration : openingDuration) /
            (container != null && container.ContainerType == ContainerType.TinCan && economy != null && economy.Rules.V3 ? 1.5f : 1f);
        public MachineUpgrades Upgrades => upgrades != null ? upgrades : upgrades = GetComponent<MachineUpgrades>();
        public MachineStatus Status => IsOutputReady ? MachineStatus.OutputBlocked : container != null ? MachineStatus.Working : MachineStatus.WaitingForInput;
        public string Feedback { get; private set; } = "ВІДКРИВАЧ ГОТОВИЙ / Завантажте закриту тару";
        public string Prompt => IsOutputReady ? "Забрати відкриту пляшку" : container != null ? "Відкривання / Вхід зайнятий" :
            inventory != null && inventory.ActiveBottle != null && !inventory.ActiveBottle.IsOpened && !Supports(inventory.ActiveBottle.ContainerType)
                ? ModuleHint(inventory.ActiveBottle.ContainerType) : "Завантажити закриту тару";

        public void Configure(PlayerInventory playerInventory, GameEconomy gameEconomy)
        {
            inventory = playerInventory;
            economy = gameEconomy;
            upgrades = MachineUpgrades.Bind(this, economy, EquipmentKind.Opener, ApplyUpgrades);
        }

        private void ApplyUpgrades(GlobalUpgrades campaign)
        {
            Upgrades.ApplyProcessing(UpgradeId.OpenerSpeed, ref elapsed);
            aluminum = campaign.Supports(ContainerType.TinCan);
            glass = campaign.Supports(ContainerType.Glass);
        }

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
            if (CanReceive(held) && inventory.OpeningProgress <= 0f)
            {
                TryReceive(inventory.RemoveActive());
                return;
            }
            if (IsOutputReady) { TryCollectOutput(); }
        }
        public bool CanReceive(Bottle bottle) => isActiveAndEnabled && bottle != null && !bottle.IsOpened && Supports(bottle.ContainerType) && container == null;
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
            SetFeedback("ВІДКРИВАННЯ…");
            return true;
        }
        internal void CaptureState(MachineSnapshot state)
        {
            if (container != null) state.stock = new[] { DockedStock.Capture(container) };
            state.elapsed = elapsed;
            state.transferElapsed = transferElapsed;
            state.outputReady = isOutputReady;
            state.feedback = Feedback;
        }

        internal void RestoreState(MachineSnapshot state, System.Collections.Generic.Dictionary<string, Bottle> world)
        {
            if (state.stock.Length != 0)
            {
                container = world[state.stock[0].code];
                container.Dock(openingDock);
            }
            elapsed = state.elapsed;
            transferElapsed = state.transferElapsed;
            isOutputReady = state.outputReady;
            SetFeedback(state.feedback);
        }

        private void OnEnable() { ConveyorConnections.Register(this); }
        private void OnDisable() { ConveyorConnections.Unregister(this); }
        private void Update()
        {
            if (Time.timeScale == 0f)
            {
                return;
            }

            if (container == null) { return; }
            if (!container.IsOpened)
            {
                container.transform.position = Vector3.MoveTowards(container.transform.position, openingDock.position, Time.deltaTime * 1.8f);
                if (container.transform.position != openingDock.position) { return; }
                elapsed += Time.deltaTime;
                container.GetComponent<ContainerOpeningVisuals>()?.SetProgress(Mathf.Clamp01(elapsed / Duration), Duration, true);
                if (elapsed < Duration) { return; }
                if (!container.OpenInMachine()) { SetFeedback("ПОМИЛКА ВІДКРИВАННЯ / Перевірте реєстр кодів"); return; }
                if (economy != null) { economy.RecordMachineOpening(); }
            }
            var next = ConveyorConnections.ReadyReceiver(OutputPosition, OutputDirection, this, container);
            if (next == null)
            {
                if (!isOutputReady) SetFeedback("ГОТОВО / Під’єднайте конвеєр або заберіть тару");
                isOutputReady = true;
                return;
            }
            if (isOutputReady || transferElapsed == 0f)
            {
                isOutputReady = false;
                SetFeedback("ПЕРЕМІЩЕННЯ НА ВИХІД…");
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
            SetFeedback("ВІДКРИВАЧ ГОТОВИЙ / Завантажте закриту тару");
        }
        private void Start()
        {
            if (display != null) display.font = SodaHudGraphic.Face();
            SetFeedback(Feedback);
        }
        private void SetFeedback(string value)
        {
            Feedback = value;
            if (display != null) { display.text = value; }
        }
    }
}
