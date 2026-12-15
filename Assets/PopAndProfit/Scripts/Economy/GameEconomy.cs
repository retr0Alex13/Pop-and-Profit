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
        public decimal BottlePrice => rules.GetPurchasePrice(ContainerType.Bottle);
        public decimal TinCanPrice => rules.GetPurchasePrice(ContainerType.TinCan);
        public decimal RecycleValue => rules.GetRecycleValue(inventory.ActiveBottle == null ? ContainerType.Bottle : inventory.ActiveBottle.ContainerType);
        public string Feedback { get; private set; } = "Buy bottles or tin cans. Recycle empties for money.";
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
            }
            return result;
        }
        public bool BuyBottle()
        {
            return BuyContainer(ContainerType.Bottle);
        }
        public bool BuyTinCan()
        {
            return BuyContainer(ContainerType.TinCan);
        }
        private bool BuyContainer(ContainerType type)
        {
            int slot = stock.FindAvailableSlot();
            if (slot < 0)
            {
                Feedback = "Stock is full or blocked. Clear a marked stock slot first.";
                return false;
            }
            if (!Wallet.TrySpend(rules.GetPurchasePrice(type)))
            {
                Feedback = "Not enough money. Recycle an empty container to buy more.";
                return false;
            }
            stock.Restock(slot, type);
            Feedback = (type == ContainerType.TinCan ? "Tin can" : "Bottle") + " purchased. Collect it from the counter.";
            return true;
        }
        public bool RecycleActiveBottle()
        {
            return TryRecycle(inventory == null ? null : inventory.ActiveBottle);
        }
        public bool TryRecycle(Bottle bottle)
        {
            if (bottle == null || !bottle.IsOpened || bottle.IsHeld && (inventory == null || inventory.ActiveBottle != bottle))
            {
                Feedback = "Hold an empty bottle or can to recycle. Sealed containers cannot be recycled.";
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
            bottle.gameObject.SetActive(false);
            Destroy(bottle.gameObject);
            Wallet.Credit(refund);
            Statistics.RecordRecycling();
            Feedback = $"Empty {bottle.DisplayName} recycled: +{Money.Format(refund)}.";
            return true;
        }
    }
}




