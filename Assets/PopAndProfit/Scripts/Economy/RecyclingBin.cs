using UnityEngine;
namespace PopAndProfit
{
    public sealed class RecyclingBin : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private GameEconomy economy;
        public string Prompt => $"Recycle held empty (+{Money.Format(economy.RecycleValue)})";
        public void Interact()
        {
            economy.RecycleActiveBottle();
        }
    }
}

