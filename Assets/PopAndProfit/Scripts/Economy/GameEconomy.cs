using UnityEngine;

namespace PopAndProfit
{
    public sealed class GameEconomy : MonoBehaviour
    {
        [SerializeField] private GameRules rules;
        [SerializeField] private BottleStock stock;
        [SerializeField] private PlayerInventory inventory;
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
            inventory.OnBottleOpened += RecordOpening;
        }
        private void OnDisable()
        {
            inventory.OnBottleOpened -= RecordOpening;
        }
        public void RecordMachineOpening()
        {
            Statistics.RecordOpening();
        }
        private void RecordOpening()
        {
            Statistics.RecordOpening();
        }
        private void Awake()
        {
            Wallet = new Wallet(rules.StartingBalance);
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
            if (inventory.ActiveBottle == null || !inventory.ActiveBottle.IsOpened)
            {
                Feedback = "Hold an empty bottle or can to recycle. Sealed containers cannot be recycled.";
                return false;
            }
            decimal refund = RecycleValue;
            Bottle bottle = inventory.RemoveActive();
            Destroy(bottle.gameObject);
            Wallet.Credit(refund);
            Statistics.RecordRecycling();
            Feedback = $"Empty {bottle.DisplayName} recycled: +{Money.Format(refund)}.";
            return true;
        }
    }
}




