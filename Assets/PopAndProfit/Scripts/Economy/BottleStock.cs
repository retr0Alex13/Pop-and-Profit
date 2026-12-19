using UnityEngine;

namespace PopAndProfit
{
    public sealed class BottleStock : MonoBehaviour
    {
        [SerializeField] private GameRules rules;
        [SerializeField] private Bottle bottlePrefab;
        [SerializeField] private Bottle tinCanPrefab;
        [SerializeField] private Transform[] slots;
        [SerializeField] private PlayerInventory inventory;
        private Bottle[] bottles;
        private readonly int[] packed = new int[3];
        public int StoredCount { get; private set; }
        internal Material CrateMaterial => rules.SupplyCrateMaterial;

        internal void AdjustPacked(ContainerType type, int difference)
        {
            packed[(int)type] += difference;
            StoredCount += difference;
        }

        public int SupplyCount(ContainerType type)
        {
            int count = packed[(int)type];
            foreach (Bottle item in bottles)
                if (item != null && item.ContainerType == type) count++;
            return count;
        }
        public bool BoughtCrate { get; private set; }
        public bool LoadedCrate { get; internal set; }
        private bool starterDelivered;
        public CodeLedger Ledger
        {
            get; private set;
        }
        private void Awake()
        {
            Ledger = new CodeLedger(rules);
            bottles = new Bottle[slots.Length];
        }
        private void Start()
        {
            if (rules.V3)
            {
                if (rules.MillionDollarCampaign && !SessionSave.HasActiveGame) return;
                if (!starterDelivered && slots.Length > 0)
                {
                    starterDelivered = true;
                    Deliver(0, ContainerType.Bottle, 12, true);
                }
                return;
            }
            for (int i = 0; i < slots.Length; i++)
            {
                Spawn(i);
            }
        }
        public bool HasPrefab(ContainerType type) => (type == ContainerType.TinCan ? tinCanPrefab : bottlePrefab) != null;

        public Bottle CreateContainer(ContainerType type, bool starter = false)
        {
            Bottle bottle = Instantiate(type == ContainerType.TinCan ? tinCanPrefab : bottlePrefab, transform.position, Quaternion.identity);
            bottle.Initialize(inventory, Ledger, type, starter);
            return bottle;
        }

        public bool TryBuyCrate(GameEconomy economy, ContainerType type, out string feedback)
        {
            feedback = "Спочатку укладіть контракт.";
            if (!rules.V3 || !economy.IsUnlocked(type) || !HasPrefab(type)) return false;
            int count = rules.CrateSize(type);
            for (int i = 0; i < slots.Length; i++)
            {
                if (bottles[i] != null || Physics.CheckBox(slots[i].position + Vector3.up * .22f,
                    SupplyCrate.HalfSize, slots[i].rotation, ~0, QueryTriggerInteraction.Ignore)) continue;
                feedback = "Бракує коштів на that crate.";
                if (!economy.TryBuyStock(type, count)) return false;
                Deliver(i, type, count, false);
                BoughtCrate = true;
                feedback = $"На склад доставлено {count} шт.";
                return true;
            }
            feedback = "Звільніть місце на складі.";
            return false;
        }

        private void Deliver(int slot, ContainerType type, int count, bool starter)
        {
            var crate = new GameObject("Supply crate").AddComponent<SupplyCrate>();
            crate.transform.SetPositionAndRotation(slots[slot].position, slots[slot].rotation);
            crate.Fill(this, inventory, type, count, starter);
            AdjustPacked(type, count);
            Physics.SyncTransforms();
        }

        private void Spawn(int index, ContainerType type = ContainerType.Bottle)
        {
            Bottle bottle = CreateContainer(type);
            bottle.transform.SetPositionAndRotation(slots[index].position, slots[index].rotation);
            bottles[index] = bottle;
            bottle.OnPickedUp += ReleaseSlot;
        }
        public int StockCount
        {
            get
            {
                int count = 0;
                foreach (Bottle bottle in bottles)
                {
                    if (bottle != null)
                    {
                        count++;
                    }
                }
                return count;
            }
        }
        public int MaximumStock => slots.Length;
        public int FindAvailableSlot()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (bottles[i] == null && !Physics.CheckBox(slots[i].position + Vector3.up * .34f, new Vector3(.17f, .31f, .17f), slots[i].rotation, ~0, QueryTriggerInteraction.Ignore))
                {
                    return i;
                }
            }
            return -1;
        }
        public void Restock(int slot, ContainerType type = ContainerType.Bottle)
        {
            if (slot >= 0 && slot < bottles.Length && bottles[slot] == null)
            {
                Spawn(slot, type);
            }
        }
        internal string[] CaptureSlots() => System.Array.ConvertAll(bottles, bottle => bottle == null ? null : bottle.SaveCode);

        internal void RestoreStock(SessionSnapshot state, System.Collections.Generic.Dictionary<string, Bottle> world)
        {
            starterDelivered = true;
            BoughtCrate = state.boughtCrate;
            LoadedCrate = state.loadedCrate;
            for (int i = 0; i < state.deliverySlots.Length; i++)
            {
                if (string.IsNullOrEmpty(state.deliverySlots[i])) continue;
                Bottle bottle = world[state.deliverySlots[i]];
                bottles[i] = bottle;
                bottle.OnPickedUp += ReleaseSlot;
            }
        }

        internal Bottle CreateSavedBottle(BottleSnapshot snapshot, bool hasAttachedCap)
        {
            Bottle prefab = snapshot.type == ContainerType.TinCan ? tinCanPrefab : bottlePrefab;
            Bottle bottle = Instantiate(prefab, snapshot.pose.position, snapshot.pose.rotation);
            bottle.RestoreState(snapshot, inventory, Ledger, hasAttachedCap);
            return bottle;
        }

        internal BottleCap CreateSavedLooseCap(CapSnapshot snapshot)
        {
            Bottle prefab = snapshot.type == ContainerType.TinCan ? tinCanPrefab : bottlePrefab;
            BottleCap cap = Instantiate(prefab.Cap, snapshot.pose.position, snapshot.pose.rotation);
            if (snapshot.type == ContainerType.Glass) cap.ApplyGlassFinish();
            return cap;
        }

        private void ReleaseSlot(Bottle bottle)
        {
            for (int i = 0; i < bottles.Length; i++)
            {
                if (bottles[i] == bottle)
                {
                    bottles[i] = null;
                }
            }
            bottle.OnPickedUp -= ReleaseSlot;
        }
    }
}
