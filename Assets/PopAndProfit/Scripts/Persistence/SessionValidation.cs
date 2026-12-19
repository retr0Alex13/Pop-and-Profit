using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PopAndProfit
{
    internal static class SessionValidation
    {
        internal static bool IsValid(SessionSnapshot state, GameEconomy economy, EquipmentShop shop, PlayerUpgrades upgrades)
        {
            if (state == null || state.version != 1 || !CodeLedger.IsValidState(state.ledger) ||
                state.ledger.promotionOpeningTarget < 1 || !SaveMoney.IsValid(state.balance) || !SaveMoney.IsValid(state.totalEarned) ||
                !ValidStatistics(state.statistics) || !economy.Upgrades.CanRestore(state.factory) ||
                state.milestones == null || state.guidance < 0 || !double.IsFinite(state.activeSeconds) || state.activeSeconds < 0d ||
                !ValidVector(state.playerPosition) || !ValidRotation(state.playerRotation) || Math.Abs(state.viewPitch) > 80f ||
                !float.IsFinite(state.viewPitch) || !upgrades.CanRestore(state.playerLevels, state.multiLevel) ||
                state.deliverySlots == null || state.deliverySlots.Length != economy.Stock.MaximumStock ||
                state.bottles == null || state.caps == null || state.crates == null || state.machines == null || state.purchases == null)
                return false;

            var ledger = state.ledger.entries.ToDictionary(record => record.code, StringComparer.Ordinal);
            var jackpot = state.ledger.entries.FirstOrDefault(record => record.openingOrdinal == state.ledger.jackpotOrdinal);
            if (jackpot.submitted != state.hasEnding ||
                state.hasEnding && (state.ending == null || state.ending.winningCode != jackpot.code || !double.IsFinite(state.ending.activeSeconds) ||
                    state.ending.activeSeconds < 0d || state.ending.activeSeconds > state.activeSeconds)) return false;
            if (!ValidScanner(state.scanner, ledger)) return false;

            var bottles = new Dictionary<string, BottleSnapshot>(StringComparer.Ordinal);
            foreach (BottleSnapshot bottle in state.bottles)
            {
                if (bottle == null || string.IsNullOrEmpty(bottle.code) || !ValidType(bottle.type) ||
                    !ledger.TryGetValue(bottle.code, out var entry) || bottle.opened != entry.opened ||
                    bottle.automatic && !bottle.opened || !ValidPose(bottle.pose) || !bottles.TryAdd(bottle.code, bottle)) return false;
            }

            var caps = new Dictionary<string, CapSnapshot>(StringComparer.Ordinal);
            foreach (CapSnapshot cap in state.caps)
            {
                if (cap == null || string.IsNullOrEmpty(cap.code) || !ValidType(cap.type) ||
                    !ledger.TryGetValue(cap.code, out var entry) || cap.revealed != entry.opened || !ValidPose(cap.pose) ||
                    !float.IsFinite(cap.retireRemaining) || cap.retireRemaining < -1f || !caps.TryAdd(cap.code, cap)) return false;

                bool attached = !string.IsNullOrEmpty(cap.attachedBottle);
                bool following = !string.IsNullOrEmpty(cap.followingBottle);
                if (attached || following)
                {
                    if (attached && following || cap.code != (attached ? cap.attachedBottle : cap.followingBottle) ||
                        !bottles.TryGetValue(cap.code, out BottleSnapshot bottle) || cap.type != bottle.type ||
                        attached && bottle.opened || following && !bottle.automatic) return false;
                }
            }

            var owners = new HashSet<string>(StringComparer.Ordinal);
            var capOwners = new HashSet<string>(StringComparer.Ordinal);
            foreach (string code in state.deliverySlots)
                if (!string.IsNullOrEmpty(code) && !AddBottle(code, bottles, owners)) return false;

            if (!ValidInventory(state.inventory, upgrades.SavedCapacity(state.playerLevels), bottles, caps, owners, capOwners, ledger)) return false;
            int carried = 0;
            foreach (CrateSnapshot crate in state.crates)
            {
                if (crate == null || !ValidType(crate.type) || !ValidVector(crate.position) || !ValidRotation(crate.rotation) ||
                    crate.contents == null || crate.contents.Length == 0 || crate.carried && ++carried > 1) return false;
                foreach (string code in crate.contents)
                    if (!AddBottle(code, bottles, owners) || bottles[code].type != crate.type || bottles[code].opened) return false;
            }
            if (carried != 0 && state.inventory.opening) return false;

            var definitions = new HashSet<string>(StringComparer.Ordinal);
            foreach (EquipmentPurchase purchase in state.purchases)
                if (purchase.count <= 0 || shop.FindDefinition(purchase.definition) == null || !definitions.Add(purchase.definition)) return false;
            var instances = new HashSet<string>(StringComparer.Ordinal);
            foreach (MachineSnapshot machine in state.machines)
            {
                if (machine == null || string.IsNullOrEmpty(machine.id) || !instances.Add(machine.id) ||
                    !ValidVector(machine.position) || !ValidRotation(machine.rotation) || machine.stock == null ||
                    !Nonnegative(machine.elapsed) || !Nonnegative(machine.transferElapsed)) return false;
                EquipmentDefinition definition = shop.FindDefinition(machine.definition);
                if (definition == null || definition.Prefab == null ||
                    !ValidMachine(machine, definition.Kind, bottles, caps, owners, capOwners)) return false;
            }
            return true;
        }

        private static bool ValidMachine(MachineSnapshot machine, EquipmentKind kind, Dictionary<string, BottleSnapshot> bottles,
            Dictionary<string, CapSnapshot> caps, HashSet<string> owners, HashSet<string> capOwners)
        {
            bool single = kind == EquipmentKind.Conveyor || kind == EquipmentKind.Opener || kind == EquipmentKind.Scanner;
            if (single && machine.stock.Length > 1) return false;
            if (kind == EquipmentKind.Conveyor && ((int)machine.shape < 0 || (int)machine.shape > 2 || machine.elapsed > 1f)) return false;
            if (kind == EquipmentKind.AutoSupplier && (!ValidType(machine.product) || !SaveMoney.IsValid(machine.reserve))) return false;
            foreach (DockedStock slot in machine.stock)
            {
                if (!ValidVector(slot.slotPosition) || !ValidVector(slot.slotScale) || !AddBottle(slot.code, bottles, owners)) return false;
                bool opened = bottles[slot.code].opened;
                if (kind == EquipmentKind.Recycler && !opened || (kind == EquipmentKind.AutoSupplier || kind == EquipmentKind.Hopper) && opened ||
                    kind == EquipmentKind.Scanner && (!opened || !bottles[slot.code].automatic)) return false;
            }
            if (!string.IsNullOrEmpty(machine.cap) && (kind != EquipmentKind.Scanner || machine.stock.Length != 0 ||
                !AddLooseCap(machine.cap, caps, capOwners))) return false;
            return string.IsNullOrEmpty(machine.scannedCap) || kind == EquipmentKind.Scanner && machine.outputReady &&
                machine.stock.Length == 1 && machine.stock[0].code == machine.scannedCap &&
                caps.TryGetValue(machine.scannedCap, out CapSnapshot scanned) && scanned.followingBottle == machine.scannedCap;
        }

        private static bool ValidInventory(InventorySnapshot state, int capacity, Dictionary<string, BottleSnapshot> bottles,
            Dictionary<string, CapSnapshot> caps, HashSet<string> owners, HashSet<string> capOwners,
            Dictionary<string, CodeLedgerEntryState> ledger)
        {
            if (state == null || state.bottles == null || state.pending == null ||
                state.bottles.Length + (string.IsNullOrEmpty(state.cap) ? 0 : 1) > capacity ||
                state.selection < 0 || state.selection >= Math.Max(1, state.bottles.Length)) return false;
            foreach (string code in state.bottles)
                if (!AddBottle(code, bottles, owners)) return false;
            if (!string.IsNullOrEmpty(state.cap) && !AddLooseCap(state.cap, caps, capOwners)) return false;
            if (!string.IsNullOrEmpty(state.inspected) &&
                (!ledger.TryGetValue(state.inspected, out var inspected) || !inspected.opened)) return false;
            if (!state.opening) return state.pending.Length == 0;
            if (state.bottles.Length == 0 || !string.IsNullOrEmpty(state.cap) ||
                state.bottles[state.selection] != state.openingTarget || state.pending.Length == 0 ||
                !Nonnegative(state.elapsed) || !Nonnegative(state.duration) || !Nonnegative(state.targetDuration) ||
                state.duration <= 0f || state.targetDuration <= 0f || state.elapsed >= state.duration) return false;
            var pending = new HashSet<string>(StringComparer.Ordinal);
            foreach (var opening in state.pending)
                if (string.IsNullOrEmpty(opening.code) || !pending.Add(opening.code) || Array.IndexOf(state.bottles, opening.code) < 0 ||
                    bottles[opening.code].opened || !Nonnegative(opening.duration) || opening.duration <= state.elapsed ||
                    opening.duration > state.duration) return false;
            return true;
        }

        private static bool ValidScanner(ScannerSnapshot scanner, Dictionary<string, CodeLedgerEntryState> ledger)
        {
            if (scanner == null || scanner.memory == null || scanner.memory.Length > HandheldCodeScanner.MemoryCapacity ||
                scanner.batchEnabled && !scanner.memoryEnabled || scanner.memoryEnabled && !scanner.owned ||
                scanner.memory.Length != 0 && !scanner.memoryEnabled) return false;
            return (string.IsNullOrEmpty(scanner.lastScanned) || scanner.owned &&
                    ledger.TryGetValue(scanner.lastScanned, out var last) && last.opened) &&
                scanner.memory.All(code => !string.IsNullOrEmpty(code) && ledger.TryGetValue(code, out var entry) && entry.opened) &&
                scanner.memory.Distinct(StringComparer.Ordinal).Count() == scanner.memory.Length;
        }

        private static bool AddBottle(string code, Dictionary<string, BottleSnapshot> bottles, HashSet<string> owners) =>
            !string.IsNullOrEmpty(code) && bottles.ContainsKey(code) && owners.Add(code);
        private static bool AddLooseCap(string code, Dictionary<string, CapSnapshot> caps, HashSet<string> owners) =>
            caps.TryGetValue(code, out var cap) && cap.revealed && string.IsNullOrEmpty(cap.attachedBottle) &&
            string.IsNullOrEmpty(cap.followingBottle) && owners.Add(code);
        private static bool ValidStatistics(StatisticsSnapshot state) =>
            state != null && state.opened >= 0 && state.automatic >= 0 && state.automatic <= state.opened &&
            state.submitted >= 0 && state.winning >= 0 && state.winning <= state.submitted &&
            state.recycled >= 0 && state.biggest >= 0 && state.peak >= 0 &&
            SaveMoney.IsValid(state.winnings) && SaveMoney.IsValid(state.income) &&
            SaveMoney.IsValid(state.refunds) && SaveMoney.IsValid(state.supplies);
        private static bool ValidType(ContainerType type) => (int)type >= 0 && (int)type <= 2;
        private static bool Nonnegative(float value) => float.IsFinite(value) && value >= 0f;
        private static bool ValidPose(ObjectPose pose) =>
            ValidVector(pose.position) && ValidVector(pose.velocity) && ValidVector(pose.angularVelocity) && ValidRotation(pose.rotation);
        private static bool ValidVector(Vector3 vector) => float.IsFinite(vector.x) && float.IsFinite(vector.y) && float.IsFinite(vector.z);
        private static bool ValidRotation(Quaternion rotation) =>
            float.IsFinite(rotation.x) && float.IsFinite(rotation.y) && float.IsFinite(rotation.z) && float.IsFinite(rotation.w) &&
            Math.Abs(Quaternion.Dot(rotation, rotation) - 1f) < .01f;
    }
}
