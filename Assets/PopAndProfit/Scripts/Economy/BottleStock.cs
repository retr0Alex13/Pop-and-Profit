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
            for (int i = 0; i < slots.Length; i++)
            {
                Spawn(i);
            }
        }
        private void Spawn(int index, ContainerType type = ContainerType.Bottle)
        {
            Bottle bottle = Instantiate(type == ContainerType.TinCan ? tinCanPrefab : bottlePrefab, slots[index].position, slots[index].rotation);
            bottle.Initialize(inventory, Ledger);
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


