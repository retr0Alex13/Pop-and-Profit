namespace PopAndProfit
{
    public sealed class Wallet
    {
        public event System.Action<decimal> OnMoneyEarned;
        public decimal Balance
        {
            get; private set;
        }
        public decimal TotalEarned
        {
            get; private set;
        }

        public Wallet(decimal startingBalance)
        {
            Balance = System.Math.Max(0m, startingBalance);
        }

        public bool TrySpend(decimal price)
        {
            if (price <= 0m || Balance < price)
            {
                return false;
            }
            Balance -= price;
            return true;
        }

        public void Credit(decimal amount)
        {
            if (amount <= 0m)
            {
                return;
            }
            Balance += amount;
            TotalEarned += amount;
            OnMoneyEarned?.Invoke(amount);
        }
    }
}
