using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PopAndProfit
{
    public sealed class SessionSave : MonoBehaviour
    {
        private const string WAREHOUSE_SCENE = "PopAndProfitPrototype";
        private static SessionSave current;
        private static SessionSnapshot loading;
        private static bool newGameRequested;
        private static bool switching;
        private static string savePathOverride;
        private static string recoveryError;
        private GameEconomy economy;
        private PlayerMovement movement;
        private PlayerInventory inventory;
        private PlayerUpgrades playerUpgrades;
        private HandheldScannerShop scannerShop;
        private EquipmentShop shop;
        private EquipmentPlacement placement;
        private MilestoneManager milestones;
        private ObjectiveTracker objectives;
        private SessionSnapshot available;
        private double nextAutosave;

        public static bool HasActiveGame { get; private set; }
        public static bool HasSave => current != null && current.available != null;
        public static bool HasSaveData => Slot.HasData;
        public static bool ShowIntro { get; set; }
        public static string LastError { get; private set; }
        public static string ContinueNotice { get; private set; }
        internal static WarehouseEndingResults EndingResults { get; set; }
        internal static double ActivePlaySeconds { get; private set; }
        private static SaveSlot Slot => new SaveSlot(savePathOverride ?? Path.Combine(Application.persistentDataPath, "campaign-v4"));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            current = null;
            loading = null;
            newGameRequested = false;
            switching = false;
            HasActiveGame = false;
            ShowIntro = false;
            EndingResults = null;
            ActivePlaySeconds = 0;
            LastError = null;
            ContinueNotice = null;
            savePathOverride = null;
            recoveryError = null;
            SceneManager.sceneLoaded -= BindWarehouse;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            if (Application.isEditor || Debug.isDebugBuild)
            {
                string[] arguments = Environment.GetCommandLineArgs();
                int saveArgument = Array.IndexOf(arguments, "-popSaveDirectory");
                if (saveArgument >= 0 && saveArgument + 1 < arguments.Length)
                    savePathOverride = arguments[saveArgument + 1];
            }
            SceneManager.sceneLoaded += BindWarehouse;
        }

        private static void BindWarehouse(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != WAREHOUSE_SCENE) return;
            current = new GameObject("Campaign session").AddComponent<SessionSave>();
            current.Initialize();
        }

        private void Initialize()
        {
            economy = FindAnyObjectByType<GameEconomy>();
            inventory = FindAnyObjectByType<PlayerInventory>();
            movement = FindAnyObjectByType<PlayerMovement>();
            playerUpgrades = FindAnyObjectByType<PlayerUpgrades>();
            scannerShop = FindAnyObjectByType<HandheldScannerShop>();
            shop = FindAnyObjectByType<EquipmentShop>();
            placement = FindAnyObjectByType<EquipmentPlacement>();
            milestones = FindAnyObjectByType<MilestoneManager>();
            objectives = FindAnyObjectByType<ObjectiveTracker>();
            bool startNew = newGameRequested;
            SessionSnapshot requested = loading;
            switching = false;
            newGameRequested = false;
            loading = null;
            LastError = null;
            ContinueNotice = null;
            ShowIntro = false;
            EndingResults = null;
            ActivePlaySeconds = 0;
            HasActiveGame = startNew || requested != null;

            if (requested != null)
            {
                try
                {
                    Restore(requested);
                    ActivePlaySeconds = requested.activeSeconds;
                    EndingResults = requested.hasEnding ? requested.ending : null;
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    HasActiveGame = false;
                    recoveryError = "Не вдалося відновити склад.";
                    ReloadWarehouse();
                    return;
                }
            }
            else if (startNew) ShowIntro = true;

            nextAutosave = ActivePlaySeconds + economy.Rules.AutosaveSeconds;
            if (!HasActiveGame)
            {
                ReadAvailable();
                if (recoveryError != null) LastError = recoveryError;
                recoveryError = null;
            }
        }

        private void ReadAvailable()
        {
            available = Slot.Read(IsValid, out bool fromBackup);
            ContinueNotice = fromBackup ? "Доступна резервна копія збереження." : null;
            if (available == null && Slot.HasData)
                LastError = "Збереження пошкоджено або воно несумісне з цією версією.";
        }

        public static void StartNewGame()
        {
            if (current == null || switching) return;
            newGameRequested = true;
            ReloadWarehouse();
        }

        public static bool ContinueGame()
        {
            if (current == null || switching) return false;
            current.ReadAvailable();
            if (current.available == null) return false;
            loading = current.available;
            ReloadWarehouse();
            return true;
        }

        public static void ReturnToTitle()
        {
            if (current == null || switching) return;
            ReloadWarehouse();
        }

        private static void ReloadWarehouse()
        {
            switching = true;
            SceneManager.LoadScene(WAREHOUSE_SCENE, LoadSceneMode.Single);
        }

        public static bool SaveNow()
        {
            if (current == null || !HasActiveGame || switching) return false;
            try
            {
                SessionSnapshot state = current.Capture();
                if (!current.IsValid(state)) throw new InvalidDataException("The campaign snapshot failed validation.");
                Slot.Write(state, current.IsValid);
                current.available = state;
                LastError = null;
                return true;
            }
            catch (Exception error)
            {
                Debug.LogError("Campaign save failed: " + error.Message);
                LastError = "Не вдалося зберегти гру. Попереднє збереження доступне, якщо воно існувало.";
                return false;
            }
        }

        private void LateUpdate()
        {
            if (!HasActiveGame || switching || Time.timeScale <= 0f) return;
            ActivePlaySeconds += Time.unscaledDeltaTime;
            if (ActivePlaySeconds < nextAutosave) return;
            nextAutosave = ActivePlaySeconds + economy.Rules.AutosaveSeconds;
            SaveNow();
        }

        private SessionSnapshot Capture()
        {
            return new SessionSnapshot
            {
                balance = SaveMoney.Write(economy.Wallet.Balance),
                totalEarned = SaveMoney.Write(economy.Wallet.TotalEarned),
                advanceOutstanding = economy.AdvanceOutstanding,
                activeSeconds = ActivePlaySeconds,
                hasEnding = EndingResults != null,
                ending = EndingResults,
                ledger = economy.Stock.Ledger.CaptureState(),
                statistics = economy.Statistics.CaptureState(),
                factory = economy.Upgrades.Capture(),
                milestones = milestones.CaptureRewardedIdentifiers(),
                guidance = objectives.CaptureGuidance(),
                playerPosition = movement.transform.position,
                playerRotation = movement.transform.rotation,
                viewPitch = movement.ViewPitch,
                playerLevels = playerUpgrades.CaptureLevels(),
                multiLevel = playerUpgrades.MultiOpeningLevel,
                scanner = scannerShop.CaptureState(),
                inventory = inventory.CaptureState(),
                boughtCrate = economy.Stock.BoughtCrate,
                loadedCrate = economy.Stock.LoadedCrate,
                deliverySlots = economy.Stock.CaptureSlots(),
                crates = FindObjectsByType<SupplyCrate>().Where(crate => crate.Count > 0)
                    .Select(crate => crate.CaptureState(inventory.Crate == crate)).ToArray(),
                bottles = FindObjectsByType<Bottle>(FindObjectsInactive.Include)
                    .Where(bottle => !bottle.IsRecycled && !string.IsNullOrEmpty(bottle.SaveCode)).Select(bottle => bottle.CaptureState()).ToArray(),
                caps = FindObjectsByType<BottleCap>(FindObjectsInactive.Include)
                    .Where(cap => !string.IsNullOrEmpty(cap.SaveCode) &&
                        (cap.GetComponentInParent<Bottle>() is not Bottle parent || !parent.IsRecycled))
                    .Select(cap => cap.CaptureState()).ToArray(),
                purchases = shop.CapturePurchases(),
                machines = FindObjectsByType<EquipmentInstance>(FindObjectsInactive.Include)
                    .Where(instance => instance.Definition != null).Select(instance => instance.CaptureState()).ToArray()
            };
        }

        private void Restore(SessionSnapshot state)
        {
            CodeLedger ledger = economy.Stock.Ledger;
            ledger.RestoreState(state.ledger);
            economy.RestoreState(state);
            milestones.RestoreRewardedIdentifiers(state.milestones);
            objectives.RestoreGuidance(state.guidance);
            playerUpgrades.RestoreState(state.playerLevels, state.multiLevel);
            movement.RestorePose(state.playerPosition, state.playerRotation, state.viewPitch);
            scannerShop.RestoreState(state.scanner);
            shop.RestorePurchases(state.purchases);

            var attached = new HashSet<string>(state.caps.Select(cap => cap.attachedBottle).Where(code => !string.IsNullOrEmpty(code)));
            var world = state.bottles.ToDictionary(bottle => bottle.code,
                bottle => economy.Stock.CreateSavedBottle(bottle, attached.Contains(bottle.code)));
            var caps = new Dictionary<string, BottleCap>(StringComparer.Ordinal);
            foreach (CapSnapshot saved in state.caps)
            {
                BottleCap cap = string.IsNullOrEmpty(saved.attachedBottle)
                    ? economy.Stock.CreateSavedLooseCap(saved) : world[saved.attachedBottle].Cap;
                cap.RestoreState(saved, inventory, ledger);
                caps.Add(saved.code, cap);
                if (world.TryGetValue(saved.code, out Bottle bottle))
                    bottle.RestoreCapReference(cap, !string.IsNullOrEmpty(saved.followingBottle));
            }

            economy.Stock.RestoreStock(state, world);
            SupplyCrate carried = null;
            foreach (CrateSnapshot saved in state.crates)
            {
                var crate = SupplyCrate.Restore(saved, economy.Stock, inventory, world);
                if (saved.carried) carried = crate;
            }

            foreach (MachineSnapshot saved in state.machines)
            {
                EquipmentInstance machine = placement.RestoreEquipment(shop.FindDefinition(saved.definition), saved);
                machine.RestoreContents(saved, world, caps);
            }

            inventory.RestoreState(state.inventory, world, caps, carried);

            // Docking establishes ownership and parenting. Restore each saved in-flight pose afterwards.
            foreach (BottleSnapshot saved in state.bottles)
            {
                Bottle bottle = world[saved.code];
                saved.pose.Restore(bottle.transform, bottle.GetComponent<Rigidbody>());
            }
            foreach (CapSnapshot saved in state.caps)
            {
                BottleCap cap = caps[saved.code];
                saved.pose.Restore(cap.transform, cap.GetComponent<Rigidbody>());
                if (!string.IsNullOrEmpty(saved.followingBottle)) cap.FollowBottle(world[saved.followingBottle]);
            }
            Physics.SyncTransforms();
        }

        private bool IsValid(SessionSnapshot state) => SessionValidation.IsValid(state, economy, shop, playerUpgrades);
    }
}
