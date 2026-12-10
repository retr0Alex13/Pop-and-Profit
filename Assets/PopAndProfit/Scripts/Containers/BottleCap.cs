using UnityEngine;
using TMPro;

namespace PopAndProfit
{
    public sealed class BottleCap : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private TMP_Text codeLabel;
        private PlayerInventory inventory;
        private string code;
        public bool IsRevealed { get; private set; }
        public string ReadableCode => IsRevealed ? code : string.Empty;
        public string Prompt => IsRevealed ? "Inspect cap " + code : "Open the container first";
        public void Initialize(string bottleCode, PlayerInventory playerInventory)
        {
            code = bottleCode;
            inventory = playerInventory;
            codeLabel.text = code;
            codeLabel.gameObject.SetActive(false);
        }
        public void Reveal()
        {
            IsRevealed = true;
            codeLabel.gameObject.SetActive(true);
        }
        public void Interact()
        {
            if (IsRevealed)
            {
                inventory.InspectCap(code);
            }
        }
    }
}

