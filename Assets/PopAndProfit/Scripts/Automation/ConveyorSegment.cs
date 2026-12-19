using UnityEngine;
using System.Linq;

namespace PopAndProfit
{
    public enum ConveyorShape { Straight, RightCorner, LeftCorner }
    public sealed class ConveyorSegment : MonoBehaviour, IConveyorReceiver, IMachineStatus
    {
        [SerializeField] private ConveyorShape shape;
        [SerializeField, Min(.25f)] private float length = 1f;
        [SerializeField, Min(.1f)] private float speed = .6f;
        [SerializeField] private float surfaceHeight = 1.1f;
        [SerializeField] private Bottle container;
        [SerializeField] private float progress;
        [SerializeField] private Transform straightModel;
        [SerializeField] private Transform cornerModel;
        public Transform CornerModel => cornerModel;
        public void SetShape(ConveyorShape value)
        {
            shape = value;
            if (!cornerModel || !straightModel) return;
            var motion = GetComponent<MachineMotionVisuals>();
            motion.ResetTreads();
            bool turn = value != ConveyorShape.Straight;
            straightModel.gameObject.SetActive(!turn);
            cornerModel.gameObject.SetActive(turn);
            cornerModel.localScale = new Vector3(value == ConveyorShape.LeftCorner ? -1 : 1, 1, 1);
            var parts = (turn ? cornerModel : straightModel).GetComponentsInChildren<MeshRenderer>(true);
            GetComponent<InteractableVisuals>().SetRenderers(parts);
            motion.UseTreads(parts.Where(p => p.name.Contains("Tread")).Select(p => p.transform).ToArray());
            if (container) PositionContainer();
        }
        public bool IsOccupied => container != null;
        public Bottle Container => container;
        public ConveyorShape Shape => shape;
        internal void BindUpgrades(GameEconomy economy)
        {
            MachineUpgrades.Bind(this, economy, EquipmentKind.Conveyor, ApplyUpgrades);
        }

        private void ApplyUpgrades(GlobalUpgrades campaign)
        {
            // Travel progress and the object's current transform remain unchanged.
            speed = campaign.Value(UpgradeId.BeltSpeed);
        }
        public float Speed => speed;
        public int Count => container != null ? 1 : 0;
        public int BufferCount => Count;
        public int Capacity => 1;
        public MachineUpgrades Upgrades => null;
        private bool blocked;
        private bool pickupInProgress;
        public float DistanceMoved { get; private set; }
        public MachineStatus Status => container == null ? MachineStatus.WaitingForInput : blocked ? MachineStatus.OutputBlocked : MachineStatus.Working;
        public Vector3 InputPosition => transform.TransformPoint(new Vector3(0f, surfaceHeight, -length * .5f));
        public Vector3 InputDirection => transform.forward;
        private Vector3 LocalExit => shape == ConveyorShape.Straight ? Vector3.forward * (length * .5f) :
            (shape == ConveyorShape.RightCorner ? Vector3.right : Vector3.left) * (length * .5f);
        public Vector3 OutputPosition => transform.TransformPoint(LocalExit + Vector3.up * surfaceHeight);
        public Vector3 OutputDirection => shape == ConveyorShape.Straight ? transform.forward : shape == ConveyorShape.RightCorner ? transform.right : -transform.right;
        public void Configure(ConveyorShape conveyorShape, float segmentLength, float conveyorSpeed, float height)
        {
            length = Mathf.Max(.25f, segmentLength); speed = Mathf.Max(.1f, conveyorSpeed); surfaceHeight = height;
            SetShape(conveyorShape);
        }
        public bool Recover(PlayerInventory inventory)
        {
            return TryTake(container, inventory, false);
        }
        internal bool TryReceiveFromPlayer(PlayerInventory inventory, Bottle expectedContainer)
        {
            if (pickupInProgress || inventory == null || expectedContainer == null ||
                !inventory.CanPlaceOnConveyor(expectedContainer) || !CanReceive(expectedContainer)) return false;

            pickupInProgress = true;
            try
            {
                Bottle removed = inventory.RemoveActive();
                if (removed != expectedContainer)
                {
                    if (removed != null) inventory.TryPickUp(removed);
                    return false;
                }
                if (!TryReceive(removed))
                {
                    inventory.TryPickUp(removed);
                    return false;
                }
                inventory.NotifyConveyorPlacement();
                return true;
            }
            finally
            {
                pickupInProgress = false;
            }
        }
        internal bool TryTake(Bottle expectedContainer, PlayerInventory inventory, bool requirePlayerControl = true)
        {
            if (pickupInProgress || inventory == null || expectedContainer == null || container != expectedContainer ||
                !expectedContainer.IsDocked || !inventory.CanTakeConveyorBottle(expectedContainer, requirePlayerControl)) return false;

            pickupInProgress = true;
            container = null;
            blocked = false;
            progress = 0f;
            try
            {
                if (!inventory.TryPickUp(expectedContainer))
                {
                    container = expectedContainer;
                    PositionContainer();
                    return false;
                }
                inventory.NotifyConveyorPickup();
                return true;
            }
            finally
            {
                pickupInProgress = false;
            }
        }
        public bool CanReceive(Bottle bottle) => isActiveAndEnabled && bottle != null && container == null;
        public bool TryReceive(Bottle bottle)
        {
            if (!CanReceive(bottle)) { return false; }
            container = bottle;
            blocked = false;
            progress = 0f;
            Quaternion orientation = bottle.transform.rotation;
            container.Dock(transform);
            container.transform.rotation = orientation;
            container.gameObject.SetActive(true);
            container.transform.position = InputPosition;
            return true;
        }
        internal void CaptureState(MachineSnapshot state)
        {
            if (container != null) state.stock = new[] { DockedStock.Capture(container) };
            state.shape = shape;
            state.elapsed = progress;
            state.blocked = blocked;
        }

        internal void RestoreState(MachineSnapshot state, System.Collections.Generic.Dictionary<string, Bottle> world)
        {
            progress = state.elapsed;
            blocked = state.blocked;
            if (state.stock.Length == 0) return;
            container = world[state.stock[0].code];
            container.Dock(transform);
        }

        private void OnEnable() { ConveyorConnections.Register(this); }
        private void OnDisable() { ConveyorConnections.Unregister(this); }
        private void Update()
        {
            if (Time.timeScale == 0f)
            {
                return;
            }

            DistanceMoved = 0f;
            if (container == null) return;
            var next = ConveyorConnections.ReadyReceiver(OutputPosition, OutputDirection, this, container);
            float distance = shape == ConveyorShape.Straight ? length : length * Mathf.PI * .25f;
            // A destination can disappear mid-transfer. Never rewind the bottle.
            float limit = next == null ? Mathf.Max(.5f, progress) : 1f;
            float previous = progress;
            progress = Mathf.Min(limit, progress + Time.deltaTime * speed / distance);
            DistanceMoved = (progress - previous) * distance;
            blocked = next == null && progress >= limit;
            if (DistanceMoved > 0f) PositionContainer();
            if (progress >= 1f && next != null && next.TryReceive(container)) container = null;
        }
        private void PositionContainer()
        {
            Vector3 start = new Vector3(0f, surfaceHeight, -length * .5f);
            Vector3 end = LocalExit + Vector3.up * surfaceHeight;
            Vector3 localPosition = Vector3.Lerp(start, end, progress);
            if (shape != ConveyorShape.Straight)
            {
                float angle = progress * Mathf.PI * .5f;
                localPosition = start + Vector3.forward * (Mathf.Sin(angle) * length * .5f) + LocalExit * (1f - Mathf.Cos(angle));
            }
            container.transform.position = transform.TransformPoint(localPosition);
        }
    }
}
