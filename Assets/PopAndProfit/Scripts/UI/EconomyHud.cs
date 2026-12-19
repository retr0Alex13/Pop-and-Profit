using TMPro;
using UnityEngine;
using static PopAndProfit.SodaHudGraphic;

namespace PopAndProfit
{
    public sealed class EconomyHud : MonoBehaviour
    {
        [SerializeField] private GameEconomy economy;
        [SerializeField] private TMP_Text status;
        [SerializeField] private TMP_Text feedback;
        private string previous;
        private float hideAfter;

        private void Awake()
        {
            Restyle((RectTransform)status.transform.parent, 0, 1, 105, -46, 158, 49);
            Icon(status.transform.parent, TerminalArt.Design.Cash, -49, 28);
            Style(status, 18, 0, 112, 42, 21, Mint);
            status.fontSizeMin = 12;
            var toast = Plate(status.transform.parent.parent, "Transaction", 0, -110, 422, 44, Navy, 11, .5f, 1);
            feedback.transform.SetParent(toast.transform, false);
            Style(feedback, 0, 0, 402, 39, 17, Mint);
        }

        private void LateUpdate()
        {
            status.text = Money.Format(economy.Wallet.Balance);
            if (previous != economy.Feedback)
            {
                if (previous != null) hideAfter = Time.time + 2.5f;
                previous = feedback.text = economy.Feedback;
            }
            feedback.transform.parent.gameObject.SetActive(Time.time < hideAfter);
        }
    }
}
