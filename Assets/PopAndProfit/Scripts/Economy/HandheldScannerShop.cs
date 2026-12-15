using UnityEngine;

namespace PopAndProfit
{
    public sealed class HandheldScannerShop : MonoBehaviour
    {
        [SerializeField] private HandheldCodeScanner prefab;
        [SerializeField] private PlayerTools tools;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private GameEconomy economy;
        private HandheldCodeScanner instance;
        private string feedback = "Buy the handheld scanner to equip it with Q.";
        public bool IsOwned => instance != null && instance.IsOwned;
        public int PurchasePrice => prefab != null ? prefab.PurchasePrice : 25;
        public string LastScannedCode => instance != null ? instance.LastScannedCode : string.Empty;
        public string Feedback => instance != null ? instance.Feedback : feedback;
        public HandheldCodeScanner Instance => instance;
        public bool TryBuy()
        {
            if (IsOwned || prefab == null || economy == null) { return false; }
            if (economy.Wallet.Balance < PurchasePrice) { feedback = "Not enough money for the handheld scanner."; return false; }
            HandheldCodeScanner purchased = Instantiate(prefab, viewCamera.transform);
            purchased.Configure(tools, viewCamera, economy);
            if (!purchased.TryBuy()) { Destroy(purchased.gameObject); return false; }
            instance = purchased;
            tools.RegisterScanner(instance);
            return true;
        }
    }
}
