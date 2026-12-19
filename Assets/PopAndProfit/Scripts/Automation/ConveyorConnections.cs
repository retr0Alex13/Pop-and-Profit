using System.Collections.Generic;
using UnityEngine;

namespace PopAndProfit
{
    public interface IConveyorReceiver
    {
        Vector3 InputPosition { get; }
        Vector3 InputDirection { get; }
        bool CanReceive(Bottle bottle);
        bool TryReceive(Bottle bottle);
    }
    public static class ConveyorConnections
    {
        private static readonly List<IConveyorReceiver> receivers = new List<IConveyorReceiver>();
        private static readonly HashSet<AutoSupplier> suppliers = new();
        internal static void RegisterSupplier(AutoSupplier supplier) => suppliers.Add(supplier);
        internal static void UnregisterSupplier(AutoSupplier supplier) => suppliers.Remove(supplier);

        public static bool HasInput(IConveyorReceiver target)
        {
            if (target == null) return false;
            foreach (var supplier in suppliers)
                if (supplier != null && Aligned(target, supplier.OutputPosition, supplier.OutputDirection)) return true;

            foreach (var source in receivers)
            {
                if (ReferenceEquals(source, target) || !IsAvailable(source)) continue;
                bool connected = source switch
                {
                    BottleHopper hopper => Aligned(target, hopper.OutputPosition, hopper.OutputDirection),
                    ContainerOpeningMachine opener => Aligned(target, opener.OutputPosition, opener.OutputDirection),
                    CodeScanner scanner => Aligned(target, scanner.OutputPosition, scanner.OutputDirection),
                    ConveyorSegment belt => Aligned(target, belt.OutputPosition, belt.OutputDirection),
                    _ => false
                };
                if (connected) return true;
            }
            return false;
        }

        private static bool Aligned(IConveyorReceiver receiver, Vector3 position, Vector3 direction)
        {
            const float CONNECTION_DISTANCE = .12f;
            const float DIRECTION_ALIGNMENT = .98f;
            return Vector3.Distance(receiver.InputPosition, position) <= CONNECTION_DISTANCE &&
                   Vector3.Dot(receiver.InputDirection, direction) >= DIRECTION_ALIGNMENT;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() { receivers.Clear(); suppliers.Clear(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterLoadedReceivers()
        {
            // OnEnable does not run again when both scene and domain reload are disabled.
            foreach (MonoBehaviour component in Object.FindObjectsByType<MonoBehaviour>())
            {
                if (component is AutoSupplier supplier && supplier.isActiveAndEnabled) RegisterSupplier(supplier);
                if (component is IConveyorReceiver receiver) { Register(receiver); }
            }
        }
        public static void Register(IConveyorReceiver receiver)
        {
            if (IsAvailable(receiver) && !receivers.Contains(receiver)) { receivers.Add(receiver); }
        }
        public static void Unregister(IConveyorReceiver receiver) { receivers.Remove(receiver); }
        // Trace a single line without allocating per frame. Reject cycles and malformed paths.
        public static IConveyorReceiver Destination(Vector3 position, Vector3 direction, bool requireClear = false)
        {
            for (int i = 0; i <= receivers.Count; i++)
            {
                var next = FindReceiver(position, direction);
                if (!(next is ConveyorSegment belt)) return next;
                if (requireClear && belt.IsOccupied) return null;
                position = belt.OutputPosition;
                direction = belt.OutputDirection;
            }
            return null;
        }

        public static IConveyorReceiver ReadyReceiver(Vector3 position, Vector3 direction, IConveyorReceiver source, Bottle bottle)
        {
            var next = FindReceiver(position, direction, source);
            return next != null && next.CanReceive(bottle) ? next : null;
        }
        public static IConveyorReceiver FindReceiver(Vector3 outputPosition, Vector3 outputDirection, IConveyorReceiver source = null)
        {
            for (int i = receivers.Count - 1; i >= 0; i--)
            {
                IConveyorReceiver receiver = receivers[i];
                if (!IsAvailable(receiver)) { receivers.RemoveAt(i); continue; }
                if (ReferenceEquals(receiver, source)) { continue; }
                if (Aligned(receiver, outputPosition, outputDirection))
                {
                    return receiver;
                }
            }
            return null;
        }
        private static bool IsAvailable(IConveyorReceiver receiver)
        {
            if (receiver == null) { return false; }
            if (receiver is Object unityObject && unityObject == null) { return false; }
            return !(receiver is Behaviour behaviour) || behaviour.isActiveAndEnabled;
        }
    }
}
