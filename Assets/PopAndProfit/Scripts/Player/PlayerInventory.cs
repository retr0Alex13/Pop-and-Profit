using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PopAndProfit
{
    [DefaultExecutionOrder(-100)]
    public sealed class PlayerInventory : MonoBehaviour
    {
        [SerializeField] private Transform hand;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerTools tools;
        [SerializeField] private int capacity = 2;
        [SerializeField] private float openingDuration = 2f;
        private readonly List<Bottle> bottles = new List<Bottle>();
        private int activeIndex;
        private float openingElapsed;
        private bool isOpening;
        private GameRules campaign;
        private int batchSize = 1;
        private float cycle;
        private int openingLevel;
        private Bottle openingTarget;
        private float targetDuration;
        private int startedFrame;
        private readonly List<(Bottle item, float duration)> pending = new();
        public bool IsOpening => isOpening;
        public float CycleDuration => cycle;
        public SupplyCrate Crate { get; private set; }
        public void ConfigureBatch(GameRules rules, int size, int level = 0)
        {
            campaign = rules;
            openingLevel = level;
            batchSize = size;
        }
        public void Carry(SupplyCrate crate)
        {
            if (isOpening || Crate != null || !movement.CanAct || tools.BlocksContainerInput) return;
            Crate = crate;
            crate.Attach(viewCamera.transform);
            tools.RefreshHands();
        }
        public void ReleaseCrate(SupplyCrate crate)
        {
            if (Crate != crate) return;
            Crate = null;
            tools.RefreshHands();
        }
        private BottleCap heldCap;
        public event Action OnBottleOpened;
        public event Action OnConveyorPickup;
        public event Action<Bottle, float> OnOpeningProgressChanged;
        private Bottle SelectedBottle => bottles.Count == 0 ? null : bottles[activeIndex];
        public Bottle ActiveBottle => heldCap == null ? SelectedBottle : null;
        public BottleCap HeldCap => heldCap;
        public int Count => bottles.Count + (heldCap != null ? 1 : 0);
        public int Capacity => capacity;
        internal bool CanTakeConveyorBottle(Bottle bottle, bool requirePlayerControl = true)
        {
            if (requirePlayerControl && (!movement.CanAct || tools != null && tools.BlocksContainerInput) ||
                isOpening || Crate != null || bottle == null || heldCap != null)
                return false;
            if (bottles.Contains(bottle)) return false;
            if (Count >= capacity)
            {
                Feedback = "Інвентар заповнений. Звільніть місце, щоб узяти тару.";
                return false;
            }
            return true;
        }
        internal bool CanPlaceOnConveyor(Bottle bottle) => movement.CanAct &&
            (tools == null || !tools.BlocksContainerInput) && !isOpening && Crate == null && heldCap == null &&
            bottle != null && ActiveBottle == bottle && bottle.IsHeld;
        public float OpeningDuration => isOpening ? targetDuration : openingDuration;
        public float OpeningProgress => isOpening ? Mathf.Clamp01(openingElapsed / cycle) : 0f;
        public string LastInspectedCode { get; private set; } = string.Empty;
        public string Feedback { get; private set; } = "Візьміть напій зі складу, відкрийте й огляньте кришку.";
        public bool TryPickUp(Bottle bottle)
        {
            if (Crate != null || bottle == null || bottles.Contains(bottle) || isOpening)
            {
                return false;
            }
            if (heldCap != null)
            {
                Feedback = "Киньте кришку [G], щоб взяти напій.";
                return false;
            }
            if (Count >= capacity)
            {
                Feedback = "Інвентар заповнений. Звільніть місце, щоб узяти тару.";
                return false;
            }
            if (ActiveBottle != null)
            {
                ActiveBottle.gameObject.SetActive(false);
            }
            bottles.Add(bottle);
            activeIndex = bottles.Count - 1;
            bottle.Hold(hand);
            RefreshHeldItemVisibility();
            Feedback = bottle.IsOpened ? $"Порожня {bottle.DisplayName}. Здайте її в бак." : "ЛКМ · Відкрити";
            return true;
        }

        internal void NotifyConveyorPickup()
        {
            Feedback = "Тару взято з конвеєра.";
            OnConveyorPickup?.Invoke();
        }

        internal void NotifyConveyorPlacement() => Feedback = "Тару поставлено на конвеєр.";

        public bool TryPickUpCap(BottleCap cap)
        {
            if (!movement.CanAct || tools != null && tools.BlocksContainerInput || isOpening || cap == null || !cap.CanPickUp)
            {
                return false;
            }
            return TakeCapInHand(cap);
        }
        internal bool TryCollectDockedCap(BottleCap cap)
        {
            return cap != null && !isOpening && (tools == null || !tools.BlocksContainerInput) && TakeCapInHand(cap);
        }
        private bool TakeCapInHand(BottleCap cap)
        {
            if (heldCap != null || Count >= capacity)
            {
                Feedback = "Киньте предмет [G], щоб взяти кришку.";
                return false;
            }
            heldCap = cap;
            cap.Hold(hand, viewCamera.transform.rotation);
            RefreshHeldItemVisibility();
            if (cap.IsRevealed)
            {
                InspectCap(cap.ReadableCode);
            }
            return true;
        }
        internal BottleCap RemoveHeldCap()
        {
            if (tools != null && tools.BlocksContainerInput)
            {
                return null;
            }
            BottleCap removedCap = heldCap;
            heldCap = null;
            RefreshHeldItemVisibility();
            return removedCap;
        }
        public void RefreshHeldItemVisibility()
        {
            bool showHeldItem = tools == null || !tools.OccupiesHands;
            if (SelectedBottle != null)
            {
                SelectedBottle.gameObject.SetActive(showHeldItem && heldCap == null);
            }
            if (heldCap != null)
            {
                heldCap.gameObject.SetActive(showHeldItem);
            }
        }
        public void InspectCap(string code)
        {
            LastInspectedCode = code;
            Feedback = "КОД: " + code + "  |  Введіть у терміналі.";
        }
        public float DurationFor(ContainerType type) => campaign == null ? openingDuration : campaign.OpeningSeconds(type, openingLevel);

        public bool BeginOpening()
        {
            if (!isActiveAndEnabled || !movement.CanAct || isOpening || Crate != null ||
                tools != null && tools.BlocksContainerInput || !Owns(ActiveBottle) ||
                ActiveBottle.IsOpened || !ActiveBottle.gameObject.activeInHierarchy) return false;

            // Capture the selection and its timings once. A later upgrade cannot retime a live batch.
            pending.Clear();
            cycle = 0f;
            for (int i = 0; i < bottles.Count && pending.Count < Mathf.Min(capacity, batchSize); i++)
            {
                Bottle item = bottles[(activeIndex + i) % bottles.Count];
                if (!Owns(item) || item.IsOpened) continue;
                float duration = DurationFor(item.ContainerType);
                pending.Add((item, duration));
                cycle = Mathf.Max(cycle, duration);
            }
            if (pending.Count == 0) return false;
            openingTarget = pending[0].item;
            targetDuration = pending[0].duration;
            startedFrame = Time.frameCount;
            isOpening = true;
            openingElapsed = 0f;
            OnOpeningProgressChanged?.Invoke(openingTarget, 0f);
            return true;
        }

        private bool Owns(Bottle item) => item != null && item.IsHeld && item.transform.parent == hand && bottles.Contains(item);

        public void CancelOpening()
        {
            if (!isOpening) return;
            var target = openingTarget;
            pending.Clear();
            openingTarget = null;
            isOpening = false;
            openingElapsed = 0f;
            OnOpeningProgressChanged?.Invoke(target, 0f);
        }

        private void InterruptOpening()
        {
            CancelOpening();
            var selected = ActiveBottle;
            bottles.RemoveAll(item => item == null || !item.IsHeld || item.transform.parent != hand);
            activeIndex = selected == null ? 0 : Mathf.Max(0, bottles.IndexOf(selected));
            RefreshHeldItemVisibility();
            Feedback = ActiveBottle == null ? "" : ActiveBottle.IsOpened ? "Напій відкрито." : "ЛКМ · Відкрити";
        }
        public bool DropActive()
        {
            if (!movement.CanAct || tools != null && tools.BlocksContainerInput || isOpening)
            {
                return false;
            }
            Vector3 dropPosition = viewCamera.transform.position + viewCamera.transform.forward * .65f;
            if (heldCap != null)
            {
                BottleCap droppedCap = RemoveHeldCap();
                droppedCap.Drop(dropPosition);
                Feedback = "Кришку кинуто. E — підняти.";
                return true;
            }
            if (ActiveBottle == null)
            {
                return false;
            }
            Bottle droppedBottle = RemoveActive();
            droppedBottle.Drop(dropPosition);
            Feedback = "Тару кинуто. E — підняти.";
            return true;
        }
        public Bottle RemoveActive()
        {
            if (isOpening) return null;
            Bottle removedBottle = ActiveBottle;
            if (removedBottle == null)
            {
                return null;
            }
            CancelOpening();
            bottles.RemoveAt(activeIndex);
            activeIndex = 0;
            RefreshHeldItemVisibility();
            Feedback = ActiveBottle == null ? "" :
                ActiveBottle.IsOpened ? "Зчитайте код або здайте тару." :
                "ЛКМ · Відкрити";
            return removedBottle;
        }
        public Bottle RemoveFirstUnopened()
        {
            if (isOpening || heldCap != null) { return null; }
            for (int i = 0; i < bottles.Count; i++)
            {
                if (bottles[i].IsOpened) { continue; }
                if (ActiveBottle != null) { ActiveBottle.gameObject.SetActive(false); }
                activeIndex = i;
                return RemoveActive();
            }
            return null;
        }
        public void SetCapacity(int value)
        {
            capacity = Mathf.Max(1, value);
        }
        public void SetOpeningDuration(float duration)
        {
            openingDuration = Mathf.Max(.15f, duration);
        }
        private void Cycle()
        {
            if (isOpening || heldCap != null || bottles.Count < 2)
            {
                return;
            }
            ActiveBottle.gameObject.SetActive(false);
            activeIndex = (activeIndex + 1) % bottles.Count;
            ActiveBottle.gameObject.SetActive(true);
            if (campaign != null && ActiveBottle.IsOpened && !ActiveBottle.WasOpenedAutomatically) InspectCap(ActiveBottle.RevealedCode);
        }
        private void Update()
        {
            if (isOpening)
            {
                AdvanceOpening();
                return;
            }
            if (!movement.CanAct || tools != null && tools.BlocksContainerInput) return;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.gKey.wasPressedThisFrame) { DropActive(); return; }
                if (Keyboard.current.tabKey.wasPressedThisFrame) { Cycle(); return; }
            }
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) BeginOpening();
        }

        private void AdvanceOpening()
        {
            if (movement.IsPaused || Time.frameCount == startedFrame) return;
            if (!Owns(openingTarget) || ActiveBottle != openingTarget || !openingTarget.gameObject.activeInHierarchy ||
                movement.IsBlocked || tools != null && tools.OccupiesHands)
            {
                InterruptOpening();
                return;
            }
            // This frame's delta belongs to the interval since the last rendered frame.
            openingElapsed += Time.deltaTime;
            if (!openingTarget.IsOpened)
                OnOpeningProgressChanged?.Invoke(openingTarget, Mathf.Clamp01(openingElapsed / targetDuration));
            for (int i = pending.Count - 1; i >= 0 && isOpening; i--)
            {
                var (item, duration) = pending[i];
                if (!Owns(item) || item.IsOpened)
                {
                    InterruptOpening();
                    return;
                }
                if (openingElapsed < duration) continue;
                pending.RemoveAt(i);
                // Hidden bottles need their opening visuals subscribed for cap ejection.
                bool stowed = !item.gameObject.activeSelf;
                if (stowed)
                {
                    item.transform.localPosition = Vector3.right * (.12f * ((i + 2) / 2) * (i % 2 == 0 ? 1 : -1));
                    item.gameObject.SetActive(true);
                }
                bool opened = item.Open();
                if (stowed && item != null)
                {
                    item.transform.localPosition = Vector3.zero;
                    item.gameObject.SetActive(false);
                }
                if (opened) OnBottleOpened?.Invoke();
            }
            if (isOpening && pending.Count == 0)
            {
                CancelOpening();
                if (ActiveBottle != null && ActiveBottle.IsOpened) InspectCap(ActiveBottle.RevealedCode);
            }
        }
        internal InventorySnapshot CaptureState() => new InventorySnapshot
        {
            bottles = bottles.FindAll(bottle => bottle != null).ConvertAll(bottle => bottle.SaveCode).ToArray(),
            selection = activeIndex,
            cap = heldCap != null ? heldCap.SaveCode : null,
            inspected = LastInspectedCode,
            opening = isOpening,
            elapsed = openingElapsed,
            duration = cycle,
            targetDuration = targetDuration,
            openingTarget = openingTarget != null ? openingTarget.SaveCode : null,
            pending = pending.ConvertAll(entry => new OpeningSnapshot { code = entry.item.SaveCode, duration = entry.duration }).ToArray()
        };

        internal void RestoreState(InventorySnapshot state, Dictionary<string, Bottle> world,
            Dictionary<string, BottleCap> caps, SupplyCrate crate)
        {
            bottles.Clear();
            foreach (string code in state.bottles)
            {
                Bottle bottle = world[code];
                bottles.Add(bottle);
                bottle.Hold(hand);
                bottle.gameObject.SetActive(false);
            }
            activeIndex = state.selection;
            if (!string.IsNullOrEmpty(state.cap))
            {
                heldCap = caps[state.cap];
                heldCap.Hold(hand, viewCamera.transform.rotation);
            }
            Crate = crate;
            if (Crate != null) Crate.Attach(viewCamera.transform);
            LastInspectedCode = state.inspected;
            if (!string.IsNullOrEmpty(LastInspectedCode)) InspectCap(LastInspectedCode);
            RefreshHeldItemVisibility();
            if (!state.opening) return;
            isOpening = true;
            openingTarget = world[state.openingTarget];
            openingElapsed = state.elapsed;
            cycle = state.duration;
            targetDuration = state.targetDuration;
            startedFrame = Time.frameCount;
            foreach (var entry in state.pending) pending.Add((world[entry.code], entry.duration));
            if (!openingTarget.IsOpened)
                OnOpeningProgressChanged?.Invoke(openingTarget, Mathf.Clamp01(openingElapsed / targetDuration));
        }

        private void OnDisable()
        {
            CancelOpening();
        }
    }
}
