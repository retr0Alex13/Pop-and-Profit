using System.Collections.Generic;
using UnityEngine;

namespace PopAndProfit
{
    public sealed class BottleRecycler : MonoBehaviour, IPlayerInteractable, IConveyorReceiver, IMachineStatus
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private GameEconomy economy;
        [SerializeField] private Transform inputDock;
        [SerializeField, Min(1)] private int bufferCapacity = 5;
        [SerializeField, Min(.05f)] private float processingDuration = 3f;
        [SerializeField] private MachineUpgrades upgrades;
        [SerializeField] private List<Bottle> bottles = new List<Bottle>();
        [SerializeField] private float elapsed;
        public int Count => bottles.Count;
        public int BufferCount => Count;
        public int Capacity => Upgrades != null ? Upgrades.Capacity : bufferCapacity;
        public float Duration => Upgrades != null ? Upgrades.Duration : processingDuration;
        public MachineUpgrades Upgrades => upgrades != null ? upgrades : upgrades = GetComponent<MachineUpgrades>();
        public Vector3 InputPosition => inputDock.position;
        public Vector3 InputDirection => inputDock.right;
        public MachineStatus Status => Count == 0 ? MachineStatus.WaitingForInput : Count >= Capacity ? MachineStatus.StorageFull : MachineStatus.Working;
        public string Prompt => "Завантажити порожню тару (" + Count + "/" + Capacity + ")";
        public string Feedback => Status.ToString();
        public void Configure(PlayerInventory playerInventory, GameEconomy gameEconomy)
        {
            inventory = playerInventory;
            economy = gameEconomy;
            upgrades = MachineUpgrades.Bind(this, economy, EquipmentKind.Recycler, ApplyUpgrades);
        }

        private void ApplyUpgrades(GlobalUpgrades campaign)
        {
            Upgrades.ApplyProcessing(UpgradeId.RecyclerSpeed, ref elapsed, UpgradeId.RecyclerCapacity);
        }
        public void Interact()
        {
            if (!isActiveAndEnabled || inventory == null || inventory.ActiveBottle == null || !inventory.ActiveBottle.IsOpened || Count >= Capacity) { return; }
            TryReceive(inventory.RemoveActive());
        }
        public bool CanReceive(Bottle bottle) => isActiveAndEnabled && bottle != null && bottle.IsOpened && Count < Capacity && !bottles.Contains(bottle);
        public bool TryReceive(Bottle bottle)
        {
            if (!CanReceive(bottle)) { return false; }
            bottle.Dock(inputDock);
            bottle.gameObject.SetActive(true);
            bottles.Add(bottle);
            return true;
        }
        internal void CaptureState(MachineSnapshot state)
        {
            state.stock = bottles.FindAll(bottle => bottle != null).ConvertAll(DockedStock.Capture).ToArray();
            state.elapsed = elapsed;
        }

        internal void RestoreState(MachineSnapshot state, Dictionary<string, Bottle> world)
        {
            elapsed = state.elapsed;
            foreach (DockedStock entry in state.stock)
            {
                Bottle bottle = world[entry.code];
                bottle.Dock(inputDock);
                bottles.Add(bottle);
            }
        }

        private void OnEnable() { ConveyorConnections.Register(this); }
        private void OnDisable() { ConveyorConnections.Unregister(this); }
        private void Update()
        {
            if (Time.timeScale == 0f)
            {
                return;
            }

            bottles.RemoveAll(bottle => bottle == null);
            if (Count == 0) { elapsed = 0f; return; }
            foreach (Bottle bottle in bottles)
            {
                if (!bottle.gameObject.activeSelf) { continue; }
                Vector3 throat = InputPosition + InputDirection * .83f;
                bottle.transform.position = Vector3.MoveTowards(bottle.transform.position, throat, Time.deltaTime * 1.8f);
                if (bottle.transform.position == throat) { bottle.gameObject.SetActive(false); }
            }
            if (bottles[0].gameObject.activeSelf) { return; }
            elapsed = Mathf.Min(Duration, elapsed + Time.deltaTime);
            if (elapsed < Duration || economy == null) { return; }
            if (!economy.TryRecycle(bottles[0])) { return; }
            bottles.RemoveAt(0);
            elapsed = 0f;
        }
    }
}
