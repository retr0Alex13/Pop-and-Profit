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
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() { receivers.Clear(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterLoadedReceivers()
        {
            // OnEnable does not run again when both scene and domain reload are disabled.
            foreach (MonoBehaviour component in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (component is IConveyorReceiver receiver) { Register(receiver); }
            }
        }
        public static void Register(IConveyorReceiver receiver)
        {
            if (IsAvailable(receiver) && !receivers.Contains(receiver)) { receivers.Add(receiver); }
        }
        public static void Unregister(IConveyorReceiver receiver) { receivers.Remove(receiver); }
        public static IConveyorReceiver ReadyReceiver(Vector3 position, Vector3 direction, IConveyorReceiver source, Bottle bottle)
        {
            var next = FindReceiver(position, direction, source);
            return next != null && next.CanReceive(bottle) ? next : null;
        }
        public static IConveyorReceiver FindReceiver(Vector3 outputPosition, Vector3 outputDirection, IConveyorReceiver source = null)
        {
            const float CONNECTION_DISTANCE = .12f;
            const float DIRECTION_ALIGNMENT = .98f;
            for (int i = receivers.Count - 1; i >= 0; i--)
            {
                IConveyorReceiver receiver = receivers[i];
                if (!IsAvailable(receiver)) { receivers.RemoveAt(i); continue; }
                if (ReferenceEquals(receiver, source)) { continue; }
                if (Vector3.Distance(receiver.InputPosition, outputPosition) <= CONNECTION_DISTANCE &&
                    Vector3.Dot(receiver.InputDirection, outputDirection) >= DIRECTION_ALIGNMENT)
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
