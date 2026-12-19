using System;
using UnityEngine;

namespace PopAndProfit
{
    public sealed class ObjectiveTracker : MonoBehaviour
    {
        private enum ObjectiveType { Action, Milestone, EquipmentUnlock, Savings, Complete }

        [Flags]
        private enum Guidance { LineConnected = 1, SupplierEnabled = 2, GlobalUpgrade = 4 }

        internal static readonly string[] Chapters =
        {
            "Перші кроки", "Малий бізнес", "Автоматизація", "Розширення виробництва", "Полювання за мільйоном"
        };

        [SerializeField] private MilestoneManager milestones;
        [SerializeField] private EquipmentDefinition[] equipment;
        private EquipmentShop shop;
        private HandheldScannerShop scannerShop;
        private PlayerUpgrades playerUpgrades;
        private EquipmentInstance[] installed = Array.Empty<EquipmentInstance>();
        private float nextEquipmentRefresh;
        private Guidance guidance;
        private ObjectiveType currentType;
        private MilestoneDefinition currentMilestone;
        private EquipmentKind currentEquipment;
        public event Action OnObjectiveChanged;
        public string Title { get; private set; } = "Підготовка завдання…";
        public string Detail { get; private set; } = string.Empty;
        public decimal Progress { get; private set; }
        public decimal Target { get; private set; } = 1m;
        internal int Chapter { get; private set; }
        public MilestoneDefinition ActiveMilestone => currentType == ObjectiveType.Milestone ? currentMilestone : null;
        public MilestoneManager Milestones => milestones;
        public string ProgressLabel => IsComplete ? "✓ Виконано" : currentType == ObjectiveType.Savings
            ? $"{Money.Format(Progress)} / {Money.Format(Target)}" : $"{Progress:0} / {Target:0}";
        public float ProgressFraction => IsComplete ? 1f : Mathf.Clamp01((float)(Progress / Target));
        public bool IsComplete => currentType == ObjectiveType.Complete;

        internal int CaptureGuidance() => (int)guidance;
        internal void RestoreGuidance(int value) => guidance = (Guidance)value;

        private void Start()
        {
            shop = FindAnyObjectByType<EquipmentShop>();
            scannerShop = FindAnyObjectByType<HandheldScannerShop>();
            playerUpgrades = FindAnyObjectByType<PlayerUpgrades>();
            Refresh();
        }

        internal static int ChapterOf(MilestoneDefinition milestone) => milestone.Metric switch
        {
            MilestoneMetric.RecycledBottles => 1,
            MilestoneMetric.AutomaticallyOpenedBottles => 2,
            MilestoneMetric.SubmittedCodes or MilestoneMetric.BottlesOpenedPerMinute => 4,
            _ => 0
        };

        public void Refresh()
        {
            var economy = milestones == null ? null : milestones.Economy;
            if (economy == null || economy.Wallet == null)
            {
                SetObjective("Завдання недоступні", "", 0, 1, ObjectiveType.Complete);
                return;
            }

            var stock = economy.Stock;
            var ledger = stock.Ledger;
            var stats = economy.Statistics;
            RefreshEquipment();
            Chapter = 0;

            if (stats.OpenedBottles == 0)
            {
                Action("Відкрий першу пляшку", "E біля ящика — взяти напій. ЛКМ — відкрити.");
                return;
            }
            if (stats.SubmittedCodes == 0)
            {
                string hint = ledger != null && ledger.CampaignEnabled && ledger.TryGetRecoverableCode(out _)
                    ? "E біля термінала → «Кампанія». Там можна перевірити втрачений код."
                    : "Прочитай код під кришкою. E біля термінала → «Коди» → Enter.";
                Action("Перевір перший код", hint);
                return;
            }
            if (stats.RecycledBottles == 0)
            {
                Action("Здай порожню тару", "Тримай порожню пляшку й натисни E біля бака переробки.");
                return;
            }
            if (economy.CanAdvance)
            {
                Action("Поповни запаси пластику", "Візьми аванс $1 у «Постачальниках» і купи пляшку.");
                return;
            }
            if (ShowMilestone(0, "Купуй напої в розділі «Пляшки», відкривай і переробляй тару.")) return;
            if (scannerShop != null && !scannerShop.IsOwned)
            {
                Purchase("ручний сканер", scannerShop.PurchasePrice, "Термінал → «Інструменти». Q — дістати, ЛКМ — сканувати.");
                return;
            }

            Chapter = 1;
            if (playerUpgrades != null && !playerUpgrades.HasPurchasedUpgrade &&
                !playerUpgrades.IsMaximum(UpgradeType.OpeningSpeed))
            {
                int price = Math.Min(playerUpgrades.GetPrice(UpgradeType.OpeningSpeed),
                    playerUpgrades.GetPrice(UpgradeType.CarryCapacity));
                Purchase("покращення гравця", price, "«Покращення» → «Гравець». Скороти час відкривання або збільш місткість рук.");
                return;
            }
            if (economy.Rules.V3 && ShowContract(ContainerType.TinCan, "банки")) return;

            Chapter = 2;
            if (ShowEquipment(EquipmentKind.Opener) || ShowEquipment(EquipmentKind.Recycler) || ShowEquipment(EquipmentKind.Scanner)) return;
            if (HasEquipment(EquipmentKind.Opener) && HasEquipment(EquipmentKind.Recycler) && HasEquipment(EquipmentKind.Scanner) &&
                !guidance.HasFlag(Guidance.LineConnected))
            {
                Action("Під’єднай першу лінію", "Відкривач → сканер → переробник. Сумісти вихід із входом. R — повернути.");
                return;
            }
            if (ShowMilestone(2, "E біля відкривача — завантажити закриту тару. Сканер перевіряє її після відкривання.")) return;
            if (economy.Rules.V3 && HasEquipment(EquipmentKind.Hopper) && ShowEquipment(EquipmentKind.Hopper)) return;
            if (economy.Rules.V3 && HasEquipment(EquipmentKind.Hopper) && !stock.LoadedCrate)
            {
                Action("Завантаж ящик у бункер", "«Пляшки» → «Ящиками». F — взяти ящик, E — завантажити бункер.");
                return;
            }

            Chapter = 3;
            if (economy.Rules.V3 && (ShowContract(ContainerType.Glass, "скло") ||
                ShowModule(ContainerType.TinCan, UpgradeId.Aluminum, "банок") ||
                ShowModule(ContainerType.Glass, UpgradeId.Glass, "скла"))) return;
            if (economy.Rules.V3 && ShowGlobalUpgrade()) return;
            var supplier = FindEquipment(EquipmentKind.AutoSupplier);
            if (economy.Rules.V3 && supplier != null && shop.IsUnlocked(supplier) && !guidance.HasFlag(Guidance.SupplierEnabled))
            {
                if (ShowEquipment(EquipmentKind.AutoSupplier)) return;
                Action("Запусти автопостачання", "Спрямуй вихід на бункер. F біля машини → «Увімкнути закупівлі».");
                return;
            }

            Chapter = 4;
            if (ledger != null && ledger.CampaignEnabled)
            {
                if (ledger.JackpotClaimed)
                {
                    SetObjective("Головний приз отримано", "Кампанію завершено. Виробництво триває.", 1, 1, ObjectiveType.Complete);
                    return;
                }
                if (ShowMilestone(4, "Збільшуй потік і перевіряй коди. Фактичний темп видно в розділі «Фабрика».", false)) return;
                int opened = Math.Min(ledger.PromotionalOpenings, ledger.PromotionOpeningTarget);
                if (opened >= ledger.PromotionOpeningTarget)
                {
                    Action("Перевір відкриті коди", "Термінал → «Кампанія». Втрачені коди можна перевірити там.");
                    return;
                }
                SetObjective("Відкривай акційну тару", "Перевіряй коди й нарощуй темп. Стеж за потоком у «Фабриці».",
                    opened, ledger.PromotionOpeningTarget, ObjectiveType.Action);
                return;
            }
            if (ShowMilestone(1, "Здавай порожню тару вручну або через переробник.") ||
                ShowMilestone(4, "Нарощуй потік і перевіряй коди.")) return;
            SetObjective("Усі завдання виконано", "", 1, 1, ObjectiveType.Complete);
        }

        private bool ShowMilestone(int chapter, string hint, bool includeRate = true)
        {
            foreach (var milestone in milestones.Milestones)
            {
                if (milestone == null || milestone.IsCompleted || ChapterOf(milestone) != chapter ||
                    !includeRate && milestone.Metric == MilestoneMetric.BottlesOpenedPerMinute) continue;
                currentMilestone = milestone;
                SetObjective(milestone.Name, milestone.Description + ". " + hint,
                    milestones.GetProgress(milestone), milestone.Target, ObjectiveType.Milestone);
                return true;
            }
            return false;
        }

        private bool ShowContract(ContainerType type, string product)
        {
            var economy = milestones.Economy;
            if (!economy.IsUnlocked(type))
            {
                int required = economy.Rules.RequiredOpenings(type);
                if (economy.Statistics.OpenedBottles < required)
                {
                    SetObjective("Відкрий контракт на " + product, "Відкривай напої вручну або на лінії.",
                        economy.Statistics.OpenedBottles, required, ObjectiveType.Action);
                }
                else
                {
                    Purchase("контракт на " + product, economy.Rules.ContractFee(type), "Термінал → «Постачальники».");
                }
                return true;
            }
            return false;
        }

        private bool ShowModule(ContainerType type, UpgradeId module, string product)
        {
            var economy = milestones.Economy;
            foreach (var definition in economy.Upgrades.Definitions)
            {
                if (definition.Id != module || !economy.IsUnlocked(type) || economy.Upgrades.Supports(type)) continue;
                Purchase("модуль для " + product, economy.Upgrades.Price(module), "«Покращення» → «Автоматизація».");
                return true;
            }
            return false;
        }

        private bool ShowGlobalUpgrade()
        {
            UpgradeDefinition candidate = null;
            var upgrades = milestones.Economy.Upgrades;
            foreach (var definition in upgrades.Definitions)
            {
                if (definition.IsModule) continue;
                if (upgrades.Level(definition.Id) > definition.Start)
                {
                    guidance |= Guidance.GlobalUpgrade;
                }
                if (!HasInstalled(definition.Kind) || upgrades.Level(definition.Id) >= definition.MaxLevel) continue;
                if (upgrades.Price(definition.Id) > 0 && (candidate == null || upgrades.Price(definition.Id) < upgrades.Price(candidate.Id)))
                {
                    candidate = definition;
                }
            }
            if (candidate == null || guidance.HasFlag(Guidance.GlobalUpgrade)) return false;
            Purchase(candidate.Name, upgrades.Price(candidate.Id), "«Покращення» → «Автоматизація». Оновлення діє на всі машини типу.");
            return true;
        }

        private bool ShowEquipment(EquipmentKind kind)
        {
            var definition = FindEquipment(kind);
            if (definition == null || HasInstalled(kind)) return false;
            currentEquipment = kind;
            if (!shop.IsUnlocked(definition))
            {
                milestones.TryGetEquipmentUnlockProgress(kind, out decimal progress, out int target);
                SetObjective("Відкрий · " + definition.DisplayName, shop.GetUnlockDescription(definition),
                    progress, target, ObjectiveType.EquipmentUnlock);
            }
            else if (shop.GetPendingCount(definition) > 0)
            {
                Action("Розмісти · " + definition.DisplayName, "B — інвентар, R — повернути, ЛКМ — встановити.");
            }
            else
            {
                Purchase(definition.DisplayName, definition.Price, "Термінал → «Обладнання». B — розмістити покупку.");
            }
            return true;
        }

        private void RefreshEquipment()
        {
            if (Time.unscaledTime < nextEquipmentRefresh) return;
            nextEquipmentRefresh = Time.unscaledTime + 1f;
            installed = FindObjectsByType<EquipmentInstance>();
            foreach (var instance in installed)
            {
                if (instance.TryGetComponent(out AutoSupplier supplier) && supplier.PurchasingEnabled &&
                    ConveyorConnections.Destination(supplier.OutputPosition, supplier.OutputDirection) is BottleHopper)
                {
                    guidance |= Guidance.SupplierEnabled;
                }
                if (instance.TryGetComponent(out ContainerOpeningMachine opener) &&
                    ConveyorConnections.Destination(opener.OutputPosition, opener.OutputDirection) is CodeScanner scanner &&
                    ConveyorConnections.Destination(scanner.OutputPosition, scanner.OutputDirection) is BottleRecycler)
                {
                    guidance |= Guidance.LineConnected;
                }
            }
        }

        private bool HasInstalled(EquipmentKind kind)
        {
            foreach (var instance in installed)
            {
                if (instance != null && instance.Definition != null && instance.Definition.Kind == kind) return true;
            }
            return false;
        }

        private bool HasEquipment(EquipmentKind kind) => FindEquipment(kind) != null;

        private EquipmentDefinition FindEquipment(EquipmentKind kind)
        {
            if (shop == null) return null;
            foreach (var definition in shop.Definitions)
            {
                if (definition != null && definition.Prefab != null && definition.Kind == kind) return definition;
            }
            return null;
        }

        private void Action(string title, string detail) => SetObjective(title, detail, 0, 1, ObjectiveType.Action);

        private void Purchase(string name, decimal price, string detail)
        {
            decimal balance = milestones.Economy.Wallet.Balance;
            if (balance >= price)
            {
                Action("Придбай · " + name, detail);
                return;
            }
            SetObjective("Заощадь · " + name, detail, balance, price, ObjectiveType.Savings);
        }

        private void SetObjective(string title, string detail, decimal progress, decimal target, ObjectiveType type)
        {
            target = Math.Max(1m, target);
            progress = Math.Min(progress, target);
            bool changed = Title != title || Detail != detail || Progress != progress || Target != target || currentType != type;
            Title = title;
            Detail = detail;
            Progress = progress;
            Target = target;
            currentType = type;
            if (changed) OnObjectiveChanged?.Invoke();
        }

        public void CompleteCurrentObjective()
        {
            if (!Debug.isDebugBuild || milestones == null || milestones.Economy == null || IsComplete) return;
            if (currentType == ObjectiveType.EquipmentUnlock)
            {
                milestones.TryGetEquipmentUnlockProgress(currentEquipment, out decimal existing, out int target);
                var metric = currentEquipment switch
                {
                    EquipmentKind.Recycler => MilestoneMetric.RecycledBottles,
                    EquipmentKind.Hopper => MilestoneMetric.AutomaticallyOpenedBottles,
                    _ => MilestoneMetric.SubmittedCodes
                };
                AddTestProgress(metric, target - existing);
            }
            else if (currentType == ObjectiveType.Milestone)
            {
                AddTestProgress(currentMilestone.Metric, currentMilestone.Target - Progress);
            }
            else if (currentType == ObjectiveType.Savings)
            {
                milestones.Economy.Wallet.Credit(Target - Progress);
            }
            else if (currentType == ObjectiveType.Action)
            {
                CompleteActionForTest();
            }
            Refresh();
        }

        private void CompleteActionForTest()
        {
            GameStatistics stats = milestones.Statistics;
            switch (Title)
            {
                case "Відкрий першу пляшку":
                    stats.RecordOpening();
                    break;
                case "Перевір перший код":
                    stats.RecordTestSubmissions(1);
                    break;
                case "Здай порожню тару":
                    stats.RecordRecycling();
                    break;
                case "Поповни запаси пластику":
                    milestones.Economy.TryAdvance();
                    break;
            }
        }

        private void AddTestProgress(MilestoneMetric metric, decimal needed)
        {
            var stats = milestones.Statistics;
            switch (metric)
            {
                case MilestoneMetric.OpenedBottles:
                case MilestoneMetric.BottlesOpenedPerMinute:
                case MilestoneMetric.AutomaticallyOpenedBottles:
                    for (int i = 0; i < needed; i++) stats.RecordOpening(metric == MilestoneMetric.AutomaticallyOpenedBottles);
                    break;
                case MilestoneMetric.RecycledBottles:
                    for (int i = 0; i < needed; i++) stats.RecordRecycling();
                    break;
                case MilestoneMetric.SubmittedCodes:
                    stats.RecordTestSubmissions((int)needed);
                    break;
                case MilestoneMetric.TotalMoneyEarned:
                    milestones.Economy.Wallet.Credit(needed);
                    break;
            }
        }
    }
}
