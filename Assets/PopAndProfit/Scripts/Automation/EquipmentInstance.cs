using UnityEngine;

namespace PopAndProfit
{
    public sealed class EquipmentInstance : MonoBehaviour
    {
        [SerializeField] private EquipmentDefinition definition;
        [SerializeField] private EquipmentPlacement placement;
        [SerializeField, HideInInspector] private string instanceId;
        public string InstanceId => string.IsNullOrEmpty(instanceId)
            ? instanceId = System.Guid.NewGuid().ToString("N")
            : instanceId;
        public EquipmentDefinition Definition => definition;
        public EquipmentPlacement Placement => placement;
        private MonoBehaviour processor;
        private MonoBehaviour Processor => processor != null ? processor : processor = GetComponent<IMachineStatus>() as MonoBehaviour;
        public bool IsOperational => Processor != null && Processor.enabled;

        public void SetOperational(bool enabledState)
        {
            // Leave the instance and settings interaction active so paused equipment can be resumed or moved.
            if (Processor != null) Processor.enabled = enabledState;
        }
        private void Start()
        {
            if (placement == null) { FindAnyObjectByType<EquipmentSceneContext>()?.Configure(this); }
        }
        public void Configure(EquipmentDefinition equipmentDefinition, EquipmentPlacement equipmentPlacement)
        {
            definition = equipmentDefinition;
            placement = equipmentPlacement;
        }
        internal MachineSnapshot CaptureState()
        {
            var state = new MachineSnapshot
            {
                id = InstanceId,
                definition = definition.DefinitionId,
                position = transform.position,
                rotation = transform.rotation,
                operational = IsOperational
            };
            if (TryGetComponent(out ConveyorSegment conveyor)) conveyor.CaptureState(state);
            else if (TryGetComponent(out ContainerOpeningMachine opener)) opener.CaptureState(state);
            else if (TryGetComponent(out CodeScanner scanner)) scanner.CaptureState(state);
            else if (TryGetComponent(out BottleHopper hopper)) hopper.CaptureState(state);
            else if (TryGetComponent(out BottleRecycler recycler)) recycler.CaptureState(state);
            else if (TryGetComponent(out AutoSupplier supplier)) supplier.CaptureState(state);
            return state;
        }

        internal void RestoreContents(MachineSnapshot state, System.Collections.Generic.Dictionary<string, Bottle> world,
            System.Collections.Generic.Dictionary<string, BottleCap> caps)
        {
            if (TryGetComponent(out ConveyorSegment conveyor)) conveyor.RestoreState(state, world);
            else if (TryGetComponent(out ContainerOpeningMachine opener)) opener.RestoreState(state, world);
            else if (TryGetComponent(out CodeScanner scanner)) scanner.RestoreState(state, world, caps);
            else if (TryGetComponent(out BottleHopper hopper)) hopper.RestoreState(state, world);
            else if (TryGetComponent(out BottleRecycler recycler)) recycler.RestoreState(state, world);
            else if (TryGetComponent(out AutoSupplier supplier)) supplier.RestoreState(state, world);
        }

        internal void RestoreId(string id) => instanceId = id;

        public bool BeginMove() => placement != null && placement.BeginMove(this);
    }
}
