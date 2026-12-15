using System.Collections.Generic;
using UnityEngine;

namespace PopAndProfit
{
    public sealed class BottleHopper : MonoBehaviour, IPlayerInteractable, IConveyorReceiver, IMachineStatus
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private GameEconomy economy;
        [SerializeField] private Transform inputDock;
        [SerializeField] private Transform outputDock;
        [SerializeField, Min(1)] private int storageCapacity = 20;
        [SerializeField, Min(.05f)] private float outputInterval = 2f;
        [SerializeField] private MachineUpgrades upgrades;
        [SerializeField] private List<Bottle> bottles = new List<Bottle>();
        [SerializeField] private float elapsed;
        public int Count => bottles.Count;
        public int BufferCount => Count;
        public int Capacity => Upgrades != null ? Upgrades.Capacity : storageCapacity;
        public float Duration => Upgrades != null ? Upgrades.Duration : outputInterval;
        public MachineUpgrades Upgrades => upgrades != null ? upgrades : upgrades = GetComponent<MachineUpgrades>();
        public Vector3 InputPosition => (inputDock != null ? inputDock : transform).position;
        public Vector3 InputDirection => (inputDock != null ? inputDock : transform).right;
        public Vector3 OutputPosition => outputDock.position;
        public Vector3 OutputDirection => outputDock.right;
        private bool blocked;
        public MachineStatus Status => Count == 0 ? MachineStatus.WaitingForInput : blocked ? MachineStatus.OutputBlocked : Count >= Capacity ? MachineStatus.StorageFull : MachineStatus.Working;
        public string Prompt => "Load 1 held sealed bottle or can (" + Count + "/" + Capacity + ")";
        public string Feedback => Status.ToString();
        public void Configure(PlayerInventory playerInventory, GameEconomy gameEconomy) { inventory = playerInventory; economy = gameEconomy; }
        public void Interact() { LoadFromInventory(); }
        public int LoadFromInventory() { return LoadFromInventory(inventory); }
        public int LoadFromInventory(PlayerInventory source)
        {
            if (!isActiveAndEnabled || source == null || Count >= Capacity || source.ActiveBottle == null || source.ActiveBottle.IsOpened) { return 0; }
            Bottle bottle = source.RemoveActive();
            if (TryReceive(bottle)) { return 1; }
            if (!source.TryPickUp(bottle)) { bottle.Drop(InputPosition); }
            return 0;
        }
        public bool CanReceive(Bottle bottle) => isActiveAndEnabled && bottle != null && !bottle.IsOpened && Count < Capacity && !bottles.Contains(bottle);
        public bool TryReceive(Bottle bottle)
        {
            if (!CanReceive(bottle)) { return false; }
            var slot = new GameObject("Loaded container").transform;
            slot.SetParent(transform, false);
            bottle.Dock(slot);
            bottle.gameObject.SetActive(true);
            bottles.Add(bottle);
            ArrangeStock();
            return true;
        }
        private void ArrangeStock()
        {
            int columns = Mathf.Max(5, Mathf.CeilToInt(Mathf.Sqrt(Count * 1.25f)));
            int rows = Mathf.Max(4, Mathf.CeilToInt((float)Count / columns));
            float spacing = Mathf.Min(1.36f / columns, 1.08f / rows);
            for (int i = 0; i < Count; i++)
            {
                Transform slot = bottles[i].transform.parent;
                float x = (i % columns - (columns - 1) * .5f) * spacing;
                float z = (i / columns - (rows - 1) * .5f) * spacing;
                if (i == 0 && elapsed > 0f) { continue; }
                slot.localPosition = new Vector3(-x, 1.635f + Mathf.Max(0f, .27f - spacing), z);
                slot.localScale = Vector3.one * (spacing / .31f);
            }
        }
        private void OnEnable() { ConveyorConnections.Register(this); }
        private void OnDisable() { ConveyorConnections.Unregister(this); }
        private void Update()
        {
            bottles.RemoveAll(bottle => bottle == null);
            if (Count == 0) { elapsed = 0f; return; }
            if (outputDock == null) { blocked = true; return; }
            var next = ConveyorConnections.ReadyReceiver(OutputPosition, OutputDirection, this, bottles[0]);
            blocked = next == null;
            if (blocked) return;
            elapsed = Mathf.Min(Duration, elapsed + Time.deltaTime);

            Transform slot = bottles[0].transform.parent;
            float travelTime = Mathf.Min(Duration, .85f);
            float progress = Mathf.Clamp01(1f - (Duration - elapsed) / travelTime);
            if (progress > 0f)
            {
                Vector3 exit = transform.InverseTransformPoint(OutputPosition);
                Vector3 rim = new Vector3(exit.x, 2.02f, exit.z);
                Vector3 destination = progress < .5f ? rim : exit;
                float remaining = progress < .5f ? .5f - progress : 1f - progress;
                float blend = Time.deltaTime / (remaining * travelTime + Time.deltaTime);
                slot.localPosition = Vector3.Lerp(slot.localPosition, destination, blend);
                slot.localScale = Vector3.Lerp(slot.localScale, Vector3.one, blend);
            }
            if (elapsed < Duration) { return; }

            if (!next.TryReceive(bottles[0])) { return; }
            Destroy(slot.gameObject);
            bottles.RemoveAt(0);
            elapsed = 0f;
            ArrangeStock();
        }
    }
}
