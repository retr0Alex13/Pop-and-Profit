using TMPro;
using UnityEngine;

namespace PopAndProfit
{
    public sealed class EconomyHud : MonoBehaviour
    {
        [SerializeField] private GameEconomy economy;
        [SerializeField] private TMP_Text status;
        [SerializeField] private TMP_Text feedback;

        private void LateUpdate()
        {
            status.text = Money.Format(economy.Wallet.Balance);
            feedback.text = economy.Feedback;
        }
    }
}
