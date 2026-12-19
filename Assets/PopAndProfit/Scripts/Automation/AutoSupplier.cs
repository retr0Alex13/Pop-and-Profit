using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace PopAndProfit
{
    public sealed class AutoSupplier : MonoBehaviour, IMachineStatus
    {
        [SerializeField] private Transform outputDock;
        [SerializeField, Min(1)] private int capacity = 24;
        [SerializeField, Min(1)] private int batch = 6;
        [SerializeField, Min(.1f)] private float interval = 10f;
        [SerializeField, Range(0f, 1f)] private float reorderThreshold = .25f;

        private sealed class Budget { public decimal reserve = 100m; }
        private static readonly ConditionalWeakTable<GameEconomy, Budget> budgets = new();
        private readonly List<Bottle> stock = new();
        private GameEconomy economy;
        private Budget budget;
        private float orderRemaining;
        private float feedRemaining;

        public bool PurchasingEnabled { get; private set; }
        public ContainerType Product { get; private set; } = ContainerType.Bottle;
        public decimal Reserve => budget?.reserve ?? 100m;
        public int Count => stock.Count;
        public int Capacity => capacity;
        public MachineUpgrades Upgrades => null;
        public string Reason { get; private set; } = "Закупівлі вимкнено";
        public MachineStatus Status { get; private set; } = MachineStatus.Idle;
        public Vector3 OutputPosition => outputDock.position;
        public Vector3 OutputDirection => outputDock.right;

        public void Configure(GameEconomy gameEconomy)
        {
            economy = gameEconomy;
            if (economy != null) budget = budgets.GetValue(economy, _ => new Budget());
            MachineUpgrades.Bind(this, economy, EquipmentKind.AutoSupplier, ApplyUpgrades);
        }

        private void ApplyUpgrades(GlobalUpgrades campaign)
        {
            float orderInterval = campaign.Value(UpgradeId.SupplierSpeed);
            if (orderRemaining > 0f && interval != orderInterval)
                orderRemaining *= orderInterval / interval;
            interval = orderInterval;
            capacity = Mathf.RoundToInt(campaign.Value(UpgradeId.SupplierCapacity));
            batch = Mathf.RoundToInt(campaign.Value(UpgradeId.SupplierBatch));
        }

        public int BatchSize => batch;
        public float OrderInterval => interval;

        private void OnEnable() => ConveyorConnections.RegisterSupplier(this);
        private void OnDisable() => ConveyorConnections.UnregisterSupplier(this);

        public void AdjustReserve(int delta)
        {
            if (budget != null) budget.reserve = System.Math.Max(0m, Reserve + delta);
        }

        public void Toggle() => PurchasingEnabled = !PurchasingEnabled;

        public void NextProduct()
        {
            if (economy == null) return;
            var type = Product;
            for (int i = 0; i < 3; i++)
            {
                type = type == ContainerType.Bottle ? ContainerType.TinCan :
                    type == ContainerType.TinCan ? ContainerType.Glass : ContainerType.Bottle;
                if (!economy.IsUnlocked(type)) continue;
                if (Product != type) PurchasingEnabled = false;
                Product = type;
                break;
            }
        }

        private void Pause(string reason)
        {
            Reason = reason;
            Status = MachineStatus.OutputBlocked;
        }

        private void Update()
        {
            if (Time.timeScale == 0f)
            {
                return;
            }

            if (economy == null || !PurchasingEnabled)
            {
                Reason = "Закупівлі вимкнено";
                Status = MachineStatus.Idle;
                return;
            }
            orderRemaining = Mathf.Max(0f, orderRemaining - Time.deltaTime);
            feedRemaining = Mathf.Max(0f, feedRemaining - Time.deltaTime);
            var hopper = ConveyorConnections.Destination(OutputPosition, OutputDirection, true) as BottleHopper;
            if (hopper == null) { Pause("Звільніть конвеєр або під’єднайте бункер"); return; }
            if (hopper.Count >= hopper.Capacity) { Pause("Бункер заповнено"); return; }
            var issue = hopper.MissingModule(Count > 0 ? stock[0].ContainerType : Product);
            if (issue != null) { Pause(issue); return; }

            // Spending is only initiated by this update, never by a wallet callback.
            if (orderRemaining <= 0f && Count <= capacity * reorderThreshold && Count < capacity)
            {
                int size = Mathf.Min(batch, capacity - Count);
                if (hopper.MissingModule(Product) == null && economy.Stock.HasPrefab(Product) &&
                    economy.TryBuyStock(Product, size, Reserve))
                {
                    orderRemaining = interval;
                    for (int i = 0; i < size; i++)
                    {
                        Bottle bottle = economy.Stock.CreateContainer(Product);
                        var slot = new GameObject("Оплачені запаси").transform;
                        slot.SetParent(transform, false);

                        bottle.Dock(slot);
                        stock.Add(bottle);
                    }
                    Arrange();
                }
                else if (Count == 0) { Pause("Перевірте контракт і резерв"); return; }
            }

            if (Count == 0) { Reason = "Очікування замовлення"; Status = MachineStatus.Idle; return; }
            Reason = "Наповнення бункера";
            Status = MachineStatus.Working;
            if (feedRemaining > 0f) return;
            var receiver = ConveyorConnections.FindReceiver(OutputPosition, OutputDirection);
            var oldSlot = stock[0].transform.parent;
            if (receiver == null || !receiver.TryReceive(stock[0])) { Pause("Звільніть вихід"); return; }
            Destroy(oldSlot.gameObject);
            stock.RemoveAt(0);
            Arrange();
            feedRemaining = .5f;
        }

        internal void CaptureState(MachineSnapshot state)
        {
            state.stock = stock.FindAll(bottle => bottle != null).ConvertAll(DockedStock.Capture).ToArray();
            state.elapsed = orderRemaining;
            state.transferElapsed = feedRemaining;
            state.purchasing = PurchasingEnabled;
            state.product = Product;
            state.reserve = SaveMoney.Write(Reserve);
        }

        internal void RestoreState(MachineSnapshot state, Dictionary<string, Bottle> world)
        {
            orderRemaining = state.elapsed;
            feedRemaining = state.transferElapsed;
            PurchasingEnabled = state.purchasing;
            Product = state.product;
            budget.reserve = SaveMoney.Read(state.reserve);
            foreach (DockedStock entry in state.stock)
            {
                Bottle bottle = world[entry.code];
                entry.Dock(bottle, transform, "Оплачені запаси");
                stock.Add(bottle);
            }
        }

        private void Arrange()
        {
            int columns = Mathf.Max(6, Mathf.CeilToInt(Mathf.Sqrt(Count * 1.5f)));
            int rows = Mathf.Max(4, Mathf.CeilToInt((float)Count / columns));
            float scale = Mathf.Min(6f / columns, 4f / rows);
            for (int i = 0; i < Count; i++)
            {
                Transform slot = stock[i].transform.parent;
                slot.localScale = Vector3.one * (.65f * scale);
                float x = ((columns - 1) * .5f - i % columns) * .22f * scale;
                float z = (i / columns - (rows - 1) * .5f) * .24f * scale;
                slot.localPosition = new Vector3(x, 1.72f, z);
            }
        }
    }
}
