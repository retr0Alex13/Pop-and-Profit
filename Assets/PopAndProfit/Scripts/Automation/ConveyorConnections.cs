using System.Collections.Generic;
using UnityEngine;

namespace PopAndProfit
{
    public interface IConveyorReceiver
    {
        Vector3 InputPosition { get; }
        Vector3 InputDirection { get; }
        bool TryReceive(Bottle bottle);
    }
    public static class ConveyorConnections
    {
        private static readonly List<IConveyorReceiver> receivers = new List<IConveyorReceiver>();
        public static void Register(IConveyorReceiver receiver)
        {
            if (!receivers.Contains(receiver)) { receivers.Add(receiver); }
        }
        public static void Unregister(IConveyorReceiver receiver) { receivers.Remove(receiver); }
        public static IConveyorReceiver FindReceiver(Vector3 outputPosition, Vector3 outputDirection, IConveyorReceiver source = null)
        {
            const float CONNECTION_DISTANCE = .12f;
            const float DIRECTION_ALIGNMENT = .98f;
            foreach (IConveyorReceiver receiver in receivers)
            {
                if (ReferenceEquals(receiver, source)) { continue; }
                if (Vector3.Distance(receiver.InputPosition, outputPosition) <= CONNECTION_DISTANCE &&
                    Vector3.Dot(receiver.InputDirection, outputDirection) >= DIRECTION_ALIGNMENT)
                {
                    return receiver;
                }
            }
            return null;
        }
    }
}
