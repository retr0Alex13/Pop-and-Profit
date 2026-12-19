using System;
using UnityEngine;

namespace PopAndProfit
{
    [Serializable]
    internal sealed class SessionSnapshot
    {
        public int version = 1;
        public string balance, totalEarned;
        public bool advanceOutstanding;
        public double activeSeconds;
        public bool hasEnding;
        public WarehouseEndingResults ending;
        public CodeLedgerState ledger;
        public StatisticsSnapshot statistics;
        public FactoryProgress factory;
        public string[] milestones;
        public int guidance;
        public Vector3 playerPosition;
        public Quaternion playerRotation;
        public float viewPitch;
        public int[] playerLevels;
        public int multiLevel;
        public ScannerSnapshot scanner;
        public InventorySnapshot inventory;
        public bool boughtCrate, loadedCrate;
        public string[] deliverySlots;
        public CrateSnapshot[] crates;
        public BottleSnapshot[] bottles;
        public CapSnapshot[] caps;
        public EquipmentPurchase[] purchases;
        public MachineSnapshot[] machines;
    }

    [Serializable]
    internal sealed class StatisticsSnapshot
    {
        public int opened, automatic, submitted, winning, recycled, biggest, peak;
        public string winnings, income, refunds, supplies;
    }

    [Serializable]
    internal sealed class ScannerSnapshot
    {
        public bool owned, memoryEnabled, batchEnabled;
        public string lastScanned;
        public string[] memory;
    }

    [Serializable]
    internal sealed class InventorySnapshot
    {
        public string[] bottles;
        public int selection;
        public string cap, inspected;
        public bool opening;
        public float elapsed, duration, targetDuration;
        public string openingTarget;
        public OpeningSnapshot[] pending;
    }

    [Serializable]
    internal struct OpeningSnapshot
    {
        public string code;
        public float duration;
    }

    [Serializable]
    internal sealed class BottleSnapshot
    {
        public string code;
        public ContainerType type;
        public bool opened, automatic, active;
        public ObjectPose pose;
    }

    [Serializable]
    internal sealed class CapSnapshot
    {
        public string code;
        public ContainerType type;
        public bool revealed, scanned, active;
        public float retireRemaining = -1f;
        public string attachedBottle, followingBottle;
        public ObjectPose pose;
    }

    [Serializable]
    internal struct ObjectPose
    {
        public Vector3 position, velocity, angularVelocity;
        public Quaternion rotation;
        public bool kinematic;

        public static ObjectPose Capture(Transform transform, Rigidbody body)
        {
            return new ObjectPose
            {
                position = transform.position,
                rotation = transform.rotation,
                kinematic = body.isKinematic,
                velocity = body.isKinematic ? Vector3.zero : body.linearVelocity,
                angularVelocity = body.isKinematic ? Vector3.zero : body.angularVelocity
            };
        }

        public void Place(Transform transform) => transform.SetPositionAndRotation(position, rotation);

        public void Restore(Transform transform, Rigidbody body)
        {
            Place(transform);
            body.isKinematic = kinematic;
            if (kinematic) return;
            body.linearVelocity = velocity;
            body.angularVelocity = angularVelocity;
        }
    }

    [Serializable]
    internal sealed class CrateSnapshot
    {
        public ContainerType type;
        public bool carried;
        public Vector3 position;
        public Quaternion rotation;
        public string[] contents;
    }

    [Serializable]
    internal struct EquipmentPurchase
    {
        public string definition;
        public int count;
    }

    [Serializable]
    internal sealed class MachineSnapshot
    {
        public string id, definition;
        public Vector3 position;
        public Quaternion rotation;
        public bool operational;
        public ConveyorShape shape;
        public DockedStock[] stock = Array.Empty<DockedStock>();
        public string cap, scannedCap;
        public float elapsed, transferElapsed;
        public bool outputReady, transferring, blocked;
        public bool purchasing;
        public ContainerType product;
        public string reserve, feedback, lastScan;
    }

    [Serializable]
    internal struct DockedStock
    {
        public string code;
        public Vector3 slotPosition, slotScale;

        public static DockedStock Capture(Bottle bottle) => new DockedStock
        {
            code = bottle.SaveCode,
            slotPosition = bottle.transform.parent.localPosition,
            slotScale = bottle.transform.parent.localScale
        };

        public void Dock(Bottle bottle, Transform machine, string label)
        {
            var slot = new GameObject(label).transform;
            slot.SetParent(machine, false);
            slot.localPosition = slotPosition;
            slot.localScale = slotScale;
            bottle.Dock(slot);
        }
    }
}
