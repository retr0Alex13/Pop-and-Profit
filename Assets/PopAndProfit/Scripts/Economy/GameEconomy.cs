using UnityEngine;
using System.Collections.Generic;

namespace PopAndProfit
{
    public sealed class GameEconomy : MonoBehaviour
    {
        [SerializeField] private GameRules rules;
        [SerializeField] private BottleStock stock;
        [SerializeField] private PlayerInventory inventory;
        private readonly HashSet<Bottle> recycledBottles = new HashSet<Bottle>();
        public GameStatistics Statistics { get; } = new GameStatistics();
        public Wallet Wallet
        {
            get; private set;
        }
        private GlobalUpgrades upgrades;
        private bool testScene;
        public GlobalUpgrades Upgrades => upgrades ??= new GlobalUpgrades(this);
        public GameRules Rules => rules;
        public BottleStock Stock => stock;
        private readonly HashSet<ContainerType> contracts = new HashSet<ContainerType>();
        public bool AdvanceOutstanding { get; private set; }
        public bool CanAdvance => rules.V3 && !AdvanceOutstanding && Wallet.Balance < BottlePrice &&
            stock.Ledger.PendingWins == 0 && stock.Ledger.ActiveStock == 0;

        public bool TryAdvance()
        {
            if (!CanAdvance) return false;
            AdvanceOutstanding = true;
            Wallet.GrantAdvance();
            Feedback = "Отримано $1. Здайте тару, щоб повернути борг.";
            return true;
        }

        public bool IsUnlocked(ContainerType type) => type == ContainerType.Bottle || testScene ||
            (type == ContainerType.TinCan && !rules.V3) || contracts.Contains(type);

        public bool BuyContract(ContainerType type)
        {
            if (!rules.V3 || IsUnlocked(type)) return false;
            if (Statistics.OpenedBottles < rules.RequiredOpenings(type))
            {
                Feedback = $"Спочатку відкрийте {rules.RequiredOpenings(type)} шт.";
                return false;
            }
            if (!Wallet.TrySpend(rules.ContractFee(type)))
            {
                Feedback = "Бракує коштів на this contract.";
                return false;
            }
            contracts.Add(type);
            Feedback = type == ContainerType.Glass ? "Скло доступне. Відкривач у комплекті." : "Банки доступні.";
            return true;
        }

        public bool TryBuyStock(ContainerType type, int count, decimal reserve = 0m)
        {
            if (!IsUnlocked(type) || count <= 0)
            {
                Feedback = "Спочатку укладіть контракт.";
                return false;
            }
            decimal total = rules.GetPurchasePrice(type) * count;
            if (Wallet.Balance - total < reserve || !Wallet.TrySpend(total))
            {
                Feedback = "Недостатньо коштів.";
                return false;
            }
            Statistics.RecordSupply(total);
            return true;
        }

        public decimal BottlePrice => rules.GetPurchasePrice(ContainerType.Bottle);
        public decimal TinCanPrice => rules.GetPurchasePrice(ContainerType.TinCan);
        public decimal RecycleValue => rules.GetRecycleValue(inventory.ActiveBottle == null ? ContainerType.Bottle : inventory.ActiveBottle.ContainerType);
        public string Feedback { get; private set; } = "Купуйте напої та здавайте порожню тару.";
        private void OnEnable()
        {
            if (inventory != null)
            {
                inventory.OnBottleOpened += RecordOpening;
            }
        }
        private void OnDisable()
        {
            if (inventory != null)
            {
                inventory.OnBottleOpened -= RecordOpening;
            }
        }
        public void RecordMachineOpening()
        {
            Statistics.RecordOpening(true);
        }
        private void RecordOpening()
        {
            Statistics.RecordOpening();
        }
        private void Awake()
        {
            testScene = FindAnyObjectByType<TestScenarios>() != null;
            if (rules.V3) Feedback = "Контракти — у «Постачальниках», ящики — у «Пляшках».";
            Wallet = new Wallet(rules.StartingBalance);
            Wallet.OnMoneyEarned += Statistics.RecordIncome;
        }
        private void OnDestroy()
        {
            if (Wallet != null)
            {
                Wallet.OnMoneyEarned -= Statistics.RecordIncome;
            }
        }
        public RedemptionResult Redeem(string code)
        {
            RedemptionResult result = stock.Ledger.Redeem(code);
            if (result.Accepted)
            {
                Wallet.Credit(result.Reward);
                Statistics.RecordRedemption(result);
                if (result.IsJackpot)
                {
                    OnJackpotRedeemed?.Invoke(stock.Ledger.ClaimedJackpotCode);
                }
            }
            return result;
        }
        public event System.Action<string> OnJackpotRedeemed;
        public bool BuyBottle()
        {
            return BuyContainer(ContainerType.Bottle);
        }
        public bool BuyTinCan()
        {
            return BuyContainer(ContainerType.TinCan);
        }
        public bool BuyContainer(ContainerType type)
        {
            int slot = stock.FindAvailableSlot();
            if (slot < 0)
            {
                Feedback = "Склад заповнено. Звільніть позначене місце.";
                return false;
            }
            if (!TryBuyStock(type, 1)) return false;
            stock.Restock(slot, type);
            Feedback = (type == ContainerType.TinCan ? "Банка" : type == ContainerType.Glass ? "Скляна пляшка" : "Пляшка") + " · придбано. Заберіть зі складу.";
            return true;
        }
        internal void RestoreState(SessionSnapshot state)
        {
            Wallet.Restore(SaveMoney.Read(state.balance), SaveMoney.Read(state.totalEarned));
            Statistics.RestoreState(state.statistics);
            AdvanceOutstanding = state.advanceOutstanding;
            contracts.Clear();
            foreach (ContainerType type in state.factory.contracts) contracts.Add(type);
            Upgrades.Restore(state.factory);
        }

        public bool RecycleActiveBottle()
        {
            return TryRecycle(inventory == null ? null : inventory.ActiveBottle);
        }
        public bool TryRecycle(Bottle bottle)
        {
            if (bottle == null || !bottle.IsOpened || bottle.IsHeld && (inventory == null || inventory.IsOpening || inventory.ActiveBottle != bottle))
            {
                Feedback = "Візьміть порожню тару. Закриту тару здати не можна.";
                return false;
            }
            recycledBottles.RemoveWhere(recycledBottle => recycledBottle == null);
            if (!recycledBottles.Add(bottle))
            {
                return false;
            }
            decimal refund = rules.GetRecycleValue(bottle.ContainerType);
            if (inventory != null && inventory.ActiveBottle == bottle)
            {
                inventory.RemoveActive();
            }
            bottle.ReleaseRetainedCap(bottle.transform.position + Vector3.up * .15f, Vector3.up * .15f);
            bottle.IsRecycled = true;
            bottle.gameObject.SetActive(false);
            Destroy(bottle.gameObject);
            Statistics.RecordRefund(refund);
            if (AdvanceOutstanding)
            {
                refund -= 1m;
                AdvanceOutstanding = false;
            }
            Wallet.Credit(refund);
            Statistics.RecordRecycling();
            Feedback = $"Переробка · {bottle.DisplayName}: +{Money.Format(refund)}.";
            return true;
        }
    }
}
